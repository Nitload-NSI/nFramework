// -----------------------------------------------------------------------------
// file="MatrixCompute.Single"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Mathematics.Numeric.Linear;
using System;

namespace Nitload.Mathematics.Numeric
{
    public static unsafe partial class MatrixCompute
    {

        public static void Add(
                           Matrix<float> left,
                           Matrix<float> right,
                           Matrix<float> ans
        )
        {
            ArgumentNullException.ThrowIfNull(left, nameof(left));
            ArgumentNullException.ThrowIfNull(right, nameof(right));
            ArgumentNullException.ThrowIfNull(ans, nameof(ans));
            if ((left.ColumnLength != right.ColumnLength) ||
                (left.RowLength != right.RowLength) ||
                (left.ColumnLength != ans.ColumnLength) ||
                (left.RowLength != ans.RowLength)) {
                throw new MatrixDimensionMismatchException<float>(
                    left, right, ans
                    );
            }

            for (int row = 0; row < ans.RowLength; row++)
            {
                for (int column = 0; column < ans.ColumnLength; column++) {
                    ans[row, column] = left[row, column] + right[row, column];
                }
            }
        }

    }
}
