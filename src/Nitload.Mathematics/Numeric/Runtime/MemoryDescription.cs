// -----------------------------------------------------------------------------
// file="MatrixParallelTaskMemoryDescription"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal readonly struct MatrixOperand()
    {
        internal required MatrixSlicer Slicer { get; init; }
        internal MatrixSimdInstruction Prefetch { get; init; } = MatrixSimdInstruction.None;
        internal MatrixSimdInstruction WriteBack { get; init; } = MatrixSimdInstruction.None;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    internal struct MatrixPredictSource
    {

        [FieldOffset(12)] public MatrixSimdInstruction PackInstruction;
        [FieldOffset(8)] public uint Size;
        [FieldOffset(0)] public ulong Address;
        [FieldOffset(16)]public ulong Config;

        public readonly L4.AddressSource ToAddressSource(
                                         ulong description
        )
        {
            return new L4.AddressSource
            {
                Address = Address,
                Size = Size,
                PackInstruction = PackInstruction.Mask,
                Description = description,
            };
        }

    }

    [InlineArray(MatrixParallelTaskDescription.SourceCount)]
    internal struct MatrixParallelTaskDescription
    {

        internal const int SourceCount = 4;

        private MatrixPredictSource _source;

    }
}

