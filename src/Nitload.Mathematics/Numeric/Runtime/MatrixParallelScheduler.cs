// -----------------------------------------------------------------------------
// file="MatrixParallelScheduler"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Mathematics.Numeric.Linear;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal sealed class MatrixParallelScheduler : IL4Predictor, IDisposable
    {

        private int _predictionCompleted;
        private int _syncCursor;
        private readonly Lock _consumeLock = new();

        private readonly MatrixParallelTaskMemoryDescription _description;

        private ulong _completedMissionCount;
        private ulong _consumeCursor;
        private ulong _predictCursor;

        private ulong _pubCursor;

        public int Id { get; set; }

        internal bool IsFullyCompleted => IsFullyPredicted &&
                                          Volatile.Read(ref _completedMissionCount) == Volatile.Read(ref _pubCursor);

        private bool IsFullyPredicted => Volatile.Read(ref _predictionCompleted) != 0;

        #region dispose

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }

            #endregion

        public int PredictMission(in Span<L4.AddressSource> requiredBuffer)
        {
            ulong batch_idx = Interlocked.Increment(ref _predictCursor) - 1;
            int span_idx = 0;
            for (int i = 0; i < 4; i++)
            {
                if (_description.TryGetSlicer(i, out MatrixSlicer slicer))
                {
                    // make L4.Addr source and add to span
                }
            }
            throw new NotImplementedException();
        }

        internal MatrixSimdInstruction BuildComputeTask(
                                       ulong batchIndex,
                                       ReadOnlySpan<nuint> mappedAddresses,
                                       out MatrixParallelTask task)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(mappedAddresses.Length, MatrixParallelTask.OperandCount);
            task = default;
            MatrixSimdInstruction instruction = ConfigureComputeTask(batchIndex, ref task);
            for (int i = 0; i < MatrixParallelTask.OperandCount; i++)
            {
                if (mappedAddresses[i] != 0) {
                    task.Buffer[i].Address = mappedAddresses[i];
                }
            }
            return instruction;
        }

        internal void ReportMissionCompleted()
        {
            _ = Interlocked.Increment(ref _completedMissionCount);
        }

        internal bool TryGetNextMission(Span<L4.AddressSource> sources, out ulong batchIndex)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(sources.Length, MatrixParallelTaskDescription.SourceCount);
            lock (_consumeLock)
            {
                batchIndex = _consumeCursor;
                if (batchIndex == Volatile.Read(ref _pubCursor)) {
                    return false;
                }
                Volatile.Write(ref _consumeCursor, batchIndex + 1);
            }

            MatrixParallelTaskDescription description = default;
            InitTaskDescription(batchIndex, ref description);
            Span<ulong> packDescriptions = stackalloc ulong[MatrixParallelTaskDescription.SourceCount];
            packDescriptions.Clear();
            GetPackDescriptions(batchIndex, packDescriptions);
            for (int i = 0; i < packDescriptions.Length; i++)
            {
                ref readonly MatrixPredictedSource source = ref description[i];
                sources[i] = source.Address == 0 ? default : source.ToAddressSource(packDescriptions[i]);
            }
            return true;
        }

        /// <summary>
        ///   Advances the cursor that limits which missions workers can acquire. Call from the
        ///   prediction producer after the corresponding L4 mappings are visible.
        /// </summary>
        private void AdvancePublishedCursor(int count)
        {
            /*
             * safe calling
            
            
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            if ((ulong)count > _predictCursor - _pubCursor) {
                throw new ArgumentOutOfRangeException(nameof(count), "Cannot advance past the predicted missions.");
            }
            /**/
            Volatile.Write(ref _pubCursor, _pubCursor + (ulong)count);
        }

        /// <summary>
        ///   Marks the end of production after the last mission has been published.
        /// </summary>
        private void CompletePrediction()
        {
            if (_predictCursor != _pubCursor) {
                throw new InvalidOperationException("The final mission has not been published.");
            }
            _ = Interlocked.Exchange(ref _predictionCompleted, 1);
        }

        private MatrixSimdInstruction ConfigureComputeTask(ulong batchIndex, ref MatrixParallelTask task)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        ///   Resolves the pack descriptions for this batch's operand slices. The predictor and
        ///   workers may call this concurrently and must produce the same descriptions.
        /// </summary>
        private void GetPackDescriptions(ulong batchIndex, Span<ulong> descriptions)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        ///   Prediction and consumption must resolve the same sources independently for a batch.
        /// </summary>
        private void InitTaskDescription(ulong batchIndex, ref MatrixParallelTaskDescription task)
        {
            throw new NotImplementedException();
        }

        #region sync handle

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

