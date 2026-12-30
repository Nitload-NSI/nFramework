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

        [FieldOffset(3)]
        public readonly byte ContextId;
        [FieldOffset(2)]
        public readonly byte TypeCode;
        [FieldOffset(0)]
        public readonly uint Mask = _mask;
        [FieldOffset(0)]
        public readonly ushort OpCode;

        internal bool IsNone => Mask == uint.MaxValue;

        internal bool IsFmaAns => ContextId == 0 && TypeCode is 0 or 1 &&
                                  (MatrixPackType)OpCode == MatrixPackType.FmaAns;
    }
}
