// -----------------------------------------------------------------------------
// file="MatrixParallelScheduler"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using System.Runtime.CompilerServices;
using TLSF = Nitload.Common.HighPerformance.Memory.TwoLayerSegregatedFitAllocator;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal abstract unsafe class MatrixParallelScheduler : IL4Predictor, IDisposable
    {

        protected const int MissionAwaitingPublication = -1;

        protected const int MissionPredictionCompleted = -2;
        protected const int MissionQueueFull = 0;
        protected const int MissionReserved = 1;

        private MatrixParallelTaskDescription* _predictedTasks;

        private int _capacity;
        private int _predictionCompleted;
        private int _syncCursor;
        private readonly Lock _consumeLock = new();

        private ulong _completedMissionCount;

        private ulong _consumeCursor;
        private ulong _predictCursor;
        private ulong _pubCursor;

        public int Id { get; set; }

        internal bool IsFullyCompleted => IsFullyPredicted &&
                                          Volatile.Read(ref _completedMissionCount) == Volatile.Read(ref _pubCursor);

        protected bool IsFullyPredicted => Volatile.Read(ref _predictionCompleted) != 0;

        public abstract int PredictMission(in Span<L4.AddressSource> RequiredBuffer);

        internal bool TryGetNextMission(Span<L4.AddressSource> sources, out ulong batchIndex)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(sources.Length, MatrixParallelTaskDescription.SourceCount);
            MatrixParallelTaskDescription description;
            lock (_consumeLock)
            {
                batchIndex = _consumeCursor;
                if (batchIndex == Volatile.Read(ref _pubCursor))
                {
                    return false;
                }
                // Copy the record before the producer can reuse its slot.
                description = _predictedTasks[batchIndex % (uint)_capacity];
                Volatile.Write(ref _consumeCursor, batchIndex + 1);
            }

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

        internal MatrixSimdInstruction BuildComputeTask(
            ulong batchIndex, ReadOnlySpan<nuint> mappedAddresses, out MatrixParallelTask task)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(mappedAddresses.Length, MatrixParallelTask.OperandCount);
            task = default;
            MatrixSimdInstruction instruction = ConfigureComputeTask(batchIndex, ref task);
            for (int i = 0; i < MatrixParallelTask.OperandCount; i++) {
                if (mappedAddresses[i] != 0) {
                    task.Buffer[i].Address = mappedAddresses[i];
                }
            }
            return instruction;
        }

        internal void Init(TLSF.Handle handle, int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            _capacity = capacity;
            _predictedTasks = (MatrixParallelTaskDescription*)(ulong)handle.Address;
        }

        internal void ReportMissionCompleted()
        {
            _ = Interlocked.Increment(ref _completedMissionCount);
        }

        /// <summary>
        ///   Marks the end of production after the last mission has been published.
        /// </summary>
        protected void CompletePrediction()
        {
            if (_predictCursor != _pubCursor) {
                throw new InvalidOperationException("The final mission has not been published.");
            }
            _ = Interlocked.Exchange(ref _predictionCompleted, 1);
        }

        protected abstract void InitTaskDescription(ulong batchIndex, ref MatrixParallelTaskDescription task);

        /// <summary>
        ///   Resolves the pack descriptions for this batch's operand slices. The predictor
        ///   and workers may call this concurrently and must produce the same descriptions.
        /// </summary>
        protected abstract void GetPackDescriptions(ulong batchIndex, Span<ulong> descriptions);

        protected abstract MatrixSimdInstruction ConfigureComputeTask(ulong batchIndex, ref MatrixParallelTask task);

        /// <summary>
        ///   Advances the cursor that limits which missions workers can acquire.
        ///   Call from the prediction producer after the corresponding L4 mappings are visible.
        /// </summary>
        internal void AdvancePublishedCursor(int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            if ((ulong)count > _predictCursor - _pubCursor) {
                throw new ArgumentOutOfRangeException(nameof(count), "Cannot advance past the predicted missions.");
            }
            Volatile.Write(ref _pubCursor, _pubCursor + (ulong)count);
        }

        /// <summary>
        ///   Caches one batch's sources and returns its L4 requests for prediction.
        ///   The batch is claimable only after its mappings have been published.
        /// </summary>
        protected int TryReserveMission(Span<L4.AddressSource> requiredBuffer, out int sourceCount)
        {
            sourceCount = 0;
            if (IsFullyPredicted) {
                return MissionPredictionCompleted;
            }
            ulong batchIndex = _predictCursor;
            if (batchIndex != _pubCursor) {
                return MissionAwaitingPublication;
            }
            if (batchIndex - Volatile.Read(ref _consumeCursor) >= (uint)_capacity) {
                return MissionQueueFull;
            }

            ulong nextCursor = checked(batchIndex + 1);
            MatrixParallelTaskDescription task = default;
            InitTaskDescription(batchIndex, ref task);

            Span<ulong> packDescriptions = stackalloc ulong[MatrixParallelTaskDescription.SourceCount];
            packDescriptions.Clear();
            GetPackDescriptions(batchIndex, packDescriptions);
            for (int i = 0; i < packDescriptions.Length; i++)
            {
                ref readonly MatrixPredictedSource source = ref task[i];
                if (source.Address != 0) {
                    requiredBuffer[sourceCount++] = source.ToAddressSource(packDescriptions[i]);
                }
            }
            _predictedTasks[batchIndex % (uint)_capacity] = task;
            _predictCursor = nextCursor;
            return MissionReserved;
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


        #region dispose

        public void Dispose()
        {
            Dispose(disposing:true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
        }

        #endregion
    }
}

