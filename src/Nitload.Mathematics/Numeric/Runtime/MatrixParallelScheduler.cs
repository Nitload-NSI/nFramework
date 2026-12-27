// -----------------------------------------------------------------------------
// file="MatrixParallelScheduler"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using Nitload.Mathematics.Numeric.Linear;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal sealed class MatrixParallelScheduler : IL4Predictor, IDisposable
    {

        public int Id { get; set; }

        internal bool IsFullyCompleted => IsFullyPredicted &&
                                          Volatile.Read(ref _completedMissionCount) == Volatile.Read(ref _pubCursor);

        private bool IsFullyPredicted => Volatile.Read(ref _predictionCompleted) != 0;

        #region Configuration fields

        internal const int MaxAxisCount = 4;
        internal readonly M256 Scalars;

        private readonly MatrixIterationAxis[] _axes;

        private static long _nextDescription;
        private readonly ulong _descriptionBase;
        internal readonly OperandArray Operands;
        internal readonly byte OperandMask;
        private readonly ulong _batchCount;

        #endregion

        #region Scheduling cursors and synchronization

        private ulong _predictCursor;
        private ulong _pubCursor;
        private ulong _consumeCursor;
        private ulong _completedMissionCount;

        private int _predictionCompleted;
        private int _syncCursor;

        #endregion


        #region Scheduler configuration

        [InlineArray(MatrixParallelTaskDescription.SourceCount)]
        internal struct OperandArray
        {
            private MatrixOperand _element0;
        }

        internal MatrixSimdInstruction ComputeInstruction { get; }

        /// <summary>
        ///   Omit unused slots. The caller keeps storage pinned through final write-back.
        /// </summary>
        internal MatrixParallelScheduler(
                 ReadOnlySpan<(int Slot, MatrixOperand Operand)> operands,
                 ReadOnlySpan<MatrixIterationAxis> axes,
                 in M256 scalars,
                 MatrixSimdInstruction computeInstruction
        )
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(axes.Length, MaxAxisCount);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(operands.Length, MatrixParallelTaskDescription.SourceCount);
            if (computeInstruction.IsNone) {
                throw new ArgumentException("A compute instruction is required.", nameof(computeInstruction));
            }

            _axes = axes.ToArray();
            _batchCount = 1;
            foreach (ref readonly MatrixIterationAxis axis in _axes.AsSpan())
            {
                ArgumentOutOfRangeException.ThrowIfZero(axis.Count);
                if (axis.Count > uint.MaxValue) {
                    throw new OverflowException("An axis batch count exceeds the 32-bit kernel interface.");
                }
                _batchCount = checked(_batchCount * axis.Count);
            }

            foreach (ref readonly var entry in operands)
            {
                int slot = entry.Slot;
                ref readonly MatrixOperand operand = ref entry.Operand;
                if ((uint)slot >= MatrixParallelTaskDescription.SourceCount || (OperandMask & (1 << slot)) != 0) {
                    throw new ArgumentException($"Invalid or duplicate operand slot {slot}.", nameof(operands));
                }
                if (operand.Slicer.IsEmpty) {
                    throw new ArgumentException($"Missing slicer in slot {slot}.", nameof(operands));
                }
                if (operand.Prefetch.IsNone && (!operand.WriteBack.IsNone || operand.Slicer.WaveAxis != -1)) {
                    throw new ArgumentException($"Inconsistent operand instructions in slot {slot}.", nameof(operands));
                }
                if (operand.Prefetch.IsFloatFmaPack)
                {
                    // One 128-bit column per kernel in the shared SIMD register.
                    uint group = operand.Prefetch.PackGroup;
                    bool left = (MatrixPackType)operand.Prefetch.OpCode == MatrixPackType.FmaLeft;
                    int axis = left ? operand.Slicer.MajorAxis : operand.Slicer.MinorAxis;
                    if (group > 1 && axis >= 0) {
                        _axes[axis] = _axes[axis].WithAlignment(group);
                    }
                }
                Operands[slot] = operand;
                OperandMask |= (byte)(1 << slot);
            }
            _descriptionBase = (ulong)Interlocked.Add(ref _nextDescription, MatrixParallelTaskDescription.SourceCount);
            Scalars = scalars;
            ComputeInstruction = computeInstruction;
        }

        internal bool TryGetWriteBackInstruction(
                      int slot,
                      out MatrixSimdInstruction instruction
        )
        {
            instruction = (OperandMask & (1 << slot)) != 0 ? Operands[slot].WriteBack : MatrixSimdInstruction.None;
            return !instruction.IsNone;
        }

        internal static sbyte AppendAxis(
                              List<MatrixIterationAxis> axes,
                              ulong length,
                              int recommendedStride,
                              uint alignment = 1
        )
        {
            if (axes.Count >= MaxAxisCount) {
                throw new InvalidOperationException($"An iteration chain supports at most {MaxAxisCount} axes.");
            }

            sbyte index = (sbyte)axes.Count;
            axes.Add(new MatrixIterationAxis(length, recommendedStride, alignment));
            return index;
        }

        #endregion

        #region L4 prediction

        public int PredictMission(
                   in Span<L4.AddressSource> requiredBuffer
        )
        {
            Debug.Assert(requiredBuffer.Length >= MatrixParallelTaskDescription.SourceCount);
            ulong batchIndex;
            do
            {
                batchIndex = Volatile.Read(ref _predictCursor);
                if (batchIndex >= _batchCount) {
                    return 0;
                }
            } while (Interlocked.CompareExchange(ref _predictCursor, batchIndex + 1, batchIndex) != batchIndex);
            MatrixParallelTaskDescription task = default;
            InitTaskDescription(batchIndex, ref task, Span<MatrixRectangleStride>.Empty);
            int count = 0;
            for (int i = 0; i < MatrixParallelTaskDescription.SourceCount; i++)
            {
                ref readonly MatrixPredictSource source = ref task[i];
                if ((OperandMask & (1 << i)) != 0 && !Operands[i].Prefetch.IsNone) {
                    requiredBuffer[count++] = source.ToAddressSource(source.Config);
                }
            }
            return count;
        }

        /// <summary>
        ///   Marks production complete after the last mission has been published.
        /// </summary>
        private void CompletePrediction()
        {
            if (_predictCursor != _pubCursor) {
                throw new InvalidOperationException("The final mission has not been published.");
            }
            _ = Interlocked.Exchange(ref _predictionCompleted, 1);
        }

            #endregion

        #region Mission consumption

        internal void ReportMissionCompleted()
        {
            _ = Interlocked.Increment(ref _completedMissionCount);
        }

        /// <summary>
        ///   Returns current slice widths in kernels and total batch counts in logical axis order.
        ///   The worker supplies mapped addresses in operand order; scalars are constant per
        ///   scheduler.
        /// </summary>
        internal bool TryGetNextMission(
                      Span<L4.AddressSource> sources,
                      Span<MatrixRectangleStride> slices,
                      Span<uint> widths,
                      Span<uint> batches,
                      out ulong batchIndex
        )
        {
            Debug.Assert(widths.Length >= MaxAxisCount);
            Debug.Assert(batches.Length >= MaxAxisCount);
            Debug.Assert(!widths[..MaxAxisCount].Overlaps(batches[..MaxAxisCount]));
            Debug.Assert(sources.Length >= MatrixParallelTaskDescription.SourceCount);
            Debug.Assert(slices.Length >= MatrixParallelTaskDescription.SourceCount);
            do
            {
                batchIndex = Volatile.Read(ref _consumeCursor);
                if (batchIndex >= Volatile.Read(ref _pubCursor)) {
                    return false;
                }
            } while (Interlocked.CompareExchange(ref _consumeCursor, batchIndex + 1, batchIndex) != batchIndex);

            MatrixParallelTaskDescription description = default;
            InitTaskDescription(batchIndex, ref description, slices, widths, batches);
            for (int i = 0; i < MatrixParallelTaskDescription.SourceCount; i++)
            {
                ref readonly MatrixPredictSource source = ref description[i];
                sources[i] = source.ToAddressSource(source.Config);
            }
            return true;
        }

            #endregion

        #region Batch decoding and slice projection

        // Axes are ordered outermost to innermost. The remaining quotient is the first index.
        private void DecodeBatch(
                     ulong batchIndex,
                     Span<MatrixAxisPosition> positions
        )
        {
            Debug.Assert(batchIndex < _batchCount);
            for (int i = _axes.Length - 1; i > 0; i--)
            {
                ref MatrixIterationAxis axis = ref _axes[i];
                (ulong quotient, ulong index) = ulong.DivRem(batchIndex, axis.Count);
                positions[i] = axis.GetPositionUnchecked(index);
                batchIndex = quotient;
            }
            if (_axes.Length != 0) {
                positions[0] = _axes[0].GetPositionUnchecked(batchIndex);
            }
        }

        /// <summary>
        ///   Projects a batch once for all operands, independently of the L4 key.
        /// </summary>
        private void InitTaskDescription(
                     ulong batchIndex,
                     ref MatrixParallelTaskDescription task,
                     Span<MatrixRectangleStride> slices,
                     Span<uint> widths = default,
                     Span<uint> batches = default
        )
        {
            Span<MatrixAxisPosition> positions = stackalloc MatrixAxisPosition[_axes.Length];
            DecodeBatch(batchIndex, positions);
            if (!widths.IsEmpty)
            {
                for (int i = 0; i < positions.Length; i++)
                {
                    widths[i] = positions[i].Length;
                    batches[i] = (uint)positions[i].Count;
                }
                widths[positions.Length..MaxAxisCount].Clear();
                batches[positions.Length..MaxAxisCount].Clear();
            }
            task = default;
            for (int i = 0; i < MatrixParallelTaskDescription.SourceCount; i++)
            {
                ref readonly MatrixOperand operand = ref Operands[i];
                if ((OperandMask & (1 << i)) == 0 || (slices.IsEmpty && operand.Prefetch.IsNone))
                {
                    if (!slices.IsEmpty) {
                        slices[i] = default;
                    }
                    continue;
                }
                task[i] = operand.Slicer.Project(positions, checked(_descriptionBase + (uint)i),
                                                 out MatrixRectangleStride rectangle, operand.Prefetch);
                task[i].PackInstruction = operand.Prefetch;
                if (!slices.IsEmpty) {
                    slices[i] = rectangle;
                }
            }
        }

            #endregion

        #region Synchronization and disposal

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReturnAsyncHandle()
        {
            _ = Interlocked.CompareExchange(ref _syncCursor, 0, 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetAsyncHandle()
        {
            return Interlocked.CompareExchange(ref _syncCursor, 1, 0) == 0;
        }

        #endregion
    }
}

