#include "nfn_target.h"
#include <immintrin.h>

#if NFN_IS_ARCH(NFN_ARCH_X86_64)

#include "nfn_intrinsic.std.h"
#include "nfn_intrinsic.context.x86.h"
#include "nfn_template.fma.x86.h"

#define _FMA_SELECT(i) _MM_SHUFFLE(i, i, i, i)

/*
 * One call adds the dot product of two packed K strips to one C kernel.
 * The scheduler selects i and j and supplies the three buffer origins.
 * positions[2].width counts 4x4 kernels, not SIMD groups. Pack zero-fills
 * incomplete groups. Reduce corresponding columns before adding C once.
 */
NFN_MK_PROC_DECL_STD(float, sse, , , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, float);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        float *out = (float *)ans;
        __m128 c0 = _mm_load_ps(out + 0);
        __m128 c1 = _mm_load_ps(out + 4);
        __m128 c2 = _mm_load_ps(out + 8);
        __m128 c3 = _mm_load_ps(out + 12);

        for (size_t k = 0; k < depth; ++k) {
                const float *a = (const float *)(left + k);
                const float *b = (const float *)(right + k);
                const __m128 a0 = _mm_load_ps(a + 0);
                const __m128 a1 = _mm_load_ps(a + 4);
                const __m128 a2 = _mm_load_ps(a + 8);
                const __m128 a3 = _mm_load_ps(a + 12);

                const __m128 b0 = _mm_load_ps(b + 0);
                c0 = _mm_add_ps(c0, _mm_mul_ps(a0, _mm_shuffle_ps(b0, b0, _FMA_SELECT(0))));
                c0 = _mm_add_ps(c0, _mm_mul_ps(a1, _mm_shuffle_ps(b0, b0, _FMA_SELECT(1))));
                c0 = _mm_add_ps(c0, _mm_mul_ps(a2, _mm_shuffle_ps(b0, b0, _FMA_SELECT(2))));
                c0 = _mm_add_ps(c0, _mm_mul_ps(a3, _mm_shuffle_ps(b0, b0, _FMA_SELECT(3))));

                const __m128 b1 = _mm_load_ps(b + 4);
                c1 = _mm_add_ps(c1, _mm_mul_ps(a0, _mm_shuffle_ps(b1, b1, _FMA_SELECT(0))));
                c1 = _mm_add_ps(c1, _mm_mul_ps(a1, _mm_shuffle_ps(b1, b1, _FMA_SELECT(1))));
                c1 = _mm_add_ps(c1, _mm_mul_ps(a2, _mm_shuffle_ps(b1, b1, _FMA_SELECT(2))));
                c1 = _mm_add_ps(c1, _mm_mul_ps(a3, _mm_shuffle_ps(b1, b1, _FMA_SELECT(3))));

                const __m128 b2 = _mm_load_ps(b + 8);
                c2 = _mm_add_ps(c2, _mm_mul_ps(a0, _mm_shuffle_ps(b2, b2, _FMA_SELECT(0))));
                c2 = _mm_add_ps(c2, _mm_mul_ps(a1, _mm_shuffle_ps(b2, b2, _FMA_SELECT(1))));
                c2 = _mm_add_ps(c2, _mm_mul_ps(a2, _mm_shuffle_ps(b2, b2, _FMA_SELECT(2))));
                c2 = _mm_add_ps(c2, _mm_mul_ps(a3, _mm_shuffle_ps(b2, b2, _FMA_SELECT(3))));

                const __m128 b3 = _mm_load_ps(b + 12);
                c3 = _mm_add_ps(c3, _mm_mul_ps(a0, _mm_shuffle_ps(b3, b3, _FMA_SELECT(0))));
                c3 = _mm_add_ps(c3, _mm_mul_ps(a1, _mm_shuffle_ps(b3, b3, _FMA_SELECT(1))));
                c3 = _mm_add_ps(c3, _mm_mul_ps(a2, _mm_shuffle_ps(b3, b3, _FMA_SELECT(2))));
                c3 = _mm_add_ps(c3, _mm_mul_ps(a3, _mm_shuffle_ps(b3, b3, _FMA_SELECT(3))));
        }

        _mm_store_ps(out + 0, c0);
        _mm_store_ps(out + 4, c1);
        _mm_store_ps(out + 8, c2);
        _mm_store_ps(out + 12, c3);
}

NFN_MK_PROC_DECL_STD(float, avx, , , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, float);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        float *out = (float *)ans;
        __m256 c0 = _mm256_setzero_ps();
        __m256 c1 = _mm256_setzero_ps();
        __m256 c2 = _mm256_setzero_ps();
        __m256 c3 = _mm256_setzero_ps();

        for (size_t k = 0; k < depth; k += 2) {
                const float *a = (const float *)(left + k);
                const float *b = (const float *)(right + k);
                const __m256 a0 = _mm256_load_ps(a + 0);
                const __m256 a1 = _mm256_load_ps(a + 8);
                const __m256 a2 = _mm256_load_ps(a + 16);
                const __m256 a3 = _mm256_load_ps(a + 24);

                const __m256 b0 = _mm256_load_ps(b + 0);
                c0 = _mm256_add_ps(c0, _mm256_mul_ps(a0, _mm256_permute_ps(b0, _FMA_SELECT(0))));
                c0 = _mm256_add_ps(c0, _mm256_mul_ps(a1, _mm256_permute_ps(b0, _FMA_SELECT(1))));
                c0 = _mm256_add_ps(c0, _mm256_mul_ps(a2, _mm256_permute_ps(b0, _FMA_SELECT(2))));
                c0 = _mm256_add_ps(c0, _mm256_mul_ps(a3, _mm256_permute_ps(b0, _FMA_SELECT(3))));

                const __m256 b1 = _mm256_load_ps(b + 8);
                c1 = _mm256_add_ps(c1, _mm256_mul_ps(a0, _mm256_permute_ps(b1, _FMA_SELECT(0))));
                c1 = _mm256_add_ps(c1, _mm256_mul_ps(a1, _mm256_permute_ps(b1, _FMA_SELECT(1))));
                c1 = _mm256_add_ps(c1, _mm256_mul_ps(a2, _mm256_permute_ps(b1, _FMA_SELECT(2))));
                c1 = _mm256_add_ps(c1, _mm256_mul_ps(a3, _mm256_permute_ps(b1, _FMA_SELECT(3))));

                const __m256 b2 = _mm256_load_ps(b + 16);
                c2 = _mm256_add_ps(c2, _mm256_mul_ps(a0, _mm256_permute_ps(b2, _FMA_SELECT(0))));
                c2 = _mm256_add_ps(c2, _mm256_mul_ps(a1, _mm256_permute_ps(b2, _FMA_SELECT(1))));
                c2 = _mm256_add_ps(c2, _mm256_mul_ps(a2, _mm256_permute_ps(b2, _FMA_SELECT(2))));
                c2 = _mm256_add_ps(c2, _mm256_mul_ps(a3, _mm256_permute_ps(b2, _FMA_SELECT(3))));

                const __m256 b3 = _mm256_load_ps(b + 24);
                c3 = _mm256_add_ps(c3, _mm256_mul_ps(a0, _mm256_permute_ps(b3, _FMA_SELECT(0))));
                c3 = _mm256_add_ps(c3, _mm256_mul_ps(a1, _mm256_permute_ps(b3, _FMA_SELECT(1))));
                c3 = _mm256_add_ps(c3, _mm256_mul_ps(a2, _mm256_permute_ps(b3, _FMA_SELECT(2))));
                c3 = _mm256_add_ps(c3, _mm256_mul_ps(a3, _mm256_permute_ps(b3, _FMA_SELECT(3))));
        }

        const __m128 sum0 = _mm_add_ps(_mm256_castps256_ps128(c0), _mm256_extractf128_ps(c0, 1));
        const __m128 sum1 = _mm_add_ps(_mm256_castps256_ps128(c1), _mm256_extractf128_ps(c1, 1));
        const __m128 sum2 = _mm_add_ps(_mm256_castps256_ps128(c2), _mm256_extractf128_ps(c2, 1));
        const __m128 sum3 = _mm_add_ps(_mm256_castps256_ps128(c3), _mm256_extractf128_ps(c3, 1));

        _mm_store_ps(out + 0, _mm_add_ps(_mm_load_ps(out + 0), sum0));
        _mm_store_ps(out + 4, _mm_add_ps(_mm_load_ps(out + 4), sum1));
        _mm_store_ps(out + 8, _mm_add_ps(_mm_load_ps(out + 8), sum2));
        _mm_store_ps(out + 12, _mm_add_ps(_mm_load_ps(out + 12), sum3));
}

NFN_MK_PROC_DECL_STD(float, avx, _fma, , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, float);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        float *out = (float *)ans;
        __m256 c0 = _mm256_setzero_ps();
        __m256 c1 = _mm256_setzero_ps();
        __m256 c2 = _mm256_setzero_ps();
        __m256 c3 = _mm256_setzero_ps();

        for (size_t k = 0; k < depth; k += 2) {
                const float *a = (const float *)(left + k);
                const float *b = (const float *)(right + k);
                const __m256 a0 = _mm256_load_ps(a + 0);
                const __m256 a1 = _mm256_load_ps(a + 8);
                const __m256 a2 = _mm256_load_ps(a + 16);
                const __m256 a3 = _mm256_load_ps(a + 24);

                const __m256 b0 = _mm256_load_ps(b + 0);
                c0 = _mm256_fmadd_ps(a0, _mm256_permute_ps(b0, _FMA_SELECT(0)), c0);
                c0 = _mm256_fmadd_ps(a1, _mm256_permute_ps(b0, _FMA_SELECT(1)), c0);
                c0 = _mm256_fmadd_ps(a2, _mm256_permute_ps(b0, _FMA_SELECT(2)), c0);
                c0 = _mm256_fmadd_ps(a3, _mm256_permute_ps(b0, _FMA_SELECT(3)), c0);

                const __m256 b1 = _mm256_load_ps(b + 8);
                c1 = _mm256_fmadd_ps(a0, _mm256_permute_ps(b1, _FMA_SELECT(0)), c1);
                c1 = _mm256_fmadd_ps(a1, _mm256_permute_ps(b1, _FMA_SELECT(1)), c1);
                c1 = _mm256_fmadd_ps(a2, _mm256_permute_ps(b1, _FMA_SELECT(2)), c1);
                c1 = _mm256_fmadd_ps(a3, _mm256_permute_ps(b1, _FMA_SELECT(3)), c1);

                const __m256 b2 = _mm256_load_ps(b + 16);
                c2 = _mm256_fmadd_ps(a0, _mm256_permute_ps(b2, _FMA_SELECT(0)), c2);
                c2 = _mm256_fmadd_ps(a1, _mm256_permute_ps(b2, _FMA_SELECT(1)), c2);
                c2 = _mm256_fmadd_ps(a2, _mm256_permute_ps(b2, _FMA_SELECT(2)), c2);
                c2 = _mm256_fmadd_ps(a3, _mm256_permute_ps(b2, _FMA_SELECT(3)), c2);

                const __m256 b3 = _mm256_load_ps(b + 24);
                c3 = _mm256_fmadd_ps(a0, _mm256_permute_ps(b3, _FMA_SELECT(0)), c3);
                c3 = _mm256_fmadd_ps(a1, _mm256_permute_ps(b3, _FMA_SELECT(1)), c3);
                c3 = _mm256_fmadd_ps(a2, _mm256_permute_ps(b3, _FMA_SELECT(2)), c3);
                c3 = _mm256_fmadd_ps(a3, _mm256_permute_ps(b3, _FMA_SELECT(3)), c3);
        }

        const __m128 sum0 = _mm_add_ps(_mm256_castps256_ps128(c0), _mm256_extractf128_ps(c0, 1));
        const __m128 sum1 = _mm_add_ps(_mm256_castps256_ps128(c1), _mm256_extractf128_ps(c1, 1));
        const __m128 sum2 = _mm_add_ps(_mm256_castps256_ps128(c2), _mm256_extractf128_ps(c2, 1));
        const __m128 sum3 = _mm_add_ps(_mm256_castps256_ps128(c3), _mm256_extractf128_ps(c3, 1));

        _mm_store_ps(out + 0, _mm_add_ps(_mm_load_ps(out + 0), sum0));
        _mm_store_ps(out + 4, _mm_add_ps(_mm_load_ps(out + 4), sum1));
        _mm_store_ps(out + 8, _mm_add_ps(_mm_load_ps(out + 8), sum2));
        _mm_store_ps(out + 12, _mm_add_ps(_mm_load_ps(out + 12), sum3));
}

NFN_MK_PROC_DECL_STD(float, 512, , , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, float);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        float *out = (float *)ans;
        __m512 c0 = _mm512_setzero_ps();
        __m512 c1 = _mm512_setzero_ps();
        __m512 c2 = _mm512_setzero_ps();
        __m512 c3 = _mm512_setzero_ps();

        for (size_t k = 0; k < depth; k += 4) {
                const float *a = (const float *)(left + k);
                const float *b = (const float *)(right + k);
                const __m512 a0 = _mm512_load_ps(a + 0);
                const __m512 a1 = _mm512_load_ps(a + 16);
                const __m512 a2 = _mm512_load_ps(a + 32);
                const __m512 a3 = _mm512_load_ps(a + 48);

                const __m512 b0 = _mm512_load_ps(b + 0);
                c0 = _mm512_fmadd_ps(a0, _mm512_permute_ps(b0, _FMA_SELECT(0)), c0);
                c0 = _mm512_fmadd_ps(a1, _mm512_permute_ps(b0, _FMA_SELECT(1)), c0);
                c0 = _mm512_fmadd_ps(a2, _mm512_permute_ps(b0, _FMA_SELECT(2)), c0);
                c0 = _mm512_fmadd_ps(a3, _mm512_permute_ps(b0, _FMA_SELECT(3)), c0);

                const __m512 b1 = _mm512_load_ps(b + 16);
                c1 = _mm512_fmadd_ps(a0, _mm512_permute_ps(b1, _FMA_SELECT(0)), c1);
                c1 = _mm512_fmadd_ps(a1, _mm512_permute_ps(b1, _FMA_SELECT(1)), c1);
                c1 = _mm512_fmadd_ps(a2, _mm512_permute_ps(b1, _FMA_SELECT(2)), c1);
                c1 = _mm512_fmadd_ps(a3, _mm512_permute_ps(b1, _FMA_SELECT(3)), c1);

                const __m512 b2 = _mm512_load_ps(b + 32);
                c2 = _mm512_fmadd_ps(a0, _mm512_permute_ps(b2, _FMA_SELECT(0)), c2);
                c2 = _mm512_fmadd_ps(a1, _mm512_permute_ps(b2, _FMA_SELECT(1)), c2);
                c2 = _mm512_fmadd_ps(a2, _mm512_permute_ps(b2, _FMA_SELECT(2)), c2);
                c2 = _mm512_fmadd_ps(a3, _mm512_permute_ps(b2, _FMA_SELECT(3)), c2);

                const __m512 b3 = _mm512_load_ps(b + 48);
                c3 = _mm512_fmadd_ps(a0, _mm512_permute_ps(b3, _FMA_SELECT(0)), c3);
                c3 = _mm512_fmadd_ps(a1, _mm512_permute_ps(b3, _FMA_SELECT(1)), c3);
                c3 = _mm512_fmadd_ps(a2, _mm512_permute_ps(b3, _FMA_SELECT(2)), c3);
                c3 = _mm512_fmadd_ps(a3, _mm512_permute_ps(b3, _FMA_SELECT(3)), c3);
        }

        const __m256 h0 = _mm256_add_ps(_mm512_castps512_ps256(c0),
                                               _mm256_castpd_ps(_mm512_extractf64x4_pd(_mm512_castps_pd(c0), 1)));
        const __m256 h1 = _mm256_add_ps(_mm512_castps512_ps256(c1),
                                               _mm256_castpd_ps(_mm512_extractf64x4_pd(_mm512_castps_pd(c1), 1)));
        const __m256 h2 = _mm256_add_ps(_mm512_castps512_ps256(c2),
                                               _mm256_castpd_ps(_mm512_extractf64x4_pd(_mm512_castps_pd(c2), 1)));
        const __m256 h3 = _mm256_add_ps(_mm512_castps512_ps256(c3),
                                               _mm256_castpd_ps(_mm512_extractf64x4_pd(_mm512_castps_pd(c3), 1)));
        const __m128 sum0 = _mm_add_ps(_mm256_castps256_ps128(h0), _mm256_extractf128_ps(h0, 1));
        const __m128 sum1 = _mm_add_ps(_mm256_castps256_ps128(h1), _mm256_extractf128_ps(h1, 1));
        const __m128 sum2 = _mm_add_ps(_mm256_castps256_ps128(h2), _mm256_extractf128_ps(h2, 1));
        const __m128 sum3 = _mm_add_ps(_mm256_castps256_ps128(h3), _mm256_extractf128_ps(h3, 1));

        _mm_store_ps(out + 0, _mm_add_ps(_mm_load_ps(out + 0), sum0));
        _mm_store_ps(out + 4, _mm_add_ps(_mm_load_ps(out + 4), sum1));
        _mm_store_ps(out + 8, _mm_add_ps(_mm_load_ps(out + 8), sum2));
        _mm_store_ps(out + 12, _mm_add_ps(_mm_load_ps(out + 12), sum3));
}

NFN_MK_PROC_DECL_STD(double, sse, , , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, double);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        double *out = (double *)ans;
        __m128d c0_lo = _mm_load_pd(out + 0);
        __m128d c0_hi = _mm_load_pd(out + 2);
        __m128d c1_lo = _mm_load_pd(out + 4);
        __m128d c1_hi = _mm_load_pd(out + 6);
        __m128d c2_lo = _mm_load_pd(out + 8);
        __m128d c2_hi = _mm_load_pd(out + 10);
        __m128d c3_lo = _mm_load_pd(out + 12);
        __m128d c3_hi = _mm_load_pd(out + 14);

        for (size_t k = 0; k < depth; ++k) {
                const double *left_values = (const double *)(left + k);
                const double *right_values = (const double *)(right + k);

                NFN_MK_FMA_F64_SSE_PHASE(0);
                NFN_MK_FMA_F64_SSE_PHASE(1);
                NFN_MK_FMA_F64_SSE_PHASE(2);
                NFN_MK_FMA_F64_SSE_PHASE(3);
        }

        _mm_store_pd(out + 0, c0_lo);
        _mm_store_pd(out + 2, c0_hi);
        _mm_store_pd(out + 4, c1_lo);
        _mm_store_pd(out + 6, c1_hi);
        _mm_store_pd(out + 8, c2_lo);
        _mm_store_pd(out + 10, c2_hi);
        _mm_store_pd(out + 12, c3_lo);
        _mm_store_pd(out + 14, c3_hi);
}

NFN_MK_PROC_DECL_STD(double, avx, , , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, double);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        double *out = (double *)ans;
        __m256d c0 = _mm256_load_pd(out + 0);
        __m256d c1 = _mm256_load_pd(out + 4);
        __m256d c2 = _mm256_load_pd(out + 8);
        __m256d c3 = _mm256_load_pd(out + 12);

        for (size_t k = 0; k < depth; ++k) {
                const double *a = (const double *)(left + k);
                const double *b = (const double *)(right + k);
                const __m256d a0 = _mm256_load_pd(a + 0);
                const __m256d a1 = _mm256_load_pd(a + 4);
                const __m256d a2 = _mm256_load_pd(a + 8);
                const __m256d a3 = _mm256_load_pd(a + 12);

                c0 = _mm256_add_pd(c0, _mm256_mul_pd(a0, _mm256_broadcast_sd(b + 0)));
                c0 = _mm256_add_pd(c0, _mm256_mul_pd(a1, _mm256_broadcast_sd(b + 1)));
                c0 = _mm256_add_pd(c0, _mm256_mul_pd(a2, _mm256_broadcast_sd(b + 2)));
                c0 = _mm256_add_pd(c0, _mm256_mul_pd(a3, _mm256_broadcast_sd(b + 3)));

                c1 = _mm256_add_pd(c1, _mm256_mul_pd(a0, _mm256_broadcast_sd(b + 4)));
                c1 = _mm256_add_pd(c1, _mm256_mul_pd(a1, _mm256_broadcast_sd(b + 5)));
                c1 = _mm256_add_pd(c1, _mm256_mul_pd(a2, _mm256_broadcast_sd(b + 6)));
                c1 = _mm256_add_pd(c1, _mm256_mul_pd(a3, _mm256_broadcast_sd(b + 7)));

                c2 = _mm256_add_pd(c2, _mm256_mul_pd(a0, _mm256_broadcast_sd(b + 8)));
                c2 = _mm256_add_pd(c2, _mm256_mul_pd(a1, _mm256_broadcast_sd(b + 9)));
                c2 = _mm256_add_pd(c2, _mm256_mul_pd(a2, _mm256_broadcast_sd(b + 10)));
                c2 = _mm256_add_pd(c2, _mm256_mul_pd(a3, _mm256_broadcast_sd(b + 11)));

                c3 = _mm256_add_pd(c3, _mm256_mul_pd(a0, _mm256_broadcast_sd(b + 12)));
                c3 = _mm256_add_pd(c3, _mm256_mul_pd(a1, _mm256_broadcast_sd(b + 13)));
                c3 = _mm256_add_pd(c3, _mm256_mul_pd(a2, _mm256_broadcast_sd(b + 14)));
                c3 = _mm256_add_pd(c3, _mm256_mul_pd(a3, _mm256_broadcast_sd(b + 15)));
        }

        _mm256_store_pd(out + 0, c0);
        _mm256_store_pd(out + 4, c1);
        _mm256_store_pd(out + 8, c2);
        _mm256_store_pd(out + 12, c3);
}

NFN_MK_PROC_DECL_STD(double, avx, _fma, , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, double);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        double *out = (double *)ans;
        __m256d c0 = _mm256_load_pd(out + 0);
        __m256d c1 = _mm256_load_pd(out + 4);
        __m256d c2 = _mm256_load_pd(out + 8);
        __m256d c3 = _mm256_load_pd(out + 12);

        for (size_t k = 0; k < depth; ++k) {
                const double *a = (const double *)(left + k);
                const double *b = (const double *)(right + k);
                const __m256d a0 = _mm256_load_pd(a + 0);
                const __m256d a1 = _mm256_load_pd(a + 4);
                const __m256d a2 = _mm256_load_pd(a + 8);
                const __m256d a3 = _mm256_load_pd(a + 12);

                c0 = _mm256_fmadd_pd(a0, _mm256_broadcast_sd(b + 0), c0);
                c0 = _mm256_fmadd_pd(a1, _mm256_broadcast_sd(b + 1), c0);
                c0 = _mm256_fmadd_pd(a2, _mm256_broadcast_sd(b + 2), c0);
                c0 = _mm256_fmadd_pd(a3, _mm256_broadcast_sd(b + 3), c0);

                c1 = _mm256_fmadd_pd(a0, _mm256_broadcast_sd(b + 4), c1);
                c1 = _mm256_fmadd_pd(a1, _mm256_broadcast_sd(b + 5), c1);
                c1 = _mm256_fmadd_pd(a2, _mm256_broadcast_sd(b + 6), c1);
                c1 = _mm256_fmadd_pd(a3, _mm256_broadcast_sd(b + 7), c1);

                c2 = _mm256_fmadd_pd(a0, _mm256_broadcast_sd(b + 8), c2);
                c2 = _mm256_fmadd_pd(a1, _mm256_broadcast_sd(b + 9), c2);
                c2 = _mm256_fmadd_pd(a2, _mm256_broadcast_sd(b + 10), c2);
                c2 = _mm256_fmadd_pd(a3, _mm256_broadcast_sd(b + 11), c2);

                c3 = _mm256_fmadd_pd(a0, _mm256_broadcast_sd(b + 12), c3);
                c3 = _mm256_fmadd_pd(a1, _mm256_broadcast_sd(b + 13), c3);
                c3 = _mm256_fmadd_pd(a2, _mm256_broadcast_sd(b + 14), c3);
                c3 = _mm256_fmadd_pd(a3, _mm256_broadcast_sd(b + 15), c3);
        }

        _mm256_store_pd(out + 0, c0);
        _mm256_store_pd(out + 4, c1);
        _mm256_store_pd(out + 8, c2);
        _mm256_store_pd(out + 12, c3);
}

NFN_MK_PROC_DECL_STD(double, 512, , , fma)
{
        __mk_param_std(LEFT_RIGHT_ANS, double);
        (void)axes;
        (void)scalar_pack;
        const size_t depth = positions[2].width;
        double *out = (double *)ans;
        __m512d c0 = _mm512_setzero_pd();
        __m512d c1 = _mm512_setzero_pd();
        __m512d c2 = _mm512_setzero_pd();
        __m512d c3 = _mm512_setzero_pd();

        for (size_t k = 0; k < depth; k += 2) {
                const double *a = (const double *)(left + k);
                const double *b = (const double *)(right + k);
                const __m512d a0 = _mm512_load_pd(a + 0);
                const __m512d a1 = _mm512_load_pd(a + 8);
                const __m512d a2 = _mm512_load_pd(a + 16);
                const __m512d a3 = _mm512_load_pd(a + 24);

                const __m512d b0 = _mm512_load_pd(b + 0);
                c0 = _mm512_fmadd_pd(a0, _mm512_permutex_pd(b0, _FMA_SELECT(0)), c0);
                c0 = _mm512_fmadd_pd(a1, _mm512_permutex_pd(b0, _FMA_SELECT(1)), c0);
                c0 = _mm512_fmadd_pd(a2, _mm512_permutex_pd(b0, _FMA_SELECT(2)), c0);
                c0 = _mm512_fmadd_pd(a3, _mm512_permutex_pd(b0, _FMA_SELECT(3)), c0);

                const __m512d b1 = _mm512_load_pd(b + 8);
                c1 = _mm512_fmadd_pd(a0, _mm512_permutex_pd(b1, _FMA_SELECT(0)), c1);
                c1 = _mm512_fmadd_pd(a1, _mm512_permutex_pd(b1, _FMA_SELECT(1)), c1);
                c1 = _mm512_fmadd_pd(a2, _mm512_permutex_pd(b1, _FMA_SELECT(2)), c1);
                c1 = _mm512_fmadd_pd(a3, _mm512_permutex_pd(b1, _FMA_SELECT(3)), c1);

                const __m512d b2 = _mm512_load_pd(b + 16);
                c2 = _mm512_fmadd_pd(a0, _mm512_permutex_pd(b2, _FMA_SELECT(0)), c2);
                c2 = _mm512_fmadd_pd(a1, _mm512_permutex_pd(b2, _FMA_SELECT(1)), c2);
                c2 = _mm512_fmadd_pd(a2, _mm512_permutex_pd(b2, _FMA_SELECT(2)), c2);
                c2 = _mm512_fmadd_pd(a3, _mm512_permutex_pd(b2, _FMA_SELECT(3)), c2);

                const __m512d b3 = _mm512_load_pd(b + 24);
                c3 = _mm512_fmadd_pd(a0, _mm512_permutex_pd(b3, _FMA_SELECT(0)), c3);
                c3 = _mm512_fmadd_pd(a1, _mm512_permutex_pd(b3, _FMA_SELECT(1)), c3);
                c3 = _mm512_fmadd_pd(a2, _mm512_permutex_pd(b3, _FMA_SELECT(2)), c3);
                c3 = _mm512_fmadd_pd(a3, _mm512_permutex_pd(b3, _FMA_SELECT(3)), c3);
        }

        const __m256d h0 = _mm256_add_pd(_mm512_castpd512_pd256(c0),
                                               _mm512_extractf64x4_pd(c0, 1));
        const __m256d h1 = _mm256_add_pd(_mm512_castpd512_pd256(c1),
                                               _mm512_extractf64x4_pd(c1, 1));
        const __m256d h2 = _mm256_add_pd(_mm512_castpd512_pd256(c2),
                                               _mm512_extractf64x4_pd(c2, 1));
        const __m256d h3 = _mm256_add_pd(_mm512_castpd512_pd256(c3),
                                               _mm512_extractf64x4_pd(c3, 1));

        _mm256_store_pd(out + 0, _mm256_add_pd(_mm256_load_pd(out + 0), h0));
        _mm256_store_pd(out + 4, _mm256_add_pd(_mm256_load_pd(out + 4), h1));
        _mm256_store_pd(out + 8, _mm256_add_pd(_mm256_load_pd(out + 8), h2));
        _mm256_store_pd(out + 12, _mm256_add_pd(_mm256_load_pd(out + 12), h3));
}

#endif
