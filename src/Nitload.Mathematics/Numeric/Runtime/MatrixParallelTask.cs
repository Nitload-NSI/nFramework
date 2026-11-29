// -----------------------------------------------------------------------------
// file="MatrixParallelTask"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    [InlineArray(4)]
    public struct MatrixParallelSourceArray
    {

        private MatrixParallelSource _source;

    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    public struct MatrixParallelSource
    {

        #region source

        [FieldOffset(0)]
        internal L4.AddressSource Source;
        [FieldOffset(8)]
        public uint Size;
        [FieldOffset(12)]
        public MatrixSimdInstruction PackInstruction;
        [FieldOffset(16)]
        public ulong SourceAddress;
        [FieldOffset(16)]
        public ulong MappedAddress;
        [FieldOffset(0)]
        public MatrixPackToL4Configuration Description;

        #endregion
    }

    [StructLayout(LayoutKind.Explicit)]
    public unsafe struct MatrixParallelTask
    {

        public MatrixParallelTask()
        {
            Unsafe.SkipInit(out this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Copy(MatrixParallelTask *source, MatrixParallelTask *target)
        {
            System.Buffer.MemoryCopy(source, target, sizeof(MatrixParallelTask), sizeof(MatrixParallelTask));
        }

        #region mask

        [FieldOffset(64)]
        private M512 Hi;
        [FieldOffset(0)]
        private M512 Lo;

        #endregion

        #region layout

        [FieldOffset(0)]
        public MatrixParallelSourceArray Buffer;
        [FieldOffset(96)]
        internal MatrixSimdInstruction ComputeInstruction;
        [FieldOffset(100)]
        private uint _reverse4;
        [FieldOffset(104)]
        private ulong _reserved8;
        [FieldOffset(112)]
        public M128 ScalarPack;

        public override readonly bool Equals(object obj)
        {
            return (obj is not null) && (obj is MatrixParallelTask task) && Hi.Equals(task.Hi) && Lo.Equals(task.Lo);
        }

        public override readonly int GetHashCode()
        {
            return Hi.GetHashCode();
        }

        public static bool operator ==(MatrixParallelTask left, MatrixParallelTask right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(MatrixParallelTask left, MatrixParallelTask right)
        {
            return !(left == right);
        }

        #endregion
    }
}

