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
    [InlineArray(256)]
    internal struct MatrixSchedulerBufferFragment
    {

        public MatrixParallelTask Task;

    }

    internal abstract unsafe class MatrixParallelScheduler : IL4Predictor<MatrixParallelTask>, IDisposable
    {

        protected const int MissionAwaitingPublication = -1;

        protected const int MissionPredictionCompleted = -2;
        protected const int MissionQueueFull = 0;
        protected const int MissionReserved = 1;

        private readonly MatrixParallelTask* _currentPack;

        private readonly int _capacity;
        private int _predictionCompleted;
        private int _syncCursor;
        private readonly Lock _consumeLock = new();

        private long _completedMissionCount;

        private long _consumeCursor;
        private long _predictCursor;
        private long _pubCursor;

        protected MatrixParallelScheduler() { }

        public int Id { get; set; }

        internal bool IsFullyCompleted => IsFullyPredicted &&
                                          Volatile.Read(ref _completedMissionCount) == Volatile.Read(ref _pubCursor);

        protected bool IsFullyPredicted => Volatile.Read(ref _predictionCompleted) != 0;

        public abstract int PredictMission(in Span<L4.AddressSource> RequiredBuffer);

        public bool TryGetNextMission(out MatrixParallelTask mission)
        {
            lock (_consumeLock)
            {
                long cursor = _consumeCursor;
                if (cursor == Volatile.Read(ref _pubCursor))
                {
                    mission = default;
                    return false;
                }
                mission = _currentPack[cursor % _capacity];
                Volatile.Write(ref _consumeCursor, cursor + 1);
                return true;
            }
        }

        internal void Init(TLSF.Handle handle, int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            _capacity = capacity;
            _currentPack = (MatrixParallelTask*)(ulong)handle.Address;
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

        protected abstract void InitTaskDescription(MatrixParallelTask* task);

        protected void PublishCurrentMission()
        {
            if (_pubCursor == _predictCursor) {
                throw new InvalidOperationException("No mission has been reserved.");
            }

            Volatile.Write(ref _pubCursor, _predictCursor);
        }

        /// <summary>
        ///   Reserves a slot for the single producer. The mission is not visible until published.
        /// </summary>
        protected int TryReserveMission(out MatrixParallelTask* task)
        {
            task = null;
            if (IsFullyPredicted) {
                return MissionPredictionCompleted;
            }
            long cursor = _predictCursor;
            if (cursor != _pubCursor) {
                return MissionAwaitingPublication;
            }
            if (cursor - Volatile.Read(ref _consumeCursor) >= _capacity) {
                return MissionQueueFull;
            }

            task = &_currentPack[cursor % _capacity];
            InitTaskDescription(task);
            _predictCursor = cursor + 1;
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

