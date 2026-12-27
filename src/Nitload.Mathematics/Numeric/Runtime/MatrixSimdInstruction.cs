// -----------------------------------------------------------------------------
// file="MatrixSimdInstruction"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Nitload.Mathematics.Numeric.Runtime
{
    [StructLayout(LayoutKind.Explicit, Size = 4)]
    public readonly struct MatrixSimdInstruction(
                           uint _mask
    )
    {

        internal static readonly MatrixSimdInstruction None = new(uint.MaxValue);
        internal bool IsNone => Mask == uint.MaxValue;

        internal bool IsFloatFmaPack => ContextId == 0 && TypeCode == 0 &&
            (MatrixPackType)OpCode is MatrixPackType.FmaLeft or MatrixPackType.FmaRight;

        internal uint PackGroup => IsFloatFmaPack ? uint.Max(1, (uint)NumericalModule.DefaultSIMDAlignment / 16) : 1;

        [FieldOffset(3)]
        public readonly byte ContextId;
        [FieldOffset(2)]
        public readonly byte TypeCode;
        [FieldOffset(0)]
        public readonly uint Mask = _mask;
        [FieldOffset(0)]
        public readonly ushort OpCode;

    }
}
