// -----------------------------------------------------------------------------
// file="MatrixStorage"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Mathematics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

using Tlsf = global::Nitload.Common.HighPerformance.Memory.TwoLayerSegregatedFitAllocator;

namespace Nitload.Mathematics.Numeric.Linear
{
    public abstract class MatrixStorage<T> : IDisposable where T : unmanaged, INumber<T>
    {

        internal ref MatrixKernel<T> this[
                                     long index
        ]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref Unsafe.Add<MatrixKernel<T>>(ref Unsafe.As<T, MatrixKernel<T>>(ref First), (nuint)index);
        }

        protected internal abstract ref T First { get; }

        public abstract void Dispose();

        protected internal abstract void PinMemory();

        protected internal abstract void ReleaseMemoryPin();

    }

    internal class MatirxStorageManaged<T>(
                   T[] buffer
    ) : MatrixStorage<T> where T : unmanaged, INumber<T>
    {

        private T[] _buffer = buffer;
        private readonly Lock _pinLock = new();
        private int _pinCount;
        private GCHandle _handle;

        protected internal override ref T First => ref _buffer[0];

        public override void Dispose()
        {
            lock (_pinLock)
            {
                if (_pinCount != 0) {
                    throw new InvalidOperationException("Attempt to dispose a managed matrix buffer before unpinning it");
                }
                _buffer = [];
            }
            GC.SuppressFinalize(this);
        }

        protected internal override void PinMemory()
        {
            lock (_pinLock)
            {
                ObjectDisposedException.ThrowIf(_buffer.Length == 0, this);
                if (_pinCount == 0) {
                    _handle = GCHandle.Alloc(_buffer, GCHandleType.Pinned);
                }
                _pinCount = checked(_pinCount + 1);
            }
        }

        protected internal override void ReleaseMemoryPin()
        {
            lock (_pinLock)
            {
                if (_pinCount != 0 && --_pinCount == 0)
                {
                    _handle.Free();
                    _handle = default;
                }
            }
        }

    }

    internal unsafe class MatrixStorageHLSF<T>(
                          Tlsf allocator,
                          Tlsf.Handle handle
    ) : MatrixStorage<T> where T : unmanaged, INumber<T>
    {

        internal readonly Tlsf.Handle _handle = handle;

        internal readonly Tlsf _allocator = allocator;
        private readonly Lock _pinLock = new();
        private int _pinCount;
        private bool _disposed;

        protected internal override ref T First => ref *(T*)(ulong)_handle.Address;

        public override void Dispose()
        {
            lock (_pinLock)
            {
                if (_disposed) {
                    return;
                }
                if (_pinCount != 0) {
                    throw new InvalidOperationException("Cannot free a pinned matrix buffer.");
                }
                _allocator.Free(_handle);
                _disposed = true;
            }
        }

        protected internal override void PinMemory()
        {
            lock (_pinLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                _pinCount = checked(_pinCount + 1);
            }
        }

        protected internal override void ReleaseMemoryPin()
        {
            lock (_pinLock)
            {
                if (_pinCount != 0) {
                    _pinCount--;
                }
            }
        }

    }
}

