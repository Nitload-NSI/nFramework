// -----------------------------------------------------------------------------
// file="ComputeContext"
// Project: ['.] nFramework
// Copyright (c) Nitload Space.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal unsafe struct MatrixComputeContext : ISimdContext
    {

        public delegate *unmanaged[Cdecl]<char *, int, int> city_hash_simplify; // city_hash_simplify
        public delegate *unmanaged[Cdecl]<int, ulong> factorial_simd; // factorial_simd
        public delegate                              *unmanaged[Cdecl]<Vector4 *, Vector4 *, void>
                                                      vec_f32_normalize_3; // f32_normalize_3
        public MatrixAlignIntrinsicArray              mat_al;
        public MatrixCacheIOIntrinsicArray            mat_io; // how mat pack in mk op
        public MatrixMultiKernelIntrinsicArray        mat_mk; // multi kernel compute
        public MatrixSingleKernelIntrinsicArray       mat_sk; // single kernel compute

        public readonly MatrixAlignProc GetMultiKernelMatrixAlignHandle(MatrixSimdInstruction instruction)
        {
            return (MatrixAlignProc)mat_al[instruction.TypeCode][instruction.OpCode];
        }

        public readonly MatrixComputeProc GetMultiKernelMatrixComputeHandle(MatrixSimdInstruction instruction)
        {
            return (MatrixComputeProc)mat_mk[instruction.TypeCode][instruction.OpCode];
        }

        public readonly MatrixPackProc GetMultiKernelMatrixPackHandle(MatrixSimdInstruction instruction)
        {
            return (MatrixPackProc)mat_io[instruction.TypeCode][instruction.OpCode];
        }

        void ISimdContext.InitBySIMDID(SIMDID id)
        {
            throw new NotSupportedException();
        }

    }

    #region alignment

    [InlineArray(4)]
    internal struct MatrixAlignIntrinsic
    {

        private nint handle;

    }

    [InlineArray(MatrixElementType.IntrinsicCount)]
    internal struct MatrixAlignIntrinsicArray
    {

        private MatrixAlignIntrinsic e0;

    }

        #endregion

    #region io

    [InlineArray(4)]
    internal struct MatrixCacheIOIntrinsic
    {

        private nint handle;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly nint Get(MatrixIntrinsicHandle index)
        {
            return this[(int)index];
        }

    }

    [InlineArray(MatrixElementType.IntrinsicCount)]
    internal struct MatrixCacheIOIntrinsicArray
    {

        private MatrixCacheIOIntrinsic e0;

    }

        #endregion

    #region mk

    [InlineArray(10)]
    internal unsafe struct MatrixMultiKernelIntrinsic
    {

        private nint handle; //f32_panel_mul

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly nint Get(MatrixIntrinsicHandle index)
        {
            return this[(int)index];
        }

    }

    [InlineArray(MatrixElementType.IntrinsicCount)]
    internal unsafe struct MatrixMultiKernelIntrinsicArray
    {

        private MatrixMultiKernelIntrinsic e0;

    }

        #endregion

    #region sk

    [InlineArray(10)]
    internal unsafe struct MatrixSingleKernelIntrinsic
    {

        private nint handle; //f32_panel_mul

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly void Call(
                             MatrixIntrinsicHandle index,
                             MatrixKernel *left,
                             MatrixKernel *right,
                             MatrixKernel *ans,
                             ulong scalar)
        {
            nint ptr = this[(int)index];
                ((delegate *
                  unmanaged[Cdecl]<MatrixKernel *, MatrixKernel *, MatrixKernel *, ulong, void>)
                         ptr)(left, right, ans, scalar);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly nint Get(MatrixIntrinsicHandle index)
        {
            return this[(int)index];
        }

    }

    [InlineArray(MatrixElementType.IntrinsicCount)]
    internal unsafe struct MatrixSingleKernelIntrinsicArray
    {

        private MatrixSingleKernelIntrinsic e0;

    }

#endregion
}
