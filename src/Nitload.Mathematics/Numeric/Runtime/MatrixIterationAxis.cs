// -----------------------------------------------------------------------------
// file="MatrixIterationAxis"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    /// <summary>
    ///   Offset and Length address the source. AlignedLength includes zero lanes in L4.
    /// </summary>
    internal readonly record struct MatrixAxisPosition(
                                    ulong Index,
                                    ulong Count,
                                    ulong Offset,
                                    uint Length,
                                    uint AlignedLength
    );

    /// <summary>
    ///   A contiguous kernel partition, independent of scheduling order.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct MatrixIterationAxis
    {

        private readonly uint additional_count;
        private readonly uint alignedLongStride;
        private readonly uint alignedStride;
        private readonly uint stride;
        internal readonly ulong Count;

        private MatrixIterationAxis(
                MatrixIterationAxis axis,
                uint alignment
        )
        {
            this = axis;
            alignedStride = Align(stride, alignment);
            alignedLongStride = additional_count == 0 ?
                                alignedStride :
                                Align((ulong)stride + 1, alignment);
        }

        internal MatrixIterationAxis(
                 ulong length,
                 int recommendedStride,
                 uint alignment = 1
        )
        {
            ArgumentOutOfRangeException.ThrowIfZero(length);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(recommendedStride);
            Count = ulong.Max(1, length / (ulong)recommendedStride);
            (ulong width, ulong remainder) = ulong.DivRem(length, Count);
            stride = checked((uint)width);
            additional_count = checked((uint)remainder);
            this = WithAlignment(alignment);
        }

        internal ulong Length => (Count * stride) + additional_count;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static uint Align(
                             ulong width,
                             uint alignment
        )
        {
            return checked((uint)((width + alignment - 1) / alignment * alignment));
        }

        internal MatrixAxisPosition GetPositionUnchecked(
                                    ulong index
        )
        {
            (ulong Offset, uint Length) slice = GetSliceUnchecked(index);
            return new MatrixAxisPosition(index, Count, slice.Offset, slice.Length,
                                          index < additional_count ?
                                          alignedLongStride :
                                          alignedStride);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal (ulong Offset, uint Length) GetSlice(
                                             ulong index
        )
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            return GetSliceUnchecked(index);
        }

        /// <summary>
        ///   Requires an index strictly below Count.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal (ulong Offset, uint Length) GetSliceUnchecked(
                                             ulong index
        )
        {
            Debug.Assert(index < Count);
            ulong offset = (index * stride) + ulong.Min(index, additional_count);
            return (offset, stride + (index < additional_count ? 1U : 0U));
        }

        // Preserve the existing partition, including the longer leading slices.
        internal MatrixIterationAxis WithAlignment(
                                     uint alignment
        )
        {
            ArgumentOutOfRangeException.ThrowIfZero(alignment);
            return new MatrixIterationAxis(this, alignment);
        }

    }
}
