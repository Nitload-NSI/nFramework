// -----------------------------------------------------------------------------
// file="MatrixComputeContext"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Mathematics.Numeric.Runtime;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Internal
{
    internal enum MatrixIntrinsicHandle : ushort
    {

        Add = 0,
        Fill = 1,
        ScalarMul = 2,
        Sub = 3,
        Transpose = 4,
        ClearPanel = 5,
        Fma = 6,
        PackFmaLeft = 7,
        PackFmaRight = 8,
        Pivot = 9,

    }

    internal enum MatrixPackType : ushort
    {

        NoOp = 0,
        FmaLeft = 1,
        FmaRight = 2,
        FmaAns = 3,

    }

    [StructLayout(LayoutKind.Explicit, Size = 2)]
    public struct MatrixElementType
    {

        public const int IntrinsicCount = 0x0a;

        public static readonly MatrixElementType F32 = new(0x0004);
        public static readonly MatrixElementType F64 = new(0x0108);
        public static readonly MatrixElementType I08 = new(0x0201);
        public static readonly MatrixElementType I16 = new(0x0302);
        public static readonly MatrixElementType I32 = new(0x0404);
        public static readonly MatrixElementType I64 = new(0x0508);
        public static readonly MatrixElementType U08 = new(0x0601);
        public static readonly MatrixElementType U16 = new(0x0702);
        public static readonly MatrixElementType U32 = new(0x0804);
        public static readonly MatrixElementType U64 = new(0x0908);

        [FieldOffset(0)] internal readonly int Mask;
        [FieldOffset(1)] public readonly ushort IntrinsicNode;

        [FieldOffset(0)] public readonly ushort Size;

        private MatrixElementType(
                ushort mask
        )
        {
            Unsafe.SkipInit(out this);
            Unsafe.SkipInit(out Size);
            Unsafe.SkipInit(out IntrinsicNode);
            this.Mask = mask;
        }

        [Obsolete("Do not use this constructor. Use pre-defined ones from static fields.", true)]
        public MatrixElementType()
        {
            throw new NotSupportedException("Do not use this constructor. Use pre-defined ones from static fields.");
        }

        public override readonly bool Equals(
                                      object? obj
        )
        {
            return (obj is MatrixElementType type) && (Mask == type.Mask);
        }

        public override readonly int GetHashCode()
        {
            return Mask;
        }

    }
}
