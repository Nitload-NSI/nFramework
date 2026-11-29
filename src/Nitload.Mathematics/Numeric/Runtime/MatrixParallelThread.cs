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

        public MatrixParallelThread() : base(ThreadStackSize) { }

        public ThreadPriority AfterWork { get; set; }

        internal SIMDID SimdAbility { get; private set; }

        internal bool CanAcceptDispatch => !IsStopRequested &&
            State is (L4AwareThreadState.Idle or L4AwareThreadState.Running);

        public bool Equals(
                    MatrixParallelThread? other
        )
        {
            return (other is not null) && ReferenceEquals(this, other);
        }

        protected override void CustomizeDispose()
        {
            foreach (SimdContextSlot ptr in _context_arr[_first_native_heap_context..]) {
                NativeMemory.Free(ptr.Buffer);
            }
        }

        protected override void CustomizeInitialization()
        {
            // throw new NotImplementedException();
        }

        protected override void ThreadMain()
        {
            /*
             * Run on the bound logical core using a thread-local SIMD context. The base
             * worker binds the core before entering this method and marks the thread retired
             * when it exits.
             *
             * 1. Detect the local SIMD capabilities and load the default context when needed.
             *    Allocate the per-thread task and L4 handle buffers, then mark the thread ready.
             * 2. Wait for a current L4 predictor, checking for a stop request while idle. Once
             *    found, mark the thread running and raise its priority for the work phase.
             * 3. Take published missions from the current scheduler. For each nonzero source,
             *    map its predicted L4 line, start or check its fetch, and recheck sources while
             *    the pending counter is positive. Store the mapped addresses in the mission copy.
             * 4. Select the compute handle from the default context, execute the mission,
             *    release its L4 handles, and report completion to the scheduler.
             * 5. After the mission queue is empty, attempt to drop the predictor under its
             *    async handle, then check for another current predictor. Once this scan ends,
             *    load any newly registered contexts and restore the idle priority and state.
             *
             * Stop requests are checked at the outer loop, while waiting for a predictor,
             * and before entering the work phase; they do not interrupt a running kernel.
             * L4 Map treats an unpredicted source as an error rather than fetching on a miss.
             */
            // Local SIMD: load the default context for this core before entering the work loop.
            if (SimdAbility.Mask == 0)
            {
                SIMDID feature = new(GetSimdId());
                MatrixComputeContext *contextPtr = stackalloc MatrixComputeContext[1];
                _ = MatrixParallel.LoadIntrinsicFunction(contextPtr, feature.Mask);
                SimdAbility = feature;
                _context = contextPtr;
                remained_size -= Unsafe.SizeOf<MatrixComputeContext>();
            }
            MatrixParallelTask *taskPtr = stackalloc MatrixParallelTask[4];
            State = L4AwareThreadState.Ready;

            Span<L4.Handle> handles = stackalloc L4.Handle[4];
            Span<bool> handle_map_sp = stackalloc bool[4];
            Span<nuint> mapped_addresses = stackalloc nuint[4];
            for (int i = 0; i < 4; i++) {
                handles[i] = default;
                handle_map_sp[i] = false;
            }

            // Idle: wait for a current predictor or a stop request.
            while (!IsStopRequested)
            {
                State = L4AwareThreadState.Idle;
                L4 l4 = BindedL4!;
                IL4Predictor predictor;

                SpinWait spinner = new();
                while (!l4!.TryGetCurrentPredictor(out predictor))
                {
                    spinner.SpinOnce();
                    if (IsStopRequested) {
                        return;
                    }
                }

                State = L4AwareThreadState.Running;
                ManagedThread.Priority = ThreadPriority.Highest;

                if (IsStopRequested)
                {
                    break;
                }
                // Scheduler: consume published missions from each current predictor.
                do
                {
                    MatrixParallelScheduler schedualer =
                                (predictor as MatrixParallelScheduler)!;

                    while (schedualer.TryGetNextMission(out MatrixParallelTask mission))
                    {
                        // Map and fetch: map each source and start or check its L4 fetch.
                        int fetch_not_ready_count = 0;
                        for (int i = 0; i < 4; i++)
                        {
                            ref MatrixParallelSource src = ref mission.Buffer[i];
                            if (src.SourceAddress != 0)
                            {
                                L4.Handle handle = l4.Map(src.Source);
                                handles[i] = handle;
                                mapped_addresses[i] = l4.GetAddress(handle);
                                L4.FetchState fetch_state = FetchSync(src.Source, handle, mapped_addresses[i]);
                                if (fetch_state != L4.FetchState.HasFetched)
                                {
                                    fetch_not_ready_count++;
                                    handle_map_sp[i] = true;
                                } else
                                {
                                    src.MappedAddress = mapped_addresses[i];
                                }
                            }
                        }
                        // Fetch wait: recheck sources while the pending count is nonzero.
                        while (fetch_not_ready_count > 0)
                        {
                            Thread.SpinWait(1);
                            for (int i = 0; i < 4; i++)
                            {
                                ref MatrixParallelSource src = ref mission.Buffer[i];
                                if (handle_map_sp[i] &&
                                    FetchSync(src.Source, handles[i], mapped_addresses[i]) == L4.FetchState.HasFetched)
                                {
                                    handle_map_sp[i] = false;
                                    fetch_not_ready_count--;
                                    src.MappedAddress = mapped_addresses[i];
                                }
                            }
                        }

                        // Compute: resolve the operation through this thread's default context.

                        MatrixSimdInstruction compute_instruction =
                                        mission.ComputeInstruction;
                        delegate* unmanaged[Cdecl]<MatrixParallelTask*, void> func_ptr =
                                        _context->GetMultiKernelMatrixComputeHandle(
                                                compute_instruction);

                        func_ptr(&mission);

                        // Completion: release L4 handles before reporting the mission complete.
                        for (int i = 0; i < 4; i++)
                        {
                            handles[i].Dispose();
                            handle_map_sp[i] = false;
                        }
                        schedualer.ReportMissionCompleted();
                    }

                    // Queue transition: attempt to drop the current predictor under its handle.
                    if (schedualer.TryGetAsyncHandle())
                    {
                        l4.DropPredictor(schedualer);
                        schedualer.ReturnAsyncHandle();
                    }
                } while (l4.TryGetCurrentPredictor(out predictor));

                // Context update: load newly registered contexts after scanning predictors.
                if (_context_arr.Length != SimdContextManager.LeastUnusedContextId)
                {
                    SimdContextSlot[] new_contect_arr = new SimdContextSlot[SimdContextManager.LeastUnusedContextId];
                    _context_arr.AsSpan().CopyTo(new_contect_arr);
                    for (int i = _context_arr.Length; i < new_contect_arr.Length; i++)
                    {
                        SimdContextSlot slot = SimdContextManager.GetContextSlot(i);
                        if (remained_size > slot.Size && _first_native_heap_context == 0)
                        {
#pragma warning disable CA2014
                            byte* _ptr = stackalloc byte[slot.Size];
#pragma warning restore CA2014
                            remained_size -= slot.Size;
                            new_contect_arr[i] = slot;
                            new_contect_arr[i].Buffer = _ptr;
                            slot.InitBySIMDID(_ptr, SimdAbility);
                        } else
                        {
                            byte* _ptr = (byte*)NativeMemory.Alloc((nuint)slot.Size);
                            new_contect_arr[i] = slot;
                            new_contect_arr[i].Buffer = _ptr;
                            slot.InitBySIMDID(_ptr, SimdAbility);
                            _first_native_heap_context = _first_native_heap_context == 0 ?
                                                         i :
                                                         _first_native_heap_context;
                        }
                    }
                    _context_arr = new_contect_arr;
                }

                // Idle transition: restore the priority used between work phases.
                ManagedThread.Priority = AfterWork;
                State = L4AwareThreadState.Idle;
            }
            State = L4AwareThreadState.Retired;
        }

        private L4.FetchState FetchSync(
                              L4.AddressSource requiredBuffer,
                              L4.Handle handle,
                              nuint mappedAddress
        )
        {
            ref byte state_r = ref Unsafe.As<L4.FetchState, byte>(ref handle._handle->FetchState);
            byte state_not = (byte)L4.FetchState.NotFetched,
                state_on = (byte)L4.FetchState.OnFetching,
                state_complete = (byte)L4.FetchState.HasFetched;
            L4.AddressSource src = requiredBuffer;
            if (Interlocked.CompareExchange(ref state_r, state_on, state_not) == state_not)
            {
                MatrixSimdInstruction instruction = new(src.PackInstruction);
                ref SimdContextSlot slot = ref _context_arr[instruction.ContextId];
                delegate* unmanaged[Cdecl]<L4.AddressSource*, void*, uint, void> pack_handle =
                    instruction.ContextId == 0 ?
                    _context->GetMultiKernelMatrixPackHandle(instruction) :
                    slot.GetPackHandle(slot.Buffer, instruction);
                pack_handle(&src, (void*)mappedAddress, handle.Size);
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


        #region context

        private const int ContextAllocSize = 1 * MiB;
        private const int MiB = 1024 * 1024;
        private const int ThreadStackSize = 8 * MiB;
        private int _first_native_heap_context = 0;
        private int remained_size = ContextAllocSize;
        private MatrixComputeContext *_context;
        private SimdContextSlot[] _context_arr = new SimdContextSlot[4];

    #endregion
    }
}

