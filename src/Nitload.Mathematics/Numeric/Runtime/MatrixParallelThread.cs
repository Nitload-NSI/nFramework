// -----------------------------------------------------------------------------
// file="MatrixParallelThread"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using Nitload.Mathematics.Numeric.Linear;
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

        internal bool CanAcceptDispatch => !IsStopRequested &&
                                           State is L4AwareThreadState.Idle or L4AwareThreadState.Running;

        internal SIMDID SimdAbility { get; private set; }

        public bool Equals(
                    MatrixParallelThread? other
        )
        {
            return (other is not null) && ReferenceEquals(this, other);
        }

        protected override void CustomizeDispose()
        {
            for (int i = _first_native_heap_context; i < _context_arr.Length; i++) {
                NativeMemory.Free(_context_arr[i].Buffer);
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
             * 3. Take published missions from the current scheduler and expand their L4 requests
             *    into worker-local storage. Map and fetch each active source.
             * 4. Build the compute task with the ready operands, select the kernel, execute it,
             *    release its L4 handles, and report completion to the scheduler.
             * 5. When no published missions remain, attempt to drop the predictor under its
             *    async handle, then check for another current predictor. Once this scan ends,
             *    restore the idle priority and state.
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
                *contextPtr = default;
                _ = MatrixParallel.LoadIntrinsicFunction(contextPtr, feature.Mask);
                SimdAbility = feature;
                _context_arr[0] = SimdContext<MatrixComputeContext>.Slot;
                _context_arr[0].Buffer = contextPtr;
                remained_size -= Unsafe.SizeOf<MatrixComputeContext>();
            }

            // resources in thread stack
            const int capacity = MatrixOperator.MaxOperandCount;
            Span<L4.AddressSource> sources = stackalloc L4.AddressSource[capacity];
            Span<L4.Handle> handles = stackalloc L4.Handle[capacity];
            Span<bool> pendingFetches = stackalloc bool[capacity];
            Span<nuint> mappedAddresses = stackalloc nuint[capacity];
            Span<MatrixAxisPosition> positions = stackalloc MatrixAxisPosition[MatrixOperator.MaxAxisCount];

            pendingFetches.Clear();
            State = L4AwareThreadState.Ready;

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
                    // do compute work
                    MatrixParallelScheduler scheduler = (MatrixParallelScheduler)predictor;

                    // Allocate per-thread SIMD contexts for each predictor context ID,
                    // initializing them with the local SIMD ability.
                    int contextCount = SimdContextManager.LeastUnusedContextId;
                    if (_context_arr.Length < contextCount)
                    {
                        int first = _context_arr.Length;
                        Array.Resize(ref _context_arr, contextCount);
                        for (int i = first; i < contextCount; i++)
                        {
                            ref SimdContextSlot slot = ref _context_arr[i];
                            slot = SimdContextManager.GetContextSlot(i);
                            if (remained_size >= slot.Size &&
                                _first_native_heap_context == int.MaxValue)
                            {
#pragma warning disable CA2014
                                // alloc finite-count contexts, no risk in stackalloc overflow
                                byte* buffer = stackalloc byte[slot.Size];
#pragma warning restore CA2014
                                slot.Buffer = buffer;
                                remained_size -= slot.Size;
                            } else
                            {
                                slot.Buffer = NativeMemory.Alloc((nuint)slot.Size);
                                _first_native_heap_context = Math.Min(_first_native_heap_context, i);
                            }
                            slot.InitBySIMDID(slot.Buffer, SimdAbility);
                        }
                    }

                    scheduler.InitAlignment(_context_arr);

                    MatrixOperator operation = scheduler.Operator;
                    ReadOnlySpan<MatrixSimdInstruction> prefetch = operation.Prefetch;
                    MatrixComputeProc compute = null;
                    while (scheduler.TryGetNextMission(sources, positions, out _))
                    {
                        if (compute == null)
                        {
                            MatrixSimdInstruction instruction = operation.Compute;
                            ref readonly SimdContextSlot slot = ref _context_arr[instruction.ContextId];
                            compute = slot.GetMKHandle(slot.Buffer, instruction);
                            if (compute == null) {
                                throw new NotSupportedException("No compute kernel is available for this instruction.");
                            }
                        }
                        int mappedEnd = 0;
                        try
                        {
                            // fetch matrix data
                            int pendingCount = 0;
                            for (int i = 0; i < prefetch.Length; i++)
                            {
                                ref readonly L4.AddressSource source = ref sources[i];
                                if (prefetch[i].IsNone)
                                {
                                    mappedAddresses[i] = (nuint)source.Address;
                                    continue;
                                }
                                L4.Handle handle = l4.Map(source);
                                handles[i] = handle;
                                mappedEnd = i + 1;
                                nuint address = l4.GetAddress(handle);
                                mappedAddresses[i] = address;

                                if (FetchSync(source, handle, address, operation.Axes, positions) != L4.FetchState.HasFetched)
                                {
                                    pendingFetches[i] = true;
                                    pendingCount++;
                                }
                            }
                            while (pendingCount > 0)
                            {
                                Thread.SpinWait(1);
                                for (int i = 0; i < prefetch.Length; i++)
                                {
                                    if (pendingFetches[i] &&
                                        FetchSync(sources[i], handles[i], mappedAddresses[i],
                                                  operation.Axes, positions) == L4.FetchState.HasFetched)
                                    {
                                        pendingFetches[i] = false;
                                        pendingCount--;
                                    }
                                }
                            }

                            nuint* addresses = (nuint*)Unsafe.AsPointer(ref mappedAddresses[0]);
                            fixed (MatrixAxisPosition* current = positions)
                            {
                                fixed (MatrixIterationAxis* axes = operation.Axes)
                                {
                                    fixed (M256* scalars = &operation.Scalars) {
                                        compute(addresses, axes, current, scalars);
                                    }
                                }
                            }
                        }
                        finally
                        {
                            for (int i = 0; i < mappedEnd; i++)
                            {
                                if (!prefetch[i].IsNone) {
                                    handles[i].Dispose();
                                }
                            }
                            pendingFetches.Clear();
                        }
                        scheduler.ReportMissionCompleted();
                    }

                    // Queue transition: attempt to drop the current predictor under its handle.
                    if (scheduler.IsFullyCompleted && scheduler.TryGetAsyncHandle())
                    {
                        l4.DropPredictor(scheduler);
                        scheduler.ReturnAsyncHandle();
                    }
                } while (l4.TryGetCurrentPredictor(out predictor));

                // Idle transition: restore the priority used between work phases.
                ManagedThread.Priority = AfterWork;
                State = L4AwareThreadState.Idle;
            }
            State = L4AwareThreadState.Retired;
        }

        private L4.FetchState FetchSync(
                              L4.AddressSource requiredBuffer,
                              L4.Handle handle,
                              nuint mappedAddress,
                              ReadOnlySpan<MatrixIterationAxis> axes,
                              ReadOnlySpan<MatrixAxisPosition> positions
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

                // Workers in this L4 domain must share the layout selected by InitAlignment.
                ref readonly SimdContextSlot slot = ref _context_arr[instruction.ContextId];
                MatrixPackProc pack_handle = slot.GetPackHandle(slot.Buffer, instruction);
                fixed (MatrixIterationAxis* layout = axes)
                fixed (MatrixAxisPosition* position = positions) {
                    pack_handle(&src, (void*)mappedAddress, layout, position, null);
                }

                _ = Interlocked.Exchange(ref state_r, state_complete);
            }
            return (L4.FetchState)Volatile.Read(ref state_r);
        }

        // private List<ISimdContext*>

#pragma warning disable CA5393
        [LibraryImport(Native.LibName, EntryPoint = "nfn_get_simd_level_local")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
        internal static partial ulong GetSimdId();

#pragma warning restore CA5393


        #region context

        private const int ContextAllocSize = 1 * MiB;
        private const int MiB = 1024 * 1024;
        private const int ThreadStackSize = 8 * MiB;
        private int _first_native_heap_context = int.MaxValue;
        private int remained_size = ContextAllocSize;
        private SimdContextSlot[] _context_arr = new SimdContextSlot[4];

    #endregion
    }
}

