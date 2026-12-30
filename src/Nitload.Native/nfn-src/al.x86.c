#include "nfn_target.h"

#if NFN_IS_ARCH(NFN_ARCH_X86_64)

#include <immintrin.h>
#include "nfn_intrinsic.context.x86.h"

NFN_AL_PROC_DECL_STD(, sse, , , flow_no_align)
{
        (void)axes;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                positions[2].width, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        return aligned_width[0];
}

NFN_AL_PROC_DECL_STD(float, sse, , , align_fma_left)
{
        (void)axes;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                positions[2].width, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        return aligned_width[0] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(float, sse, , , align_fma_right)
{
        (void)axes;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                positions[2].width, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        return aligned_width[1] * aligned_width[2];
}

/* Each output kernel reserves a writeback header followed by one group per K batch.
 * Keep the 16-byte store followed by a scalar overwrite of lane 2 in every FMA Ans
 * variant. No consumer reads the intermediate vector.
 */
NFN_AL_PROC_DECL_STD(float, sse, , , align_fma_ans)
{
        register const uint32_t batches = axes[2].batch;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                0, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        aligned_width[2] = batches + 1;
        return aligned_width[0] * aligned_width[1] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(double, sse, , , align_fma_ans)
{
        register const uint32_t batches = axes[2].batch;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                0, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        aligned_width[2] = batches + 1;
        return aligned_width[0] * aligned_width[1] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(float, avx, , , align_fma_left)
{
        (void)axes;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                positions[2].width, positions[3].width);
        register const __m128i bias = _mm_setr_epi32(0, 0, 1, 0);
        register const __m128i aligned = _mm_andnot_si128(bias, _mm_add_epi32(v, bias));
        _mm_storeu_si128((__m128i *)aligned_width, aligned);
        return aligned_width[0] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(float, avx, , , align_fma_right)
{
        (void)axes;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                positions[2].width, positions[3].width);
        register const __m128i bias = _mm_setr_epi32(0, 0, 1, 0);
        register const __m128i aligned = _mm_andnot_si128(bias, _mm_add_epi32(v, bias));
        _mm_storeu_si128((__m128i *)aligned_width, aligned);
        return aligned_width[1] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(float, avx, , , align_fma_ans)
{
        register const uint32_t batches = axes[2].batch;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                0, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        aligned_width[2] = batches * 2 + 1;
        return aligned_width[0] * aligned_width[1] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(double, avx, , , align_fma_ans)
{
        register const uint32_t batches = axes[2].batch;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                0, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        aligned_width[2] = batches + 1;
        return aligned_width[0] * aligned_width[1] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(float, 512, , , align_fma_left)
{
        (void)axes;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                positions[2].width, positions[3].width);
        register const __m128i bias = _mm_setr_epi32(0, 0, 3, 0);
        register const __m128i aligned = _mm_andnot_si128(bias, _mm_add_epi32(v, bias));
        _mm_storeu_si128((__m128i *)aligned_width, aligned);
        return aligned_width[0] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(float, 512, , , align_fma_right)
{
        (void)axes;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                positions[2].width, positions[3].width);
        register const __m128i bias = _mm_setr_epi32(0, 0, 3, 0);
        register const __m128i aligned = _mm_andnot_si128(bias, _mm_add_epi32(v, bias));
        _mm_storeu_si128((__m128i *)aligned_width, aligned);
        return aligned_width[1] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(float, 512, , , align_fma_ans)
{
        register const uint32_t batches = axes[2].batch;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                0, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        aligned_width[2] = batches * 4 + 1;
        return aligned_width[0] * aligned_width[1] * aligned_width[2];
}

NFN_AL_PROC_DECL_STD(double, 512, , , align_fma_ans)
{
        register const uint32_t batches = axes[2].batch;
        register const __m128i v = _mm_setr_epi32(positions[0].width, positions[1].width,
                                                0, positions[3].width);
        _mm_storeu_si128((__m128i *)aligned_width, v);
        aligned_width[2] = batches * 2 + 1;
        return aligned_width[0] * aligned_width[1] * aligned_width[2];
}

#endif
