// -----------------------------------------------------------------------------
// file="MatrixParallel"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.Collections;
using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using TLSF = Nitload.Common.HighPerformance.Memory.TwoLayerSegregatedFitAllocator;

namespace Nitload.Mathematics.Numeric.Runtime
{
    public static unsafe partial class MatrixParallel
    {

        private static bool _meaningful;

        private static FrozenDictionary<int, TLSF> _taskCache = FrozenDictionary<int, TLSF>.Empty;

        // private static CapacityFixedStack<MatrixParallelThread> _retiredThreads;

        private static L4Manager<MatrixParallelThread> _workRegion;

        public static bool IsParallelSupported { get; } = Environment.ProcessorCount > 6;

        public static bool IsParallelMeaningful => IsParallelSupported &&
                                                   IsInitialized &&
                                                   _meaningful;

        public static int ContextCount { get; private set; }

        private static bool IsInitialized { get; set; }

        internal static void Deinit()
        {
            Volatile.Write(ref _dispatchDomains, []);
            _workRegion.ForeachThread(thread => {
                thread.RequestStop();
                thread.Dispose();
            });
            _workRegion.Dispose();
            foreach (TLSF allocator in _taskCache.Values) {
                allocator.Dispose();
            }
            _taskCache = FrozenDictionary<int, TLSF>.Empty;

            ContextCount = 0;
            IsInitialized = false;
        }

        internal static void Init(
                             NumericModuleInitProfile p
        )
        {
            Dictionary<ulong, int> contextMap = [];

            if (IsInitialized) {
                return;
            }
            if (!IsParallelSupported)
            {
                IsInitialized = true;
                return;
            }
            contextMap = [];
            int count = Environment.ProcessorCount;
            SIMDID globalSimd = new(0);

            // _retiredThreads = new(RESERVED_THREAD_COUNT);

            // init thread on all logical cores
            /*
            _numaWaveFront = Numa.CreateForeachThread<MatrixParallelThread>(
               core => {
                   MatrixParallelThread thread = new(core);
                   SpinWait.SpinUntil(() => thread.State == L4AwareThreadState.Ready);

                   SIMDID simd = thread.SimdAbility;
                   ulong mask = simd.Mask;
                   contextMap[mask] = contextMap.TryGetValue(mask, out int contextCount) ?
                                      (contextCount + 1) :
                                      1;
                   globalSimd = (globalSimd.Mask != 0) ? UniteSIMDID(globalSimd, simd) : simd;
                   return thread;
               });
            /**/
#pragma warning disable CA2000
            L4Manager<MatrixParallelThread> manager = L4Manager.Create<MatrixParallelThread>(
                () => new(), p.CacheSize, p.CacheSizeLayout
             );
#pragma warning restore CA2000
            Dictionary<int, TLSF> taskCache = [];
            List<(L4 Domain, int NumaId)> domains = [];
            (L4 Domain, int NumaId)[] dispatchDomains;

            try
            {
                manager.StartWorkers();

                int readyWorkerCount = 0;
                manager.ForeachThread(thread => {
                    SpinWait spinner = new();
                    L4AwareThreadState state;
                    while ((state = thread.State) is not (L4AwareThreadState.Idle or L4AwareThreadState.Running or L4AwareThreadState.Retired)) {
                        spinner.SpinOnce();
                    }
                    if (state == L4AwareThreadState.Retired) {
                        return;
                    }

                    SIMDID simd = thread.SimdAbility;
                    ulong mask = simd.Mask;
                    contextMap[mask] = contextMap.TryGetValue(mask, out int contextCount) ?
                                       (contextCount + 1) :
                                       1;
                    globalSimd = (globalSimd.Mask != 0) ?
                                 (SIMDID)UniteSIMDID(globalSimd.Mask, simd.Mask) :
                                 simd;
                    readyWorkerCount++;
                });
                if (readyWorkerCount != manager.ActiveThreadCount) {
                    throw new InvalidOperationException("A matrix worker retired before initialization completed.");
                }

                MatrixComputeContext globalContext = new();
                NumericalModule.DefaultSIMDAlignment = LoadIntrinsicFunction(&globalContext, globalSimd.Mask);
                NumericalModule.GlobalContext = globalContext;
                NumericalModule.GlobalIntrinsicMask = globalSimd;
                ContextCount = contextMap.Count;

                manager.RetireByOrder(SimdComparer.Instance, p.RuntimeRole);

                manager.ForeachThread(thread => {
                    if (!thread.CanAcceptDispatch ||
                        thread.BindedL4 is not { } l4 ||
                        thread.BindedNumaNode is not { } node ||
                        taskCache.ContainsKey(node.NumaNodeId)) {
                        return;
                    }

                    int numaId = node.NumaNodeId;
                    nuint taskSize = (nuint)Unsafe.SizeOf<MatrixParallelTaskDescription>();
                    nuint byteSize = taskSize * 8192;
                    void* address = Numa.Alloc(numaId, byteSize);
                    if (address == null) {
                        throw new OutOfMemoryException();
                    }
                    UnmanagedMemoryProperty memory = new((nuint)address, byteSize, 16, numaId);
                    try
                    {
                        taskCache.Add(numaId, new TLSF(memory, taskSize * 2048,
                            static memory => Numa.Free((void*)memory.Address, memory.BindedNuma,
                                                       unchecked((nuint)memory.Size))));
                    }
                    catch
                    {
                        Numa.Free(address, numaId, byteSize);
                        throw;
                    }
                    domains.Add((l4, numaId));
                });
                dispatchDomains = [.. domains];
                _taskCache = taskCache.ToFrozenDictionary();
            }
            catch
            {
                foreach (TLSF allocator in taskCache.Values) {
                    allocator.Dispose();
                }
                manager.Dispose();
                throw;
            }
            _workRegion = manager;

            // retire threads
                /*
                if (ContextCount == 1)
                {
                    MatrixParallelThread[] threadArr = _numaWaveFront[0];
                    int retireCount = Math.Min(RESERVED_THREAD_COUNT, Math.Max(0, threadArr.Length));
                    for (int i = 1; i <= retireCount; i++) {
                        RetireThread(threadArr[^i]);
                    }
                    _numaWaveFront[0] = threadArr[0..^retireCount];
                } else
                {
                    RetireWhenMultipleSIMDID(_numaWaveFront);
                }
                /**/
            _meaningful = _workRegion.ActiveThreadCount > 1;

            // _awaitingLeaderHandle = new AwaitingQueue();
            IsInitialized = true;
            Volatile.Write(ref _dispatchDomains, dispatchDomains);
        }

        #region C invoke

        [LibraryImport(Native.LibName, EntryPoint = "nfn_load_intrinsic_function")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
        internal static partial int LoadIntrinsicFunction(
                                    MatrixComputeContext* context,
                                    ulong id
        );

        [LibraryImport(Native.LibName, EntryPoint = "nfn_get_unite_simd")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
        private static partial ulong UniteSIMDID(
                                     ulong left,
                                     ulong right
        );

    #endregion
    }
}
