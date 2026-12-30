// -----------------------------------------------------------------------------
// file="MatrixSlicer"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    /// <summary>
    ///   Borrowed source address. Offsets and leading dimension are in kernels.
    ///   A negative minor axis denotes a linear run. Dense storage uses the full major length.
    /// </summary>
    internal readonly struct MatrixSlicer(
        ulong baseAddress, uint kernelSize, byte majorAxis = 0, sbyte minorAxis = -1,
        ulong leadingDimension = 0)
    {
        internal readonly ulong BaseAddress = baseAddress;
        internal readonly ulong LeadingDimension = leadingDimension;
        internal readonly uint KernelSize = kernelSize;
        internal readonly byte MajorAxis = majorAxis;
        internal readonly sbyte MinorAxis = minorAxis;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ulong GetAddress(
            ReadOnlySpan<MatrixIterationAxis> axes, ReadOnlySpan<MatrixAxisPosition> positions)
        {
            checked
            {
                ulong offset = positions[MajorAxis].Offset;
                if (MinorAxis >= 0)
                {
                    ulong stride = LeadingDimension == 0 ? axes[MajorAxis].Length : LeadingDimension;
                    offset += positions[MinorAxis].Offset * stride;
                }
                return BaseAddress + offset * KernelSize;
            }
        }
    }
}
