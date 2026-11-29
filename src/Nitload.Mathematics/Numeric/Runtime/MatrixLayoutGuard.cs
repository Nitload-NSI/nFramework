using System;
using System.Runtime.CompilerServices;
using Nitload.Common.HighPerformance.Memory;

namespace Nitload.Mathematics.Numeric.Runtime;

internal static class MatrixLayoutGuard
{

    private const int MatrixComputeContextPointerCount =
        3 + (4 * MatrixElementType.IntrinsicCount) + (2 * 10 * MatrixElementType.IntrinsicCount);

    internal static void VerifyLayouts()
    {
        VerifySize<MatrixSimdInstruction>(4);
        VerifySize<MatrixPackToL4Configuration>(8);
        VerifySize<L4.AddressSource>(24);
        VerifySize<MatrixParallelSource>(24);
        VerifySize<MatrixParallelSourceArray>(96);
        VerifySize<MatrixParallelTask>(128);
        VerifySize<MatrixComputeContext>(MatrixComputeContextPointerCount * IntPtr.Size);
    }

    private static void VerifySize<T>(int expectedSize) where T : struct
    {
        int actualSize = Unsafe.SizeOf<T>();
        if (actualSize != expectedSize)
        {
            throw new TypeLoadException(
                $"{typeof(T).FullName} has a runtime size of {actualSize} bytes; expected {expectedSize} bytes.");
        }
    }

}