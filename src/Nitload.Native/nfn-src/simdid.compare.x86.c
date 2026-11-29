#include "nfn_target.h"

#if NFN_IS_ARCH(NFN_ARCH_X86_64)

#include "NitloadFrameWork.h"
#include "nfn_intrinsic.context.x86.h"

#define AVX_FLAGS (SIMDID_X86_AVX | SIMDID_X86_AVX2 | SIMDID_X86_AVX_FMA | SIMDID_X86_AVX_F16C)
#define AVX512_FLAGS (SIMDID_X86_AVX512_BASE | SIMDID_X86_AVX512_VNNI)
#define AVX10_FLAGS (SIMDID_X86_AVX10_V1 | SIMDID_X86_AVX10_V2 | SIMDID_X86_AVX10_VNNI_INT)

NFN_API SIMDID NFN_DECL nfn_get_unite_simd(SIMDID left, SIMDID right)
{
        SIMDID out = { 0 };
        if (!simdid_is_x86(left) || !simdid_is_x86(right))
                return out;

        out.x86.root_isa     = SIMDID_ROOT_X86_64;
        out.x86.format_major = SIMDID_FORMAT_MAJOR;
        out.x86.vendor_id    = left.x86.vendor_id == right.x86.vendor_id ? left.x86.vendor_id :
                                                                           SIMDID_MANU_UNKNOWN;
        out.x86.avx2         = left.x86.avx2 & right.x86.avx2 & AVX_FLAGS;
        out.x86.avx512       = left.x86.avx512 & right.x86.avx512 & AVX512_FLAGS;
        out.x86.avx10        = left.x86.avx10 & right.x86.avx10 & AVX10_FLAGS;
        out.x86.level        = simdid_x86_level(out.x86, left.x86.level && right.x86.level);
        return out;
}

static int compare_flags(unsigned left, unsigned right, unsigned mask)
{
        left &= mask;
        right &= mask;
        return (left > right) - (left < right);
}

NFN_API int NFN_DECL nfn_compare_simd(SIMDID left, SIMDID right)
{
        int left_valid  = simdid_is_x86(left);
        int right_valid = simdid_is_x86(right);
        if (!left_valid || !right_valid)
                return left_valid - right_valid;
        if (left.x86.level != right.x86.level)
                return left.x86.level > right.x86.level ? 1 : -1;
        int order = compare_flags(left.x86.avx10, right.x86.avx10,
                                  SIMDID_X86_AVX10_V1 | SIMDID_X86_AVX10_V2);
        if (!order)
                order = compare_flags(left.x86.avx10, right.x86.avx10, SIMDID_X86_AVX10_VNNI_INT);
        if (!order)
                order = compare_flags(left.x86.avx512, right.x86.avx512, AVX512_FLAGS);
        if (!order)
                order = compare_flags(left.x86.avx2, right.x86.avx2, AVX_FLAGS);
        return order;
}

#endif
