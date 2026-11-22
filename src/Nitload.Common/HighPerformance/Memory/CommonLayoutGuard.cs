using System.Runtime.CompilerServices;

using Nitload.Common.HighPerformance.ProcessorAbstraction;

namespace Nitload.Common.HighPerformance.Memory;

internal static class CommonLayoutGuard
{

    internal static void VerifyLayouts()
    {
        VerifySize<L4.AddressSource>(24);
        VerifySize<L4.Handle>(8);
        VerifySize<L4.CacheLineMetadata>(32);
        VerifySize<M64>(8);
        VerifySize<M128>(16);
        VerifySize<M256>(32);
        VerifySize<M512>(64);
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