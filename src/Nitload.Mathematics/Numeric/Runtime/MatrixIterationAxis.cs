// -----------------------------------------------------------------------------
// file="MatrixIterationAxis"
// Project: ['.] nFramework
// Copyright (c) Nitload Space.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    /// <summary>
    ///   One logical batch. Offset and Width are measured in kernels.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct MatrixAxisPosition(ulong Offset, uint Index, uint Width);

    /// <summary>
    ///   Shared with nfn_matrix_axis. The first Remainder batches get one extra kernel.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct MatrixIterationAxis
    {

        internal static readonly MatrixIterationAxis Unsplit = new(0, 1, 0, 0);

        public readonly ulong Length;
        public readonly uint Count;
        public readonly uint Stride;
        public readonly uint Remainder;

        private MatrixIterationAxis(ulong length, uint count, uint stride, uint remainder)
        {
            Length = length;
            Count = count;
            Stride = stride;
            Remainder = remainder;
        }

        internal MatrixIterationAxis(ulong length, int recommendedStride)
        {
            ArgumentOutOfRangeException.ThrowIfZero(length);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(recommendedStride);
            Length = length;
            Count = checked((uint)ulong.Max(1, length / (ulong)recommendedStride));
            (ulong stride, ulong remainder) = ulong.DivRem(length, Count);
            Stride = checked((uint)stride);
            Remainder = (uint)remainder;
        }

        internal MatrixAxisPosition GetPositionUnchecked(ulong index)
        {
            (ulong Offset, uint Length) slice = GetSliceUnchecked(index);
            return new MatrixAxisPosition(slice.Offset, (uint)index, slice.Length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal (ulong Offset, uint Length) GetSlice(ulong index)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            return GetSliceUnchecked(index);
        }

        /// <summary>
        ///   Requires an index strictly below Count.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal (ulong Offset, uint Length) GetSliceUnchecked(ulong index)
        {
            Debug.Assert(index < Count);
            ulong offset = index * Stride + ulong.Min(index, Remainder);
            return (offset, Stride + (index < Remainder ? 1U : 0U));
        }

    }
}
