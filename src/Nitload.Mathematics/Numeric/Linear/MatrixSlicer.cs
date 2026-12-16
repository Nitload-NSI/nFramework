// -----------------------------------------------------------------------------
// file="MatrixSlicer"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Linear
{
    /// <summary>
    ///   Dimensions of the rectangle to pack and the source stride, all measured in kernels.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct MatrixRectangleStride(uint ColumnLength, uint RowLength, uint SourceStride);

    public class MatrixSlicer
    {

        internal static readonly MatrixSlicer Empty = new();
        /*
         * Slicer is something similar to:
         * for(i = 0;i < minor;i++)
         * {
         *      for(j = 0;j < major;j++)
         *      {
         *          slice
         *      }
         * }
         */

        private uint i, j;

        // Axis lengths are measured in kernels. The counts below are numbers of slices.
        private readonly uint major_length, minor_length;
        private readonly uint
            major_stride,
            minor_stride,
            major_additional_count,
            minor_additional_count,
            major_count,
            minor_count;

        private MatrixSlicer() { }

        public MatrixSlicer(
               ulong major_count,
               ulong minor_count,
               int recommended_major_stride = 1024,
               int recommended_minor_stride = 1024)
        {
            ArgumentOutOfRangeException.ThrowIfZero(major_count);
            ArgumentOutOfRangeException.ThrowIfZero(minor_count);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(recommended_major_stride);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(recommended_minor_stride);

            checked
            {
                // Each step covers at least one kernel, so its axis length bounds the step count.
                major_length = (uint)major_count;
                minor_length = (uint)minor_count;

                this.major_count = uint.Max(1U, major_length / (uint)recommended_major_stride);
                this.minor_count = uint.Max(1U, minor_length / (uint)recommended_minor_stride);

                (major_stride, major_additional_count) = uint.DivRem(major_length, this.major_count);
                (minor_stride, minor_additional_count) = uint.DivRem(minor_length, this.minor_count);
            }
        }

        public bool TrygetOffset(ulong batchIndex, out ulong offset, out uint fastStride, out uint slowStride)
        {
            if (batchIndex >= (ulong)major_count * minor_count)
            {
                offset = 0;
                fastStride = 0;
                slowStride = 0;
                return false;
            }

            (ulong slow, ulong fast) = ulong.DivRem(batchIndex, major_count);
            uint i = (uint)slow;
            uint j = (uint)fast;

            fastStride = j;
            slowStride = i;

            uint slow_offset = GetAxisOffset(i, minor_stride, minor_additional_count);
            uint fast_offset = GetAxisOffset(j, major_stride, major_additional_count);

            if (slow_offset >= minor_length || fast_offset >= major_length)
            {
                offset = 0;
                return false;
            }

            offset = ((ulong)slow_offset * major_length) + fast_offset;

            return true;
        }

        /// <summary>
        ///   Gets the packing rectangle for the zero-based slice indices from <see ///  
        ///   cref="TrygetOffset" />.
        /// </summary>
        /// <param name="fastStride">
        ///   Column slice index (inner loop).
        /// </param>
        /// <param name="slowStride">
        ///   Row slice index (outer loop).
        /// </param>
        /// <param name="slice">
        ///   The rectangle in kernels, or the default value if it does not fit.
        /// </param>
        public bool TryGetSlice(uint fastStride, uint slowStride, out MatrixRectangleStride slice)
        {
            if (fastStride >= major_count || slowStride >= minor_count)
            {
                slice = default;
                return false;
            }

            uint columnEnd = GetAxisOffset(fastStride + 1, major_stride, major_additional_count);
            uint rowEnd = GetAxisOffset(slowStride + 1, minor_stride, minor_additional_count);
            if (columnEnd > major_length || rowEnd > minor_length)
            {
                slice = default;
                return false;
            }

            uint columnLength = major_stride + (fastStride < major_additional_count ? 1U : 0U);
            uint rowLength = minor_stride + (slowStride < minor_additional_count ? 1U : 0U);
            slice = new MatrixRectangleStride(columnLength, rowLength, major_length);
            return true;
        }

        internal static bool IsNullOrEmpty(MatrixSlicer ms)
        {
            return ms is null || ReferenceEquals(ms, Empty);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint GetAxisOffset(uint index, uint stride, uint additionalCount)
        {
            return (stride * index) + uint.Min(index, additionalCount);
        }

    }

    /*
    /// <summary>Defines the batch grid for a matrix.</summary>
    public sealed class MatrixSlicer<T> where T : unmanaged, INumber<T>
    {

        private MatrixSlicer(Matrix<T> matrix, int columnStep, int rowStep, MatrixSliceDirection direction)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columnStep);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rowStep);

            Matrix = matrix;
            Direction = direction;
            ulong slicesPerRow = ((ulong)matrix.KernelColumnLength + (ulong)columnStep - 1) / (ulong)columnStep;
            ulong slicesPerColumn = ((ulong)matrix.KernelRowLength + (ulong)rowStep - 1) / (ulong)rowStep;
            SliceCount = slicesPerRow * slicesPerColumn;
        }

        public Matrix<T> Matrix { get; }

        public MatrixSliceDirection Direction { get; }

        /// <summary>Number of logical slices, including slices outside a stored triangle.</summary>
        public ulong SliceCount { get; }

        /// <summary>Creates a slicer with column and row steps in kernel blocks.</summary>
        public static MatrixSlicer<T> Create(
            Matrix<T> matrix,
            int columnStep,
            int rowStep,
            MatrixSliceDirection direction = MatrixSliceDirection.ColumnThenRow)
        {
            ArgumentNullException.ThrowIfNull(matrix);
            if (direction is not (MatrixSliceDirection.ColumnThenRow or MatrixSliceDirection.RowThenColumn)) {
                throw new ArgumentOutOfRangeException(nameof(direction));
            }
            return matrix.Layout switch
            {
                MatrixLayout.DenseRectangle or MatrixLayout.UpperTriangle or MatrixLayout.LowerTriangle =>
                    new MatrixSlicer<T>(matrix, columnStep, rowStep, direction),
                _ => throw new ArgumentException("The matrix layout cannot be sliced.", nameof(matrix)),
            };
        }

        /// <summary>Returns an empty slice for a valid zero-based batch index.</summary>
        public bool TryGetSlice(ulong batchIndex, out MatrixSlice slice)
        {
            slice = default;
            return batchIndex < SliceCount;
        }
    }
    /**/
}

