// -----------------------------------------------------------------------------
// file="L4.SwissTable"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System.Buffers;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Nitload.Common.HighPerformance.Memory
{
    public sealed unsafe partial class L4
    {

        private const int IdealCount = WindowSize * WindowCount; //16384
        private const int OffsetOfBucket = IdealCount;
        private const int WindowCount = 1 << WindowCountLog;
        private const int WindowCountLog = 10;
        private const int WindowSize = 16;

        private static readonly int TableBufferSize =
            IdealCount + (IdealCount * Unsafe.SizeOf<KeyValuePair>());
        internal static readonly int BufferSize = TableBufferSize * 2;

        private enum SwissControl : byte
        {

            Empty = 0b10000000,
            Deleted = 0b10000001

        }

        [StructLayout(LayoutKind.Explicit)]
        internal struct KeyValuePair
        {

            [FieldOffset(24)]public CacheLineMetadata* Value;

            [FieldOffset(0)]public AddressSource Key;

        }
        /*
        [InlineArray(BucketCapacity)]
        internal struct KeyArray
        {

            private AddressSource _element0;

        }

        internal struct SwissBucket
        {

            public KeyArray Keys;
            public fixed ulong Values[BucketCapacity];

        }
        /**/

        internal unsafe struct SwissEnumerator(byte* buffer, int begins_at = 0)
        {

            private readonly KeyValuePair* _buckets = (KeyValuePair*)(buffer + IdealCount);
            private readonly Vector128<byte>* _control_bytes = (Vector128<byte>*)buffer;
            private bool _group_loaded = false;
            private int _current_group = (begins_at / 16) & (WindowCount - 1);
            private int _current_mask = 0;
            private int _current_offset = 0;
            private int _visited_group = 0;

            public KeyValuePair* Current
            {
                get
                {
                    KeyValuePair* bucket = &_buckets[_current_group * WindowSize + CurrentOffset];
                    return bucket;
                }
            }

            public readonly int CurrentOffset => (_current_group * WindowSize) + _current_offset;

            public bool MoveNext()
            {
                while (_visited_group < WindowCount)
                {
                    // load a window
                    if (!_group_loaded)
                    {
                        if (Sse42.IsSupported)
                        {
                            _current_mask = SwissReaderX86.CompareOccupiedMask(*(_control_bytes + _current_group));
                        } else
                        {
                            throw new PlatformNotSupportedException();
                        }
                        _group_loaded = true;
                    }

                    // load the first occupied slot in the window
                    if (_current_mask != 0)
                    {
                        _current_offset = BitOperations.TrailingZeroCount(_current_mask);
                        _current_mask &= _current_mask - 1;
                        return true;
                    }

                    // move to the next window
                    _current_group = (_current_group + 1) & (WindowCount - 1);
                    _visited_group++;
                    _group_loaded = false;
                }
                return false;
            }

        }

        internal unsafe struct SwissTable : IDisposable
        {

            private byte* _buffer_write;
            private int _delete_count;
            private ulong _published_buffer;

            private SwissTable(byte* buffers)
            {
                _published_buffer = (ulong)buffers;
                _buffer_write = buffers + TableBufferSize;
                InitializeBuffer(buffers);
                InitializeBuffer(_buffer_write);
            }

            internal byte* ReadBufferForLockFreeBenchmark => (byte*)Volatile.Read(ref _published_buffer);

            internal readonly byte* WriteBufferForLockFreeBenchmark => _buffer_write;

            public void Dispose()
            {
                _ = Interlocked.Exchange(ref _published_buffer, 0);
                _buffer_write = null;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void RemoveAtOffset(int offset)
            {
                _buffer_write[offset] = (byte)SwissControl.Deleted;
                _delete_count++;
            }

            /// <summary>
            ///   Publishes the write buffer. The caller must provide the phase barrier around this
            ///   operation.
            /// </summary>
            public void SwapBuffers()
            {
                ulong previousBuffer = Interlocked.Exchange(ref _published_buffer, (ulong)_buffer_write);
                _buffer_write = (byte*)previousBuffer;
            }

            /// <summary>
            ///   Writes to the inactive buffer. The caller must serialize all writes.
            /// </summary>
            public bool TryAddOrSet(AddressSource key, CacheLineMetadata* value)
            {
                if (Sse42.IsSupported) {
                    return SwissWriterX86.TryAddOrSet(_buffer_write, key, value, ref _delete_count);
                }

                throw new NotImplementedException("The Swiss backend is not implemented for this ISA.");
            }

            /// <summary>
            ///   Reads the published buffer. The caller must prevent swaps until all reads finish.
            /// </summary>
            public bool TryGet(AddressSource key, out CacheLineMetadata* value)
            {
                byte* publishedBuffer = (byte*)Volatile.Read(ref _published_buffer);
                if (Sse42.IsSupported) {
                    return SwissReaderX86.TryGet(publishedBuffer, key, out value);
                }

                throw new NotImplementedException("The Swiss backend is not implemented for this ISA.");
            }

            /// <summary>
            ///   Reads the inactive write buffer. The caller must serialize this query with all
            ///   writes.
            /// </summary>
            public readonly bool TryGetWrite(AddressSource key, out CacheLineMetadata* value)
            {
                if (Sse42.IsSupported) {
                    return SwissReaderX86.TryGet(_buffer_write, key, out value);
                }

                throw new NotImplementedException("The Swiss backend is not implemented for this ISA.");
            }

            public void TryRehash()
            {
                if (_delete_count < 2048)
                {
                    NativeMemory.Copy((byte*)_published_buffer, _buffer_write, (nuint)TableBufferSize);
                    return;
                }
                try
                {
                    SwissEnumerator e = new((byte*)_published_buffer);
                    InitializeBuffer(_buffer_write);
                    if (Sse42.IsSupported)
                    {
                        while (e.MoveNext())
                        {
                            KeyValuePair* kvp = e.Current;
                            if (!SwissWriterX86.TryAddOrSet(_buffer_write, kvp->Key, kvp->Value, ref _delete_count)) {
                                throw new InvalidOperationException("The Swiss table could not fit all active entries during rehash.");
                            }
                        }
                        _delete_count = 0;
                    } else
                    {
                        throw new PlatformNotSupportedException();
                    }
                }
                catch (Exception)
                {
                    NativeMemory.Copy(_buffer_write, (byte*)_published_buffer, (nuint)TableBufferSize);
                    throw;
                }
            }

            // Removes from the inactive buffer. The caller must serialize all writes.
            public bool TryRemove(AddressSource key, out CacheLineMetadata* value)
            {
                if (Sse42.IsSupported)
                {
                    return SwissWriterX86.TryRemove(_buffer_write, key, out value, ref _delete_count);
                } else
                {
                    throw new NotImplementedException("The Swiss backend is not implemented for this ISA.");
                }
            }

            internal static SwissTable Create(byte* buffers)
            {
                ArgumentNullException.ThrowIfNull(buffers);
                return new SwissTable(buffers);
            }

            // Enumerates the write buffer; the caller must serialize writers and prevent swaps.
            internal readonly SwissEnumerator GetWriteBufferEnumerator(int begins_at = 0)
            {
                return new SwissEnumerator(_buffer_write, begins_at);
            }

            private static void InitializeBuffer(byte* buffer)
            {
                Unsafe.InitBlock(buffer, (byte)SwissControl.Empty, IdealCount);
            }

        }

    }
}

