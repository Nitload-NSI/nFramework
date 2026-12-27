// -----------------------------------------------------------------------------
// file="ComputeContext"
// Project: ['.] nFramework
// Copyright (c) Nitload.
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
        public MatrixCacheIOIntrinsicArray            mat_io; // how mat pack in mk op
        public MatrixMultiKernelIntrinsicArray        mat_mk; // multi kernel compute
        public MatrixSingleKernelIntrinsicArray       mat_sk; // single kernel compute

        public MatrixComputeContext()
        {
            Unsafe.SkipInit(out this);
        }

        public readonly MatrixComputeProc GetMultiKernelMatrixComputeHandle(MatrixSimdInstruction instruction)
        {
            throw new NotSupportedException("Native matrix compute kernels do not yet support the four-pointer ABI.");
        }

        public readonly MatrixPackProc GetMultiKernelMatrixPackHandle(MatrixSimdInstruction instruction)
        {
            return (MatrixPackProc)mat_io[instruction.TypeCode][instruction.OpCode];
        }

        void ISimdContext.InitBySIMDID(
                          SIMDID id
        )
        {
            throw new NotSupportedException();
        }

    }

    #region io

    [InlineArray(4)]
    internal unsafe struct MatrixCacheIOIntrinsic
    {

        private nint handle;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly nint Get(
                             MatrixIntrinsicHandle index
        )
        {
            return this[(int)index];
        }

    }

    [InlineArray(MatrixElementType.IntrinsicCount)]
    internal unsafe struct MatrixCacheIOIntrinsicArray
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
        public readonly nint Get(
                             MatrixIntrinsicHandle index
        )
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
                             ulong scalar
        )
        {
            nint ptr = this[(int)index];
                ((delegate *
                  unmanaged[Cdecl]<MatrixKernel *, MatrixKernel *, MatrixKernel *, ulong, void>)
                         ptr)(left, right, ans, scalar);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly nint Get(
                             MatrixIntrinsicHandle index
        )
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
