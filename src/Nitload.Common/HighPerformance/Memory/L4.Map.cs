// -----------------------------------------------------------------------------
// file="L4.Map"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Nitload.Common.HighPerformance.Memory
{
    public unsafe partial class L4
    {

        private const int _low_predict = 512;

        private int _predict_count;
        private readonly int _predict_slow_path_count;
        private int _swiss_reader_counter;
        private int _swiss_swap_lock;
        private int _swiss_writer_lock;

        public partial Handle Map(AddressSource source)
        {
            /*
             * Map consumes a predicted access from the published Swiss table. A missing key
             * is a protocol error: Map never fills a miss on demand and never retries a miss.
             *
             * _predict_count measures published accesses not yet mapped, not cache lines or
             * completed tasks. _predict and _enter are predictor queue cursors; reaching the
             * queue tail means there is no more registered prediction work to refill from.
             *
             * 1. Select the path from the prediction-count snapshot. Below the low watermark,
             *    one caller may acquire the writer lock and refill if a predictor remains.
             *    If the queue is exhausted or the lock is held, use the guarded lookup.
             *    There is no separate exhaustion mode: keeping the guarded tail path avoids
             *    a separate restart protocol. Revisit only if measured task acquisition
             *    throughput shows that the tail path is a bottleneck.
             * 2. The writer predicts into the inactive table. On progress, it closes reader
             *    admission, drains registered readers, swaps tables, credits the new accesses,
             *    and prepares the old read table for the next refill. If the refill returns
             *    zero, continue with the already published table without swapping.
             * 3. Look up only in the published table. The writer still holds its lock; other
             *    callers below the upper watermark use TryGetAddress to register as readers.
             *    The high-water path skips registration. Its watermark is a routing hint,
             *    not a guarantee that the old table cannot be reused during lookup.
             * 4. On a hit, record the mapping, debit one predicted access, and return a handle.
             */
            CacheLineMetadata* handle;
            int predictCount = Volatile.Read(ref _predict_count);
            if (predictCount < _low_predict)
            {
                if (_predict < _enter && Interlocked.CompareExchange(ref _swiss_writer_lock, 1, 0) == 0)
                {
                    try
                    {
                        // Prediction: extend the window in the Swiss write table.
                        int effectivePredictionCount = Predict();
                        if (effectivePredictionCount > 0)
                        {
                            // Publication: block and drain registered readers before swapping tables.
                            _ = Interlocked.Exchange(ref _swiss_swap_lock, 1);
                            while (Volatile.Read(ref _swiss_reader_counter) != 0) { }

                            _addressMap.SwapBuffers();
                            _ = Interlocked.Add(ref _predict_count, effectivePredictionCount);
                            // Prepare the old read table for the next refill.
                            _addressMap.TryRehash();
                        }

                        // Lookup: read the published table while still holding the writer lock.
                        if (!_addressMap.TryGet(source, out handle)) {
                            throw new InvalidOperationException($"Unexpected map request: [address source: 0x{source.Address:x16}; layout profile: {source.Description:x16}].");
                        }
                    }
                    finally
                    {
                        _ = Interlocked.Exchange(ref _swiss_swap_lock, 0);
                        _ = Interlocked.Exchange(ref _swiss_writer_lock, 0);
                    }
                } else if (!TryGetAddress(source, out handle)) {
                    throw new InvalidOperationException($"Unexpected map request: [address source: 0x{source.Address:x16}; layout profile: {source.Description:x16}].");
                }
            } else if (predictCount < _low_predict + _predict_slow_path_count)
            {
                if (!TryGetAddress(source, out handle)) {
                    throw new InvalidOperationException($"Unexpected map request: [address source: 0x{source.Address:x16}; layout profile: {source.Description:x16}].");
                }
            } else if (!_addressMap.TryGet(source, out handle)) {
                throw new InvalidOperationException($"Unexpected map request: [address source: 0x{source.Address:x16}; layout profile: {source.Description:x16}].");
            }

            // Accounting: record the mapping and consume one predicted access.
            CacheLineMetadata* metadata = handle;
            metadata->IncreaseMapCount();

            nuint address = _baseAddress + metadata->Position;
            _ = Interlocked.Decrement(ref _predict_count);

            return new Handle(handle);
        }

        private bool TryGetAddress(AddressSource source, out CacheLineMetadata* handle)
        {
            while (true)
            {
                while (Volatile.Read(ref _swiss_swap_lock) != 0) { }

                _ = Interlocked.Increment(ref _swiss_reader_counter);
                if (Volatile.Read(ref _swiss_swap_lock) == 0)
                {
                    break;
                }

                _ = Interlocked.Decrement(ref _swiss_reader_counter);
            }

            try
            {
                return _addressMap.TryGet(source, out handle);
            }
            finally
            {
                _ = Interlocked.Decrement(ref _swiss_reader_counter);
            }
        }

    }
}

