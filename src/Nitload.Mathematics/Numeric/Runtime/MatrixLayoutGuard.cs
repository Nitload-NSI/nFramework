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
        VerifySize<MatrixPredictedSource>(16);
        VerifySize<MatrixParallelTaskDescription>(64);
        VerifySize<MatrixComputeOperand>(16);
        VerifySize<MatrixComputeOperandArray>(64);
        VerifySize<MatrixParallelTask>(112);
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
