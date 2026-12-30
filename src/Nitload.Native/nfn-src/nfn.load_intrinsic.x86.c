#include "nfn_target.h"

#if NFN_IS_ARCH(NFN_ARCH_X86_64)

#include "NitloadFrameWork.h"
#include "nfn_intrinsic.h"
#include "nfn_intrinsic.std.h"
#include "nfn_intrinsic.context.x86.h"

PRIVATE void load_intrinsic_sse(nfn_intrinsic *context, SIMDID id);
PRIVATE void load_intrinsic_avx(nfn_intrinsic *context, SIMDID id);
PRIVATE void load_intrinsic_512(nfn_intrinsic *context, SIMDID id);

NFN_API int NFN_DECL nfn_load_intrinsic_function(void *intrinsic_context, uint64_t id)
{
        nfn_null_assert(intrinsic_context);

        SIMDID simdid;
        if (id) {
                simdid.mask = id;
        } else {
                simdid = nfn_get_simd_level_global();
        }

        nfn_intrinsic *context = (nfn_intrinsic *)intrinsic_context;

        switch (simdid.bytes[3]) {
        case SIMDID_X86_LEVEL_SSE:
                load_intrinsic_sse(context, simdid);
                return 16;
        case SIMDID_X86_LEVEL_AVX2:
                load_intrinsic_avx(context, simdid);
                return 32;
        case SIMDID_X86_LEVEL_AVX512:
        case SIMDID_X86_LEVEL_AVX10:
                load_intrinsic_512(context, simdid);
                return 64;
        }
        return 8;
}

void load_intrinsic_sse(nfn_intrinsic *context, SIMDID id)
{
        /* General and vector routines */
        context->city_hash_simplify  = city_hash_simplify_sse;
        context->factorial_simd      = factorial_simd_sse;
        context->vec_f32_normalize_3 = f32_normalize;

        /* Alignment (mat_al) */
        context->mat_al[F32].proc_array[Flow_op]   = GET_AL_PROC_STD(, sse, , , flow_no_align);
        context->mat_al[F32].proc_array[Fma_left]  = GET_AL_PROC_STD(float, sse, , , align_fma_left);
        context->mat_al[F32].proc_array[Fma_right] = GET_AL_PROC_STD(float, sse, , , align_fma_right);
        context->mat_al[F32].proc_array[Fma_ans]   = GET_AL_PROC_STD(float, sse, , , align_fma_ans);

        context->mat_al[F64].proc_array[Fma_left]  = GET_AL_PROC_STD(float, sse, , , align_fma_left);
        context->mat_al[F64].proc_array[Fma_right] = GET_AL_PROC_STD(float, sse, , , align_fma_right);
        context->mat_al[F64].proc_array[Fma_ans]   = GET_AL_PROC_STD(double, sse, , , align_fma_ans);

        /* I/O (mat_io) */
        context->mat_io[F32].proc_array[Fma_left]  = GET_IO_PROC_STD(float, sse, , , fma_pack_left);
        context->mat_io[F32].proc_array[Fma_right] = GET_IO_PROC_STD(float, sse, , , fma_pack_right);
        context->mat_io[F32].proc_array[Fma_ans]   = fma_pack_ans;

        context->mat_io[F64].proc_array[Fma_left]  = GET_IO_PROC_STD(double, sse, , , fma_pack_left);
        context->mat_io[F64].proc_array[Fma_right] = GET_IO_PROC_STD(double, sse, , , fma_pack_right);
        context->mat_io[F64].proc_array[Fma_ans]   = fma_pack_ans;

        /* Compute (mat_mk) */
        context->mat_mk[F32].proc_array[Add]       = GET_MK_PROC_STD(float, sse, , , add);
        context->mat_mk[F32].proc_array[Fill]      = GET_MK_PROC_STD(float, sse, , , fill);
        context->mat_mk[F32].proc_array[ScalarMul] = GET_MK_PROC_STD(float, sse, , , scalar_mul);
        context->mat_mk[F32].proc_array[Sub]       = GET_MK_PROC_STD(float, sse, , , sub);
        context->mat_mk[F32].proc_array[Transpose] = GET_MK_PROC_STD(float, sse, , , transpose);
        context->mat_mk[F32].proc_array[Fma]       = GET_MK_PROC_STD(float, sse, , , fma);
        context->mat_mk[F32].proc_array[Pivot]     = NULL;

        context->mat_mk[F64].proc_array[Add]       = GET_MK_PROC_STD(double, sse, , , add);
        context->mat_mk[F64].proc_array[Fill]      = GET_MK_PROC_STD(double, sse, , , fill);
        context->mat_mk[F64].proc_array[ScalarMul] = GET_MK_PROC_STD(double, sse, , , scalar_mul);
        context->mat_mk[F64].proc_array[Sub]       = GET_MK_PROC_STD(double, sse, , , sub);
        context->mat_mk[F64].proc_array[Transpose] = NULL;
        context->mat_mk[F64].proc_array[Fma]       = GET_MK_PROC_STD(double, sse, , , fma);
        context->mat_mk[F64].proc_array[Pivot]     = NULL;
}

void load_intrinsic_avx(nfn_intrinsic *context, SIMDID id)
{
        int is_fma = (id.x86.avx2 & SIMDID_X86_AVX_FMA) != 0;

        /* General and vector routines */
        context->city_hash_simplify  = city_hash_simplify_sse;
        context->factorial_simd      = factorial_simd_sse;
        context->vec_f32_normalize_3 = f32_normalize;

        /* Alignment (mat_al) */
        context->mat_al[F32].proc_array[Flow_op]   = GET_AL_PROC_STD(, sse, , , flow_no_align);
        context->mat_al[F32].proc_array[Fma_left]  = GET_AL_PROC_STD(float, avx, , , align_fma_left);
        context->mat_al[F32].proc_array[Fma_right] = GET_AL_PROC_STD(float, avx, , , align_fma_right);
        context->mat_al[F32].proc_array[Fma_ans]   = GET_AL_PROC_STD(float, avx, , , align_fma_ans);

        context->mat_al[F64].proc_array[Fma_left]  = GET_AL_PROC_STD(float, sse, , , align_fma_left);
        context->mat_al[F64].proc_array[Fma_right] = GET_AL_PROC_STD(float, sse, , , align_fma_right);
        context->mat_al[F64].proc_array[Fma_ans]   = GET_AL_PROC_STD(double, avx, , , align_fma_ans);

        /* I/O (mat_io) */
        context->mat_io[F32].proc_array[Fma_left]  = GET_IO_PROC_STD(float, avx, , , fma_pack_left);
        context->mat_io[F32].proc_array[Fma_right] = GET_IO_PROC_STD(float, avx, , , fma_pack_right);
        context->mat_io[F32].proc_array[Fma_ans]   = fma_pack_ans;

        context->mat_io[F64].proc_array[Fma_left]  = GET_IO_PROC_STD(double, avx, , , fma_pack_left);
        context->mat_io[F64].proc_array[Fma_right] = GET_IO_PROC_STD(double, avx, , , fma_pack_right);
        context->mat_io[F64].proc_array[Fma_ans]   = fma_pack_ans;

        /* Compute (mat_mk) */
        context->mat_mk[F32].proc_array[Add]       = GET_MK_PROC_STD(float, avx, , , add);
        context->mat_mk[F32].proc_array[Fill]      = GET_MK_PROC_STD(float, avx, , , fill);
        context->mat_mk[F32].proc_array[ScalarMul] = GET_MK_PROC_STD(float, avx, , , scalar_mul);
        context->mat_mk[F32].proc_array[Sub]       = GET_MK_PROC_STD(float, avx, , , sub);
        context->mat_mk[F32].proc_array[Transpose] = GET_MK_PROC_STD(float, avx, , , transpose);
        context->mat_mk[F32].proc_array[Fma]       = is_fma ? GET_MK_PROC_STD(float, avx, _fma, , fma) :
                                                              GET_MK_PROC_STD(float, avx, , , fma);
        context->mat_mk[F32].proc_array[Pivot]     = NULL;

        context->mat_mk[F64].proc_array[Add]       = GET_MK_PROC_STD(double, avx, , , add);
        context->mat_mk[F64].proc_array[Fill]      = GET_MK_PROC_STD(double, avx, , , fill);
        context->mat_mk[F64].proc_array[ScalarMul] = GET_MK_PROC_STD(double, avx, , , scalar_mul);
        context->mat_mk[F64].proc_array[Sub]       = GET_MK_PROC_STD(double, avx, , , sub);
        context->mat_mk[F64].proc_array[Transpose] = NULL;
        context->mat_mk[F64].proc_array[Fma]       = is_fma ? GET_MK_PROC_STD(double, avx, _fma, , fma) :
                                                              GET_MK_PROC_STD(double, avx, , , fma);
        context->mat_mk[F64].proc_array[Pivot]     = NULL;
}

void load_intrinsic_512(nfn_intrinsic *context, SIMDID id)
{
        /* General and vector routines */
        context->city_hash_simplify  = city_hash_simplify_sse;
        context->factorial_simd      = factorial_simd_sse;
        context->vec_f32_normalize_3 = f32_normalize;

        /* Alignment (mat_al) */
        context->mat_al[F32].proc_array[Flow_op]   = GET_AL_PROC_STD(, sse, , , flow_no_align);
        context->mat_al[F32].proc_array[Fma_left]  = GET_AL_PROC_STD(float, 512, , , align_fma_left);
        context->mat_al[F32].proc_array[Fma_right] = GET_AL_PROC_STD(float, 512, , , align_fma_right);
        context->mat_al[F32].proc_array[Fma_ans]   = GET_AL_PROC_STD(float, 512, , , align_fma_ans);

        context->mat_al[F64].proc_array[Fma_left]  = GET_AL_PROC_STD(float, avx, , , align_fma_left);
        context->mat_al[F64].proc_array[Fma_right] = GET_AL_PROC_STD(float, avx, , , align_fma_right);
        context->mat_al[F64].proc_array[Fma_ans]   = GET_AL_PROC_STD(double, 512, , , align_fma_ans);

        /* I/O (mat_io) */
        context->mat_io[F32].proc_array[Fma_left]  = GET_IO_PROC_STD(float, 512, , , fma_pack_left);
        context->mat_io[F32].proc_array[Fma_right] = GET_IO_PROC_STD(float, 512, , , fma_pack_right);
        context->mat_io[F32].proc_array[Fma_ans]   = fma_pack_ans;

        context->mat_io[F64].proc_array[Fma_left]  = GET_IO_PROC_STD(double, 512, , , fma_pack_left);
        context->mat_io[F64].proc_array[Fma_right] = GET_IO_PROC_STD(double, 512, , , fma_pack_right);
        context->mat_io[F64].proc_array[Fma_ans]   = fma_pack_ans;

        /* Compute (mat_mk) */
        context->mat_mk[F32].proc_array[Add]       = GET_MK_PROC_STD(float, 512, , , add);
        context->mat_mk[F32].proc_array[Fill]      = GET_MK_PROC_STD(float, 512, , , fill);
        context->mat_mk[F32].proc_array[ScalarMul] = GET_MK_PROC_STD(float, 512, , , scalar_mul);
        context->mat_mk[F32].proc_array[Sub]       = GET_MK_PROC_STD(float, 512, , , sub);
        context->mat_mk[F32].proc_array[Transpose] = GET_MK_PROC_STD(float, 512, , , transpose);
        context->mat_mk[F32].proc_array[Fma]       = GET_MK_PROC_STD(float, 512, , , fma);
        context->mat_mk[F32].proc_array[Pivot]     = NULL;

        context->mat_mk[F64].proc_array[Add]       = GET_MK_PROC_STD(double, 512, , , add);
        context->mat_mk[F64].proc_array[Fill]      = GET_MK_PROC_STD(double, 512, , , fill);
        context->mat_mk[F64].proc_array[ScalarMul] = GET_MK_PROC_STD(double, 512, , , scalar_mul);
        context->mat_mk[F64].proc_array[Sub]       = GET_MK_PROC_STD(double, 512, , , sub);
        context->mat_mk[F64].proc_array[Transpose] = NULL;
        context->mat_mk[F64].proc_array[Fma]       = GET_MK_PROC_STD(double, 512, , , fma);
        context->mat_mk[F64].proc_array[Pivot]     = NULL;
}

#endif
