// -----------------------------------------------------------------------------
// file="MatrixRectangleStride"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Linear
{
    /// <summary>
    ///   Dimensions of the rectangle to pack and the source stride, all measured in kernels.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct MatrixRectangleStride(
                                  uint ColumnLength,
                                  uint RowLength,
                                  ulong SourceStride
    );
}

