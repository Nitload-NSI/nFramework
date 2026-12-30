// -----------------------------------------------------------------------------
// file="MatrixParallelScheduler"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal sealed class MatrixParallelScheduler : IL4Predictor
    {

        #region Scheduler configuration

        internal MatrixParallelScheduler(
                 MatrixOperator operation
        )
        {
            ArgumentNullException.ThrowIfNull(operation);
            operation.Seal();
            Operator = operation;
            _descriptionBase = (ulong)Interlocked.Add(ref _nextDescription, MatrixOperator.MaxOperandCount);
        }

            #endregion

        public int Id { get; set; }

        internal bool IsFullyCompleted => IsFullyPredicted &&
                                          Volatile.Read(ref _completedMissionCount) == Volatile.Read(ref _pubCursor);

        private bool IsFullyPredicted => Volatile.Read(ref _predictionCompleted) != 0;

        #region Configuration fields

        internal MatrixOperator Operator { get; }

        private static long _nextDescription;
        private readonly ulong _descriptionBase;

        #endregion

        #region Scheduling cursors and synchronization

        private ulong _predictCursor;
        private ulong _pubCursor;
        private ulong _consumeCursor;
        private ulong _completedMissionCount;

        private int _predictionCompleted;
        private int _syncCursor;

        #endregion

        #region L4 prediction

        // Direct buffers have no L4 records. All batches are consumable at publication.
        internal void PublishDirect()
        {
            foreach (MatrixSimdInstruction pack in Operator.Prefetch) {
                if (!pack.IsNone) {
                    throw new InvalidOperationException("A packed buffer requires L4 prediction.");
                }
            }
            _predictCursor = Operator.BatchCount;
            Volatile.Write(ref _pubCursor, _predictCursor);
            CompletePrediction();
        }

        public int PredictMission(
                   in Span<L4.AddressSource> requiredBuffer
        )
        {
            ulong batchIndex;
            do
            {
                batchIndex = Volatile.Read(ref _predictCursor);
                if (batchIndex >= Operator.BatchCount) {
                    return 0;
                }
            } while (Interlocked.CompareExchange(ref _predictCursor, batchIndex + 1, batchIndex) != batchIndex);
            Span<MatrixAxisPosition> positions = stackalloc MatrixAxisPosition[MatrixOperator.MaxAxisCount];
            return InitTaskDescription(batchIndex, requiredBuffer, positions, prefetchOnly: true);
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
        ///   Returns sources in compact operand order and four logical axis positions. The address
        ///   array uses this same order for the native kernel.
        /// </summary>
        internal bool TryGetNextMission(
                      Span<L4.AddressSource> sources,
                      Span<MatrixAxisPosition> positions,
                      out ulong batchIndex
        )
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(positions.Length, MatrixOperator.MaxAxisCount);
            Debug.Assert(sources.Length >= Operator.OperandCount);
            do
            {
                batchIndex = Volatile.Read(ref _consumeCursor);
                if (batchIndex >= Volatile.Read(ref _pubCursor)) {
                    return false;
                }
            } while (Interlocked.CompareExchange(ref _consumeCursor, batchIndex + 1, batchIndex) != batchIndex);

            InitTaskDescription(batchIndex, sources[..Operator.OperandCount], positions[..MatrixOperator.MaxAxisCount]);
            return true;
        }

            #endregion

        #region Batch decoding and slice projection

        [InlineArray(MatrixOperator.MaxOperandCount)]
        private unsafe struct MatrixAlignment
        {

            private nuint handle;

            public readonly MatrixAlignProc GetAlignProc(
                                            int i
            )
            {
                return (MatrixAlignProc)this[i];
            }

        }

        private MatrixAlignment _alignHandle;
        private readonly Lock _alignmentLock = new();
        private volatile bool _alignmentReady;

        bool IL4Predictor.IsReadyForPrediction => _alignmentReady && !IsFullyPredicted;

        // Bind before prediction. The worker owns the context buffers for the duration of
        // this call. Only the kernel entry points are shared across the L4 domain.
        internal unsafe void InitAlignment(
                             scoped ReadOnlySpan<SimdContextSlot> contexts
        )
        {
            if (_alignmentReady) {
                return;
            }
            lock (_alignmentLock)
            {
                if (_alignmentReady) {
                    return;
                }

                // Keep operand indices even when prediction skips direct operands.
                MatrixAlignment handles = default;
                ReadOnlySpan<MatrixSimdInstruction> alignment = Operator.Alignment;
                for (int i = 0; i < alignment.Length; i++)
                {
                    MatrixSimdInstruction instruction = alignment[i];
                    ref readonly SimdContextSlot slot = ref contexts[instruction.ContextId];
                    handles[i] = (nuint)slot.GetAlignHandle(slot.Buffer, instruction);
                }
                _alignHandle = handles;
                _alignmentReady = true;
            }
        }

        // Axes are ordered outermost to innermost. The remaining quotient is the first index.
        private void DecodeBatch(
                     ulong batchIndex,
                     Span<MatrixAxisPosition> positions
        )
        {
            Debug.Assert(batchIndex < Operator.BatchCount);
            positions[Operator.AxisCount..].Clear();
            for (int i = Operator.AxisCount - 1; i > 0; i--)
            {
                ref readonly MatrixIterationAxis axis = ref Operator.Axes[i];
                (ulong quotient, ulong index) = ulong.DivRem(batchIndex, axis.Count);
                positions[i] = axis.GetPositionUnchecked(index);
                batchIndex = quotient;
            }
            if (Operator.AxisCount != 0) {
                positions[0] = Operator.Axes[0].GetPositionUnchecked(batchIndex);
            }
        }

        /// <summary>
        ///   Projects a batch once for all operands, independently of the L4 key.
        /// </summary>
        private unsafe int InitTaskDescription(
                     ulong batchIndex,
                     Span<L4.AddressSource> sources,
                     Span<MatrixAxisPosition> positions,
                     bool prefetchOnly = false
        )
        {
            DecodeBatch(batchIndex, positions);
            ReadOnlySpan<MatrixSimdInstruction> prefetch = Operator.Prefetch;
            ReadOnlySpan<MatrixSlicer> slicers = Operator.Slicers;
            ReadOnlySpan<MatrixIterationAxis> layout = Operator.Axes;
            uint* alignedWidths = stackalloc uint[MatrixOperator.MaxAxisCount];
            int count = 0;
            fixed (MatrixIterationAxis* axes = layout)
            fixed (MatrixAxisPosition* current = positions)
            {
                for (int i = 0; i < prefetch.Length; i++)
                {
                    if (prefetchOnly && prefetch[i].IsNone) {
                        continue;
                    }
                    ref readonly MatrixSlicer slicer = ref slicers[i];
                    MatrixAlignProc align = _alignHandle.GetAlignProc(i);
                    uint capacity = align(axes, current, alignedWidths);
                    sources[count++] = new L4.AddressSource
                    {
                        Address = slicer.GetAddress(layout, positions),
                        Size = checked(capacity * slicer.KernelSize),
                        PackInstruction = prefetch[i].Mask,
                        Description = checked(_descriptionBase + (uint)i)
                    };
                }
            }
            return count;
        }

            #endregion

        #region Synchronization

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

