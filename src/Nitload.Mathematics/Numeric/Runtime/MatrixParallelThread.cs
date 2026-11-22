// -----------------------------------------------------------------------------
// file="MatrixParallelThread"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using System.Collections.Generic;
using System.Data;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal enum MatrixThreadState : int
    {

        Born = 0,
        Ready = 1,
        Running = 2,
        Idle = 4,
        Retired = 8,

    }

    public sealed unsafe partial class MatrixParallelThread : L4AwareThread
    {

        private const int ContextAllocSize = 1 * MiB;

        private const int MiB = 1024 * 1024;
        private const int ThreadStackSize = 8 * MiB;

        private MatrixComputeContext *_context;

        // private readonly MatrixParallelTask* _currentTask;
        // private readonly ManualResetEventSlim _resetEvent;

        // private volatile MatrixThreadState _target;

        public MatrixParallelThread() : base(ThreadStackSize) { }

        public ThreadPriority AfterWork { get; set; }

        internal SIMDID Simd { get; private set; }

        public bool Equals(MatrixParallelThread? other)
        {
            return (other is not null) && ReferenceEquals(this, other);
        }

        protected override void CustomizeDispose()
        {
            throw new NotImplementedException();
        }

        protected override void CustomizeInitialization()
        {
            throw new NotImplementedException();
        }

        protected override void ThreadMain()
        {
            if (Simd.Mask != 0)
            {
                SIMDID                feature = new(GetSimdId());
                MatrixComputeContext *contextPtr = stackalloc MatrixComputeContext[1];
                _ = MatrixParallel.LoadIntrinsicFunction(contextPtr, feature.Mask);
                Simd = feature;
                _context = contextPtr;
            }
            MatrixParallelTask *taskPtr = stackalloc MatrixParallelTask[4];
            State = L4AwareThreadState.Ready;

            Span<L4.Handle> handles = stackalloc L4.Handle[4];
            Span<bool> handle_map_sp = stackalloc bool[4];
            for (int i = 0; i < 4; i++) {
                handles[i] = default;
            }

            while (true)
            {
                // Thread self = Thread.CurrentThread;
                // _resetEvent.Wait();
                // _resetEvent.Reset();
                if (Disposed)
                {
                    break;
                }
                /*
                if (_target == MatrixThreadState.Idle)
                {
                    State = MatrixThreadState.Idle;
                    continue;
                }
                /**/
                State = L4AwareThreadState.Idle;
                State = L4AwareThreadState.Running;
                ManagedThread.Priority = ThreadPriority.Highest;

                L4 l4 = BindedL4!;
                while (l4.TryGetCurrentPredictor(out IL4Predictor? predictor))
                {
                    MatrixParallelScheduler schedualer =
                                (predictor as MatrixParallelScheduler)!;

                    while (schedualer.TryGetNextMission(out MatrixParallelTask mission))
                    {
                        // do prefetch and do mission here
                        int fetch_not_ready_count = 0;
                        for (int i = 0; i < 4; i++)
                        {
                            ref MatrixParallelSource src = ref mission.Buffer[i];
                            if (src.SourceAddress != 0)
                            {
                                L4.Handle handle = l4.Map(src.Source);
                                handles[i] = handle;
                                L4.FetchState fetch_state = FetchSync(src.Source, handle);
                                if (fetch_state != L4.FetchState.HasFetched)
                                {
                                    fetch_not_ready_count++;
                                    handle_map_sp[i] = true;
                                }
                                src.MappedAddress = handle.Address;
                            }
                        }
                        while (fetch_not_ready_count > 0)
                        {
                            Thread.SpinWait(1);
                            for (int i = 0; i < 4; i++)
                            {
                                ref MatrixParallelSource src = ref mission.Buffer[i];
                                if (src.SourceAddress != 0)
                                {
                                    bool b = !(FetchSync(src.Source, handles[i]) == L4.FetchState.HasFetched);
                                    if (b)
                                    {
                                        handle_map_sp[i] = b;
                                        fetch_not_ready_count--;
                                        src.MappedAddress = handles[i].Address;
                                    }
                                }
                            }
                        }

                        // main compute phase

                        MatrixSimdInstruction compute_instruction =
                                        mission.ComputeInstruction;
                        delegate *unmanaged[Cdecl]<MatrixParallelTask *, void> func_ptr =
                                        _context->GetMultiKernelMatrixComputeHandle(
                                                compute_instruction);

                        func_ptr(&mission);

                        // release L4 handles
                        for (int i = 0; i < 4; i++)
                        {
                            handles[i].Dispose();
                            handle_map_sp[i] = false;
                        }
                    }

                    if (schedualer.TryGetAsyncHandle())
                    {
                        l4.DropPredictor(schedualer);
                        schedualer.ReturnAsyncHandle();
                    }
                }

                ManagedThread.Priority = AfterWork;
                State = L4AwareThreadState.Idle;
            }
            State = L4AwareThreadState.Retired;
        }

        private L4.FetchState FetchSync(L4.AddressSource requiredBuffer, L4.Handle handle)
        {
            ref byte state_r = ref Unsafe.As<L4.FetchState, byte>(ref handle._handle->FetchState);
            byte state_not = (byte)L4.FetchState.OnFetching,
                state_on = (byte)L4.FetchState.NotFetched,
                state_complete = (byte)L4.FetchState.HasFetched;
            if (Interlocked.CompareExchange(ref state_r, state_on, state_not) == state_not)
            {
                // get context and petch memory;
                _ = Interlocked.Exchange(ref state_r, state_complete);
            }
            return (L4.FetchState)Volatile.Read(ref state_r);
        }

        // private List<ISimdContext*>

#pragma warning disable CA5393
        [LibraryImport(Native.LibName, EntryPoint = "nfn_get_simd_level_local")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
        private static partial ulong GetSimdId();

#pragma warning restore CA5393
    }
}
