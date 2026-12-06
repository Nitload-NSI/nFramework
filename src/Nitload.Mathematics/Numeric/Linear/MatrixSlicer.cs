// -----------------------------------------------------------------------------
// file="MatrixSlicer"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Numerics;

namespace Nitload.Mathematics.Numeric.Linear
{
    /// <summary>How much of a slice is present in the matrix's block storage.</summary>
    public enum MatrixSliceCoverage
    {

        None,
        Partial,
        Full,

    }

    /// <summary>Which axis advances first as the batch index increases.</summary>
    public enum MatrixSliceDirection
    {

        /// <summary>Advance across columns within a row, then move to the next row.</summary>
        ColumnThenRow,

        /// <summary>Advance down rows within a column, then move to the next column.</summary>
        RowThenColumn,

    }

    /// <summary>Placeholder for a matrix slice description.</summary>
    public readonly record struct MatrixSlice;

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
}
