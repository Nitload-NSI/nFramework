// -----------------------------------------------------------------------------
// file="L4.Predict"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nitload.Common.HighPerformance.Memory
{
    public unsafe partial class L4
    {

        private int _active_line_count;

        private int _last_evict_pos;

        internal partial int Predict()
        {
            /*
             * Predict extends the window in the inactive Swiss table. The caller serializes
             * writers and owns publication; this method neither swaps buffers nor updates
             * the published access count.
             *
             * 1. Check the current predictor. At the queue tail, return zero before setting
             *    up the address buffer or touching the Swiss table.
             * 2. Read a group of predicted addresses. Update the prediction count for existing
             *    keys, or allocate and insert new cache lines. At the active-line limit, try
             *    eviction; an early return here can leave part of the current group processed.
             * 3. Add each fully processed group to the access total. Stop once the total reaches
             *    2048, or advance to the next predictor when the current one returns no work.
             * 4. Return the access total, not the number of new cache lines. A zero return alone
             *    does not distinguish an exhausted queue from an early stop during refill.
             */


            // Queue entry: exit before setting up the refill when no predictor remains.
            if (!TryGetCurrentPredictor(out IL4Predictor? p) || !p.IsReadyForPrediction)
            {
                return 0;
            }
            int total_count = 0, count;
            Span<L4.AddressSource> as_sp = stackalloc L4.AddressSource[4];
            SwissEnumerator e = _addressMap.GetWriteBufferEnumerator();

            // Input: read one group of addresses from the current predictor.
            Predict:
            while ((count = p.PredictMission(in as_sp)) > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    // Write table: reuse an existing entry or make room for a new cache line.
                    if (_addressMap.TryGetWrite(as_sp[i], out CacheLineMetadata* map_handle_adr))
                    {
                        L4.CacheLineMetadata* map_handle = map_handle_adr;
                        map_handle->IncreasePredictCount();
                        map_handle->CheckCount();
                    } else
                    {
                        if (_active_line_count >= MaxActiveCacheLineCount)
                        {
                            int retry = 0;
                            const int max_retry = 3;
                            for (; retry < max_retry && EvictOnce(ref e); retry++) {
                                e = _addressMap.GetWriteBufferEnumerator(_last_evict_pos);
                            }
                            if (retry >= max_retry)
                            {
                                // Early exit: retain the eviction cursor and count only completed groups.
                                _last_evict_pos = e.CurrentOffset;
                                return total_count;
                            }
                            _active_line_count--;
                        }

                        uint size = as_sp[i].Size;
                        int handle_idx = _bufferAllocator.Alloc(size);
                        L4.CacheLineMetadata* handle = _bufferAllocator.MetadataAt(handle_idx);
                        handle->IncreasePredictCount();
                        if (!_addressMap.TryAddOrSet(as_sp[i], handle)) {
                            throw new InvalidOperationException();
                        }
                        _active_line_count++;
                    }
                }

                // Refill budget: credit a complete group before checking the limit.
                total_count += count;
                if (total_count >= 2048)
                {
                    _last_evict_pos = e.CurrentOffset;
                    return total_count;
                }
            }

            // Leave an unbound predictor current so a worker can initialize it.
            if (MoveNextPredictor() && TryGetCurrentPredictor(out p) && p.IsReadyForPrediction)
            {
                goto Predict;
            }
            _last_evict_pos = e.CurrentOffset;
            return total_count;
        }

        private bool EvictOnce(
                     ref SwissEnumerator e
        )
        {
            while (e.MoveNext())
            {
                KeyValuePair* kvp = e.Current;
                L4.CacheLineMetadata* handle = kvp->Value;
                if (Volatile.Read(ref handle->ConsumeCount) == Volatile.Read(ref handle->PredictCount))
                {
                    // evict
                    int offset = e.CurrentOffset;
                    _addressMap.RemoveAtOffset(offset);
                    _bufferAllocator.Free(handle);
                    return true;
                }
            }
            return false;
        }

        #region Queue

        private volatile int _consume;
        private volatile int _enter;
        private volatile int _predict;

        private int _queue_sync;

        internal void DropPredictor(
                      IL4Predictor predictor
        )
        {
            if (predictor is null) {
                return;
            }
            SpinWait sp = new();
            while (Interlocked.CompareExchange(ref _queue_sync, 1, 0) != 0) {
                sp.SpinOnce();
            }

            try
            {
                unchecked
                {
                    // A direct mission remains at the head without advancing the prediction cursor.
                    if (_consume == _predict && _predict < _enter &&
                        ReferenceEquals(_ring[(byte)_predict], predictor))
                    {
                        int head = _predict;
                        _predict = head + 1;
                        _ring[(byte)head] = default!;
                        _consume = head + 1;
                        return;
                    }
                    for (int i = _consume; i < _predict; i++)
                    {
                        byte idx = (byte)i;
                        if (ReferenceEquals(predictor, _ring[idx]))
                        {
                            int end = _predict;
                            for (int move = i; move < end - 1; move++) {
                                _ring[(byte)move] = _ring[(byte)(move + 1)];
                            }
                            _ring[(byte)(end - 1)] = default!;
                            _predict = end - 1;
                            return;
                        }
                    }
                }
            }
            finally
            {
                _ = Interlocked.Exchange(ref _queue_sync, 0);
            }
        }

        internal bool MoveNextPredictor()
        {
            int cur = Interlocked.Increment(ref _predict);
            return cur < _enter;
        }

        internal void RegistPredictor(
                      IL4Predictor predictor
        )
        {
            if (predictor is null) {
                return;
            }
            SpinWait sp = new();

            wait_for_spare:
            WaitForSpare();

            while (Interlocked.CompareExchange(ref _queue_sync, 1, 0) != 0) {
                sp.SpinOnce();
            }
            if (_enter - _consume >= PredictorRingCapacity)
            {
                _ = Interlocked.Exchange(ref _queue_sync, 0);
                goto wait_for_spare;
            }

            try
            {
                unchecked
                {
                    byte idx = (byte)_enter;
                    _ring[idx] = predictor;
                    _enter++;
                }
            }
            finally
            {
                _ = Interlocked.Exchange(ref _queue_sync, 0);
            }
        }

        internal bool TryGetCurrentPredictor(
                      out IL4Predictor predictor
        )
        {
            int cur = _predict;
            if (cur >= _enter)
            {
                predictor = default!;
                return false;
            }
            unchecked
            {
                predictor = _ring[(byte)cur];
                return predictor != null && cur == _predict;
            }
        }

        private void WaitForSpare()
        {
            int spin_count = 0;

            while (_enter - _consume >= PredictorRingCapacity)
            {
                switch (spin_count)
                {
                    case < 1024:
                        spin_count++;
                        break;
                    case < 65536:
                        spin_count++;
                        Thread.SpinWait(1);
                        break;
                    default:
                        Thread.Sleep(1);
                        break;
                }
            }
        }

        #endregion
    }
}
