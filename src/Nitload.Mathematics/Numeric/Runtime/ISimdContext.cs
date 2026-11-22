// -----------------------------------------------------------------------------
// file="ISimdContext"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;

namespace Nitload.Mathematics.Numeric.Runtime
{
    public interface ISimdContext
    {

        unsafe delegate *unmanaged[Cdecl]<MatrixParallelTask *, void>
                         GetMultiKernelMatrixComputeHandle(
                         MatrixSimdInstruction instruction
        );

        unsafe delegate *unmanaged[Cdecl]<MatrixParallelTask *, void>
                         GetMultiKernelMatrixPackHandle(
                         MatrixSimdInstruction instruction
        );

        void InitBySIMDID(
             SIMDID id
        );

    }
}
