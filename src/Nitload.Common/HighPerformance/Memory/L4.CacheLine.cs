// -----------------------------------------------------------------------------
// file="L4.CacheLine"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System.Runtime.InteropServices;

namespace Nitload.Common.HighPerformance.Memory
{
    public partial class L4
    {

        internal enum AllocationState : byte
        {

            SpareOrCollect = 0,
            Free = 1,
            Alloc = 2,

        }

        public enum FetchState : byte
        {

            NotFetched = 0,
            OnFetching = 1,
            HasFetched = 2,

        }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        public struct AddressSource : IEquatable<AddressSource>
        {

            [FieldOffset(8)] internal ulong SizeAndPackInstruction;

            [FieldOffset(12)] public uint PackInstruction;
            [FieldOffset(8)] public uint Size;
            [FieldOffset(16)] public ulong Address;
            [FieldOffset(0)] public ulong Description;

            public readonly bool Equals(
                                 AddressSource other
            )
            {
                return this == other;
            }

            public override readonly bool Equals(
                                          object? obj
            )
            {
                return obj is AddressSource source && Equals(source);
            }

            public override readonly int GetHashCode()
            {
                return HashCode.Combine(Address, SizeAndPackInstruction, Description);
            }

            public static bool operator !=(
                                        AddressSource left,
                                        AddressSource right
            )
            {
                return !(left == right);
            }

            public static bool operator ==(
                                        AddressSource left,
                                        AddressSource right
            )
            {
                return left.Address == right.Address &&
                       left.SizeAndPackInstruction == right.SizeAndPackInstruction &&
                       left.Description == right.Description;
            }

        }

        [StructLayout(LayoutKind.Explicit, Size = 32, Pack = 32)]
        internal struct CacheLineMetadata
        {

            internal const uint MaxBufferSize = 0xFFFFFFFF - 64U;

            [FieldOffset(31)] internal AllocationState State;

            public static uint SizeOf { get; } = (uint)Unsafe.SizeOf<CacheLineMetadata>();

            /// <summary>
            ///   only available in L4.Predict()
            /// </summary>
            public void CheckCount()
            {
                uint count = Volatile.Read(ref ConsumeCount);
                if (ushort.MaxValue < count)
                {
                    uint delta = unchecked(0u - count);
                    _ = Interlocked.Add(ref ConsumeCount, delta);
                    _ = Interlocked.Add(ref MapCount, delta);
                    _ = Interlocked.Add(ref PredictCount, delta);
                }
            }

            public void IncreaseConsumeCount()
            {
                unchecked {
                    _ = Interlocked.Increment(ref ConsumeCount);
                }
            }

            public void IncreaseMapCount()
            {
                unchecked {
                    _ = Interlocked.Increment(ref MapCount);
                }
            }

            public void IncreasePredictCount()
            {
                unchecked {
                    _ = Interlocked.Increment(ref PredictCount);
                }
            }

            #region tlsf linked list

            [FieldOffset(0)] public short NextLevel;
            [FieldOffset(2)] public short NextNear;
            [FieldOffset(4)] public short PreviousLevel;
            [FieldOffset(6)] public short PreviousNear;

            #endregion

            #region buffer

            // Payload offset from the L4 arena base.
            [FieldOffset(8)] public uint Position;
            [FieldOffset(12)] public uint SizeMask;

            #endregion

            #region count

            [FieldOffset(16)] public uint PredictCount;
            [FieldOffset(20)] public uint MapCount;
            [FieldOffset(24)] public uint ConsumeCount;
            [FieldOffset(28)] internal FetchState FetchState;

        #endregion
        }

#pragma warning disable IDE0032
        [StructLayout(LayoutKind.Explicit, Size = 8)]
        public unsafe struct Handle : IDisposable
        {

            [FieldOffset(0)] internal CacheLineMetadata* _handle;

            internal Handle(
                     CacheLineMetadata* handle
            )
            {
                _handle = handle;
            }

            [Obsolete("You should not create a CacheLineHandle instance outside a L4", true)]
            public Handle()
            {
                throw new NotSupportedException($"You should not create a {nameof(Handle)} instance outside a {nameof(L4)}");
            }

            public readonly nuint Offset => _handle->Position;

            public readonly uint Size => _handle->SizeMask;

            public void Dispose()
            {
                if (_handle == null) {
                    return;
                }
                _ = Interlocked.Increment(ref _handle->ConsumeCount);
                _handle = null;
            }

        }
#pragma warning restore IDE0032
    }
}

