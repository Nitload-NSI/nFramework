// -----------------------------------------------------------------------------
// file="SImdContextManager"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Nitload.Mathematics.Numeric.Runtime
{
    public static class SimdContextManager
    {

        private static int _min_context_id = 1;             // 0 is reserved for the default context
        private static readonly List<SimdContextSlot> _slots = [SimdContext<MatrixComputeContext>.Slot];
        private static readonly Lock _lock = new();

        internal static int LeastUnusedContextId => _min_context_id;

        public static int GetContextId<TContext>() where TContext : unmanaged, ISimdContext
        {
            int id = SimdContext<TContext>.Id;
            if (id == 0 && !SimdContext<TContext>.IsDefault) {
                throw new InvalidOperationException($"The context of type {typeof(TContext).FullName} has not been registered.");
            }
            return id;
        }

        public static int RegisterContext<TContext>(
        ) where TContext : unmanaged, ISimdContext
        {
            if (SimdContext<TContext>.Id != 0) {
                return SimdContext<TContext>.Id;
            }
            lock (_lock)
            {
                int id = _min_context_id;
                _min_context_id++;
                SimdContext<TContext>.Id = id;
                _slots.Add(SimdContext<TContext>.Slot);
                return id;
            }
        }

        internal static SimdContextSlot GetContextSlot(
                                        int contextId
        )
        {
            return _slots[contextId];
        }

    }

    internal unsafe struct SimdContextSlot
    {

        public delegate* managed<void*, MatrixSimdInstruction, delegate* unmanaged[Cdecl]<MatrixParallelTask*, void>> GetMKHandle { get; init; }

        public delegate* managed<void*, MatrixSimdInstruction, delegate* unmanaged[Cdecl]<L4.AddressSource*, void*, uint, void>> GetPackHandle { get; init; }

        public delegate* managed<void*, SIMDID, void> InitBySIMDID { get; init; }

        public void* Buffer { get; set; }

        public int Size { get; init; }

    }

    internal unsafe struct SimdContext<TContext> where TContext : unmanaged, ISimdContext
    {

        internal static bool IsDefault { get; } = typeof(TContext) == typeof(MatrixComputeContext);

        public static int Id;

        internal static SimdContextSlot Slot { get; } = new()
        {
            GetMKHandle = &GetMultiKernelMatrixComputeHandle,
            GetPackHandle = &GetMultiKernelMatrixPackHandle,
            InitBySIMDID = &InitBySIMDID,
            Size = Unsafe.SizeOf<TContext>()
        };

        /*
        unsafe delegate *unmanaged[Cdecl]<MatrixParallelTask *, void>
                         GetMultiKernelMatrixComputeHandle(
                         MatrixSimdInstruction instruction
        );
        */
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static delegate* unmanaged[Cdecl]<MatrixParallelTask*, void>
                         GetMultiKernelMatrixComputeHandle(
                         void* contextPtr,
                         MatrixSimdInstruction instruction
        )
        {
            return ((TContext*)contextPtr)->GetMultiKernelMatrixComputeHandle(instruction);
        }

        /*
        unsafe delegate *unmanaged[Cdecl]<MatrixParallelTask *, void>
                         GetMultiKernelMatrixPackHandle(
                         MatrixSimdInstruction instruction
        );
        */
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static delegate* unmanaged[Cdecl]<L4.AddressSource*, void*, uint, void>
                         GetMultiKernelMatrixPackHandle(
                         void* contextPtr,
                         MatrixSimdInstruction instruction
        )
        {
            return ((TContext*)contextPtr)->GetMultiKernelMatrixPackHandle(instruction);
        }

        /*
        void InitBySIMDID(
             SIMDID id
        );
        */
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void InitBySIMDID(
                            void* contextPtr,
                            SIMDID id
        )
        {
            ((TContext*)contextPtr)->InitBySIMDID(id);
        }

    }
}
