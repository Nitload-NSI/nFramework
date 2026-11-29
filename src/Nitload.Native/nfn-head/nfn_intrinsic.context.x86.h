#ifndef NFN_INTRINSIC_CONTEXT_X86_H
#define NFN_INTRINSIC_CONTEXT_X86_H

#include "nfn_target.h"

#if NFN_IS_ARCH(NFN_ARCH_X86_64)

#include "nfn_intrinsic.h"
#include "nfn_intrinsic.std.h"
#include "nfn_intrinsic.context.base.h"

#ifndef NFN_X86_TARGET_ATTR_sse
#define NFN_STD_TARGET_ATTR_IMPL(T_arch, T_feature) NFN_X86_TARGET_ATTR_##T_arch##T_feature
#define NFN_X86_TARGET_ATTR_sse NFN_CLANG_TARGET_ATTR("sse4.2")
#define NFN_X86_TARGET_ATTR_avx NFN_CLANG_TARGET_ATTR("avx")
#define NFN_X86_TARGET_ATTR_avx_fma NFN_CLANG_TARGET_ATTR("avx,avx2,fma")
#define NFN_X86_TARGET_ATTR_512 NFN_CLANG_TARGET_ATTR("avx512f,avx512vl")
#endif

static inline int simdid_is_x86(SIMDID id)
{
        return id.x86.format_major == SIMDID_FORMAT_MAJOR &&
               id.x86.root_isa == SIMDID_ROOT_X86_64 && id.x86.level <= SIMDID_X86_LEVEL_AVX10;
}

static inline uint8_t simdid_x86_level(SIMDID_x86 caps, int has_sse)
{
        const unsigned avx2_flags = SIMDID_X86_AVX | SIMDID_X86_AVX2;
        if (!has_sse)
                return SIMDID_X86_LEVEL_NONE;
        if (caps.avx10 & SIMDID_X86_AVX10_V1)
                return SIMDID_X86_LEVEL_AVX10;
        if (caps.avx512 & SIMDID_X86_AVX512_BASE)
                return SIMDID_X86_LEVEL_AVX512;
        if ((caps.avx2 & avx2_flags) == avx2_flags)
                return SIMDID_X86_LEVEL_AVX2;
        return SIMDID_X86_LEVEL_SSE;
}

#pragma region matix function

INTERNAL void f32_normalize(VEC_SEGMENT(float) * source, VEC_SEGMENT(float) * target);

NFN_MK_PROC_DECL_STD(float, sse, , k_quality);

NFN_MK_PROC_DECL_STD(float, sse, , add);
NFN_MK_PROC_DECL_STD(float, avx, , add);
NFN_MK_PROC_DECL_STD(float, 512, , add);

NFN_MK_PROC_DECL_STD(double, sse, , add);
NFN_MK_PROC_DECL_STD(double, avx, , add);
NFN_MK_PROC_DECL_STD(double, 512, , add);

NFN_MK_PROC_DECL_STD(float, sse, , sub);
NFN_MK_PROC_DECL_STD(float, avx, , sub);
NFN_MK_PROC_DECL_STD(float, 512, , sub);

NFN_MK_PROC_DECL_STD(double, sse, , sub);
NFN_MK_PROC_DECL_STD(double, avx, , sub);
NFN_MK_PROC_DECL_STD(double, 512, , sub);

NFN_MK_PROC_DECL_STD(float, sse, , transpose);
NFN_MK_PROC_DECL_STD(float, avx, , transpose);
NFN_MK_PROC_DECL_STD(float, 512, , transpose);

NFN_MK_PROC_DECL_STD(float, sse, , scalar_mul);
NFN_MK_PROC_DECL_STD(float, avx, , scalar_mul);
NFN_MK_PROC_DECL_STD(float, 512, , scalar_mul);

NFN_MK_PROC_DECL_STD(double, sse, , scalar_mul);
NFN_MK_PROC_DECL_STD(double, avx, , scalar_mul);
NFN_MK_PROC_DECL_STD(double, 512, , scalar_mul);

NFN_MK_PROC_DECL_STD(float, sse, , fill);
NFN_MK_PROC_DECL_STD(float, avx, , fill);
NFN_MK_PROC_DECL_STD(float, 512, , fill);

NFN_MK_PROC_DECL_STD(double, sse, , fill);
NFN_MK_PROC_DECL_STD(double, avx, , fill);
NFN_MK_PROC_DECL_STD(double, 512, , fill);

NFN_MK_PROC_DECL_STD(float, sse, , quality);

/*
* pack left matrix data to L4 buffer
* 
* CONVENSIONS:
* 
* buffer_1 is pointer to original colum, 
* offset_1 is the offset to the original column, 
* count_1 is the count can be packed
* 
* C# shceduler is responsible for calculating the offset and count based on the actual buffer size and matrix dimension, 
* and make sure that count_1 will not exceeds lenght of the column
* 
* scalar pack carries column length and offset data:
* [column length, empty, empty, empty]
*/
NFN_MK_PROC_DECL_STD(float, sse, , fma_pack_left);
NFN_MK_PROC_DECL_STD(float, avx, , fma_pack_left);
NFN_MK_PROC_DECL_STD(float, 512, , fma_pack_left);

/*
* pack right matrix data to L4 buffer
* 
* CONVENSIONS:
* 
* buffer_1 is pointer to original row, 
* offset_1 is the offset to the original row, 
* count_1 is the count can be packed
* 
* C# shceduler is responsible for calculating the offset and count based on the actual buffer size and matrix dimension, 
* and make sure that count_1 will not exceeds lenght of the row
* 
* scalar pack carries column length and offset data:
* [column length, empty, empty, empty]
*/

NFN_IO_PROC_DECL_STD(float, sse, , fma_pack_right);
NFN_IO_PROC_DECL_STD(float, avx, , fma_pack_right);
NFN_IO_PROC_DECL_STD(float, 512, , fma_pack_right);

NFN_IO_PROC_DECL_STD(float, sse, , fma_pack_left);
NFN_IO_PROC_DECL_STD(float, avx, , fma_pack_left);
NFN_IO_PROC_DECL_STD(float, 512, , fma_pack_left);

NFN_IO_PROC_DECL_STD(double, sse, , fma_pack_right);
NFN_IO_PROC_DECL_STD(double, avx, , fma_pack_right);
NFN_IO_PROC_DECL_STD(double, 512, , fma_pack_right);

NFN_IO_PROC_DECL_STD(double, sse, , fma_pack_left);
NFN_IO_PROC_DECL_STD(double, avx, , fma_pack_left);
NFN_IO_PROC_DECL_STD(double, 512, , fma_pack_left);

NFN_MK_PROC_DECL_STD(float, sse, , fma);
NFN_MK_PROC_DECL_STD(float, avx, , fma);
NFN_MK_PROC_DECL_STD(float, avx, _fma, fma);
NFN_MK_PROC_DECL_STD(float, 512, , fma);

NFN_MK_PROC_DECL_STD(float, sse, , fma_unpack);
NFN_MK_PROC_DECL_STD(float, avx, , fma_unpack);
NFN_MK_PROC_DECL_STD(float, 512, , fma_unpack);

NFN_MK_PROC_DECL_STD(double, sse, , fma);
NFN_MK_PROC_DECL_STD(double, avx, , fma);
NFN_MK_PROC_DECL_STD(double, avx, _fma, fma);
NFN_MK_PROC_DECL_STD(double, 512, , fma);

NFN_MK_PROC_DECL_STD(double, sse, , fma_unpack);
NFN_MK_PROC_DECL_STD(double, avx, , fma_unpack);
NFN_MK_PROC_DECL_STD(double, 512, , fma_unpack);

NFN_SK_PROC_DECL_STD(float, avx, , add);
NFN_SK_PROC_DECL_STD(float, 512, , add);

NFN_SK_PROC_DECL_STD(double, sse, , add);
NFN_SK_PROC_DECL_STD(double, avx, , add);
NFN_SK_PROC_DECL_STD(double, 512, , add);

NFN_SK_PROC_DECL_STD(float, sse, , sub);
NFN_SK_PROC_DECL_STD(float, avx, , sub);
NFN_SK_PROC_DECL_STD(float, 512, , sub);

NFN_SK_PROC_DECL_STD(double, sse, , sub);
NFN_SK_PROC_DECL_STD(double, avx, , sub);
NFN_SK_PROC_DECL_STD(double, 512, , sub);

NFN_SK_PROC_DECL_STD(float, sse, , transpose);
NFN_SK_PROC_DECL_STD(float, avx, , transpose);
NFN_SK_PROC_DECL_STD(float, 512, , transpose);

NFN_SK_PROC_DECL_STD(float, sse, , scalar_mul);
NFN_SK_PROC_DECL_STD(float, avx, , scalar_mul);
NFN_SK_PROC_DECL_STD(float, 512, , scalar_mul);

NFN_SK_PROC_DECL_STD(double, sse, , scalar_mul);
NFN_SK_PROC_DECL_STD(double, avx, , scalar_mul);
NFN_SK_PROC_DECL_STD(double, 512, , scalar_mul);

NFN_SK_PROC_DECL_STD(float, sse, , fill);
NFN_SK_PROC_DECL_STD(float, avx, , fill);
NFN_SK_PROC_DECL_STD(float, 512, , fill);

NFN_SK_PROC_DECL_STD(double, sse, , fill);
NFN_SK_PROC_DECL_STD(double, avx, , fill);
NFN_SK_PROC_DECL_STD(double, 512, , fill);

NFN_SK_PROC_DECL_STD(float, sse, , quality);

NFN_SK_PROC_DECL_STD(float, sse, , fma);
NFN_SK_PROC_DECL_STD(float, avx, , fma);
NFN_SK_PROC_DECL_STD(float, avx, _fma, fma);
NFN_SK_PROC_DECL_STD(float, 512, , fma);

NFN_SK_PROC_DECL_STD(double, sse, , fma);
NFN_SK_PROC_DECL_STD(double, avx, , fma);
NFN_SK_PROC_DECL_STD(double, avx, _fma, fma);
NFN_SK_PROC_DECL_STD(double, 512, , fma);

#pragma endregion

#pragma region scaler_simd

INTERNAL uint64_t NFN_DECL factorial_simd_sse(int n);

#pragma endregion

#pragma region dot_product

INTERNAL void FORCEINLINE NFN_DECL dot_41_sse(MAT_KERNEL(float) const *transpose,
                                              __m128 const *vector, __m128 *ans);
INTERNAL void NFN_DECL dot_41_avx(MAT_KERNEL(float) const *transpose, __m128 const *vector,
                                  __m128 *ans);
INTERNAL void NFN_DECL dot_42_sse(MAT_KERNEL(float) const *transpose, __m128 const *vector,
                                  __m128 *ans);
INTERNAL void NFN_DECL dot_42_avx(MAT_KERNEL(float) const *transpose, __m128 const *vector,
                                  __m128 *ans);

#pragma endregion

#pragma region string

INTERNAL int NFN_DECL city_hash_simplify_sse(byte const *str, int length);
INTERNAL int NFN_DECL index_pair_sse(short const *stram, uint32_t target, int length);

#pragma endregion

#else

typedef enum intrinsic_level { SIMD0 = 0 } intrinsic_level;

#endif
#endif
