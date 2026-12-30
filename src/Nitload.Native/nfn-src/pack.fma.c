#include "nfn_intrinsic.std.h"
#include "nfn_target.h"

#if NFN_IS_ARCH(NFN_ARCH_X86_64)

#include "nfn_intrinsic.context.x86.h"
#include <string.h>

/*
 * Position widths follow {M, N, K} in 4x4 kernels. Each FMA consumes one A row
 * (i fixed) and one B column (j fixed), contributing to one C(i,j).
 * A(i,k) = src[i + k * lda], B(k,j) = src[k + j * ldb].
 * Right packs one contiguous K strip per call. The caller selects j and advances
 * the source address before calling, even when K is split. Pack each strip
 * independently along K, with consecutive K kernels in SIMD lanes.
 * Pad the last group with zeros. A column occupies 128 bits for float
 * and 256 bits for double. The output stays in ordinary kernel order.
 */
NFN_IO_PROC_DECL_STD(float, sse, , , fma_pack_left)
{
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t depth = positions[2].width;
        const size_t lda = axes[0].length;

        for (size_t i = 0; i < positions[0].width; ++i) {
                const unsigned char *line = src + i * bytes;
                unsigned char *packed = dst + i * depth * bytes;
                for (size_t k = 0; k < depth; ++k) {
                        memcpy(packed + k * bytes, line + k * lda * bytes, bytes);
                }
        }
}

NFN_IO_PROC_DECL_STD(float, avx, , , fma_pack_left)
{
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t depth = positions[2].width;
        const size_t lda = axes[0].length;

        const size_t pitch = (depth + 1) & ~(size_t)1;
        if (positions[0].width == 0 || pitch * bytes > external_mem->size / positions[0].width) {
                return;
        }

        for (size_t i = 0; i < positions[0].width; ++i) {
                const unsigned char *line = src + i * bytes;
                unsigned char *packed = dst + i * pitch * bytes;
                size_t k = 0;
                for (; k + 2 <= depth; k += 2) {
                        unsigned char *out = packed + k * bytes;
                        __m256 x00 = _mm256_loadu_ps((const float *)(line + k * lda * bytes));
                        __m256 x01 = _mm256_loadu_ps((const float *)(line + k * lda * bytes) + 8);
                        __m256 x10 = _mm256_loadu_ps((const float *)(line + (k + 1) * lda * bytes));
                        __m256 x11 = _mm256_loadu_ps((const float *)(line + (k + 1) * lda * bytes) + 8);

                        __m256 y0 = _mm256_permute2f128_ps(x00, x10, 0x20);
                        __m256 y1 = _mm256_permute2f128_ps(x00, x10, 0x31);
                        __m256 y2 = _mm256_permute2f128_ps(x01, x11, 0x20);
                        __m256 y3 = _mm256_permute2f128_ps(x01, x11, 0x31);

                        _mm256_storeu_ps((float *)out, y0);
                        _mm256_storeu_ps((float *)out + 8, y1);
                        _mm256_storeu_ps((float *)out + 16, y2);
                        _mm256_storeu_ps((float *)out + 24, y3);
                }
                if (k < depth) {
                        unsigned char *out = packed + k * bytes;
                        __m256 x00 = _mm256_loadu_ps((const float *)(line + k * lda * bytes));
                        __m256 x01 = _mm256_loadu_ps((const float *)(line + k * lda * bytes) + 8);
                        __m256 x10 = _mm256_setzero_ps();
                        __m256 x11 = _mm256_setzero_ps();

                        __m256 y0 = _mm256_permute2f128_ps(x00, x10, 0x20);
                        __m256 y1 = _mm256_permute2f128_ps(x00, x10, 0x31);
                        __m256 y2 = _mm256_permute2f128_ps(x01, x11, 0x20);
                        __m256 y3 = _mm256_permute2f128_ps(x01, x11, 0x31);

                        _mm256_storeu_ps((float *)out, y0);
                        _mm256_storeu_ps((float *)out + 8, y1);
                        _mm256_storeu_ps((float *)out + 16, y2);
                        _mm256_storeu_ps((float *)out + 24, y3);
                }
        }
}

NFN_IO_PROC_DECL_STD(float, 512, , , fma_pack_left)
{
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t depth = positions[2].width;
        const size_t lda = axes[0].length;

        const size_t pitch = (depth + 3) & ~(size_t)3;
        if (positions[0].width == 0 || pitch * bytes > external_mem->size / positions[0].width) {
                return;
        }

        for (size_t i = 0; i < positions[0].width; ++i) {
                const unsigned char *line = src + i * bytes;
                unsigned char *packed = dst + i * pitch * bytes;
                size_t k = 0;
                for (; k + 4 <= depth; k += 4) {
                        unsigned char *out = packed + k * bytes;
                        __m512 x0 = _mm512_loadu_ps((const float *)(line + k * lda * bytes));
                        __m512 x1 = _mm512_loadu_ps((const float *)(line + (k + 1) * lda * bytes));
                        __m512 x2 = _mm512_loadu_ps((const float *)(line + (k + 2) * lda * bytes));
                        __m512 x3 = _mm512_loadu_ps((const float *)(line + (k + 3) * lda * bytes));

                        __m512 p0 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(1, 0, 1, 0));
                        __m512 p1 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(1, 0, 1, 0));
                        __m512 p2 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(3, 2, 3, 2));
                        __m512 p3 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(3, 2, 3, 2));

                        __m512 y0 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(2, 0, 2, 0));
                        __m512 y1 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(3, 1, 3, 1));
                        __m512 y2 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(2, 0, 2, 0));
                        __m512 y3 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(3, 1, 3, 1));

                        _mm512_storeu_ps((float *)out, y0);
                        _mm512_storeu_ps((float *)out + 16, y1);
                        _mm512_storeu_ps((float *)out + 32, y2);
                        _mm512_storeu_ps((float *)out + 48, y3);
                }
                if (k < depth) {
                        unsigned char *out = packed + k * bytes;
                        __m512 x0 = _mm512_loadu_ps((const float *)(line + k * lda * bytes));
                        __m512 x1 = k + 1 < depth ?
                                _mm512_loadu_ps((const float *)(line + (k + 1) * lda * bytes)) : _mm512_setzero_ps();
                        __m512 x2 = k + 2 < depth ?
                                _mm512_loadu_ps((const float *)(line + (k + 2) * lda * bytes)) : _mm512_setzero_ps();
                        __m512 x3 = _mm512_setzero_ps();

                        __m512 p0 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(1, 0, 1, 0));
                        __m512 p1 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(1, 0, 1, 0));
                        __m512 p2 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(3, 2, 3, 2));
                        __m512 p3 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(3, 2, 3, 2));

                        __m512 y0 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(2, 0, 2, 0));
                        __m512 y1 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(3, 1, 3, 1));
                        __m512 y2 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(2, 0, 2, 0));
                        __m512 y3 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(3, 1, 3, 1));

                        _mm512_storeu_ps((float *)out, y0);
                        _mm512_storeu_ps((float *)out + 16, y1);
                        _mm512_storeu_ps((float *)out + 32, y2);
                        _mm512_storeu_ps((float *)out + 48, y3);
                }
        }
}

NFN_IO_PROC_DECL_STD(float, sse, , , fma_pack_right)
{
        (void)axes;
        (void)auxiliary;
        memcpy(destination, (const void *)(uintptr_t)external_mem->address,
               positions[2].width * sizeof(MAT_KERNEL(float)));
}

NFN_IO_PROC_DECL_STD(float, avx, , , fma_pack_right)
{
        (void)axes;
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t depth = positions[2].width;

        const size_t pitch = (depth + 1) & ~(size_t)1;
        if (pitch * bytes > external_mem->size) {
                return;
        }

        size_t k = 0;
        for (; k + 2 <= depth; k += 2) {
                unsigned char *out = dst + k * bytes;
                __m256 x00 = _mm256_loadu_ps((const float *)(src + k * bytes));
                __m256 x01 = _mm256_loadu_ps((const float *)(src + k * bytes) + 8);
                __m256 x10 = _mm256_loadu_ps((const float *)(src + (k + 1) * bytes));
                __m256 x11 = _mm256_loadu_ps((const float *)(src + (k + 1) * bytes) + 8);

                __m256 y0 = _mm256_permute2f128_ps(x00, x10, 0x20);
                __m256 y1 = _mm256_permute2f128_ps(x00, x10, 0x31);
                __m256 y2 = _mm256_permute2f128_ps(x01, x11, 0x20);
                __m256 y3 = _mm256_permute2f128_ps(x01, x11, 0x31);

                _mm256_storeu_ps((float *)out, y0);
                _mm256_storeu_ps((float *)out + 8, y1);
                _mm256_storeu_ps((float *)out + 16, y2);
                _mm256_storeu_ps((float *)out + 24, y3);
        }
        if (k < depth) {
                unsigned char *out = dst + k * bytes;
                __m256 x00 = _mm256_loadu_ps((const float *)(src + k * bytes));
                __m256 x01 = _mm256_loadu_ps((const float *)(src + k * bytes) + 8);
                __m256 x10 = _mm256_setzero_ps();
                __m256 x11 = _mm256_setzero_ps();

                __m256 y0 = _mm256_permute2f128_ps(x00, x10, 0x20);
                __m256 y1 = _mm256_permute2f128_ps(x00, x10, 0x31);
                __m256 y2 = _mm256_permute2f128_ps(x01, x11, 0x20);
                __m256 y3 = _mm256_permute2f128_ps(x01, x11, 0x31);

                _mm256_storeu_ps((float *)out, y0);
                _mm256_storeu_ps((float *)out + 8, y1);
                _mm256_storeu_ps((float *)out + 16, y2);
                _mm256_storeu_ps((float *)out + 24, y3);
        }
}

NFN_IO_PROC_DECL_STD(float, 512, , , fma_pack_right)
{
        (void)axes;
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t depth = positions[2].width;

        const size_t pitch = (depth + 3) & ~(size_t)3;
        if (pitch * bytes > external_mem->size) {
                return;
        }

        size_t k = 0;
        for (; k + 4 <= depth; k += 4) {
                unsigned char *out = dst + k * bytes;
                __m512 x0 = _mm512_loadu_ps((const float *)(src + k * bytes));
                __m512 x1 = _mm512_loadu_ps((const float *)(src + (k + 1) * bytes));
                __m512 x2 = _mm512_loadu_ps((const float *)(src + (k + 2) * bytes));
                __m512 x3 = _mm512_loadu_ps((const float *)(src + (k + 3) * bytes));

                __m512 p0 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(1, 0, 1, 0));
                __m512 p1 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(1, 0, 1, 0));
                __m512 p2 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(3, 2, 3, 2));
                __m512 p3 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(3, 2, 3, 2));

                __m512 y0 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(2, 0, 2, 0));
                __m512 y1 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(3, 1, 3, 1));
                __m512 y2 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(2, 0, 2, 0));
                __m512 y3 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(3, 1, 3, 1));

                _mm512_storeu_ps((float *)out, y0);
                _mm512_storeu_ps((float *)out + 16, y1);
                _mm512_storeu_ps((float *)out + 32, y2);
                _mm512_storeu_ps((float *)out + 48, y3);
        }
        if (k < depth) {
                unsigned char *out = dst + k * bytes;
                __m512 x0 = _mm512_loadu_ps((const float *)(src + k * bytes));
                __m512 x1 = k + 1 < depth ?
                        _mm512_loadu_ps((const float *)(src + (k + 1) * bytes)) : _mm512_setzero_ps();
                __m512 x2 = k + 2 < depth ?
                        _mm512_loadu_ps((const float *)(src + (k + 2) * bytes)) : _mm512_setzero_ps();
                __m512 x3 = _mm512_setzero_ps();

                __m512 p0 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(1, 0, 1, 0));
                __m512 p1 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(1, 0, 1, 0));
                __m512 p2 = _mm512_shuffle_f32x4(x0, x1, _MM_SHUFFLE(3, 2, 3, 2));
                __m512 p3 = _mm512_shuffle_f32x4(x2, x3, _MM_SHUFFLE(3, 2, 3, 2));

                __m512 y0 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(2, 0, 2, 0));
                __m512 y1 = _mm512_shuffle_f32x4(p0, p1, _MM_SHUFFLE(3, 1, 3, 1));
                __m512 y2 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(2, 0, 2, 0));
                __m512 y3 = _mm512_shuffle_f32x4(p2, p3, _MM_SHUFFLE(3, 1, 3, 1));

                _mm512_storeu_ps((float *)out, y0);
                _mm512_storeu_ps((float *)out + 16, y1);
                _mm512_storeu_ps((float *)out + 32, y2);
                _mm512_storeu_ps((float *)out + 48, y3);
        }
}

NFN_IO_PROC_DECL_STD(double, sse, , , fma_pack_left)
{
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t depth = positions[2].width;
        const size_t lda = axes[0].length;

        for (size_t i = 0; i < positions[0].width; ++i) {
                const unsigned char *line = src + i * bytes;
                unsigned char *packed = dst + i * depth * bytes;
                for (size_t k = 0; k < depth; ++k) {
                        memcpy(packed + k * bytes, line + k * lda * bytes, bytes);
                }
        }
}

NFN_IO_PROC_DECL_STD(double, avx, , , fma_pack_left)
{
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t depth = positions[2].width;
        const size_t lda = axes[0].length;

        for (size_t i = 0; i < positions[0].width; ++i) {
                const unsigned char *line = src + i * bytes;
                unsigned char *packed = dst + i * depth * bytes;
                for (size_t k = 0; k < depth; ++k) {
                        const unsigned char *in = line + k * lda * bytes;
                        unsigned char *out = packed + k * bytes;
                        __m256d x0 = _mm256_loadu_pd((const double *)in);
                        __m256d x1 = _mm256_loadu_pd((const double *)in + 4);
                        __m256d x2 = _mm256_loadu_pd((const double *)in + 8);
                        __m256d x3 = _mm256_loadu_pd((const double *)in + 12);

                        _mm256_storeu_pd((double *)out, x0);
                        _mm256_storeu_pd((double *)out + 4, x1);
                        _mm256_storeu_pd((double *)out + 8, x2);
                        _mm256_storeu_pd((double *)out + 12, x3);
                }
        }
}

NFN_IO_PROC_DECL_STD(double, 512, , , fma_pack_left)
{
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t depth = positions[2].width;
        const size_t lda = axes[0].length;


        const size_t pitch = (depth + 1) & ~(size_t)1;
        if (positions[0].width == 0 || pitch * bytes > external_mem->size / positions[0].width) {
                return;
        }

        for (size_t i = 0; i < positions[0].width; ++i) {
                const unsigned char *line = src + i * bytes;
                unsigned char *packed = dst + i * pitch * bytes;
                for (size_t k = 0; k < depth; k += 2) {
                        const double *first = (const double *)(line + k * lda * bytes);
                        __m512d x0 = _mm512_loadu_pd(first);
                        __m512d x1 = _mm512_loadu_pd(first + 8);
                        __m512d x2 = _mm512_setzero_pd();
                        __m512d x3 = _mm512_setzero_pd();
                        if (k + 1 < depth) {
                                const double *second = (const double *)(line + (k + 1) * lda * bytes);
                                x2 = _mm512_loadu_pd(second);
                                x3 = _mm512_loadu_pd(second + 8);
                        }

                        double *out = (double *)(packed + k * bytes);
                        _mm512_storeu_pd(out, _mm512_shuffle_f64x2(x0, x2, _MM_SHUFFLE(1, 0, 1, 0)));
                        _mm512_storeu_pd(out + 8, _mm512_shuffle_f64x2(x0, x2, _MM_SHUFFLE(3, 2, 3, 2)));
                        _mm512_storeu_pd(out + 16, _mm512_shuffle_f64x2(x1, x3, _MM_SHUFFLE(1, 0, 1, 0)));
                        _mm512_storeu_pd(out + 24, _mm512_shuffle_f64x2(x1, x3, _MM_SHUFFLE(3, 2, 3, 2)));
                }
        }
}

NFN_IO_PROC_DECL_STD(double, sse, , , fma_pack_right)
{
        (void)axes;
        (void)auxiliary;
        memcpy(destination, (const void *)(uintptr_t)external_mem->address,
               positions[2].width * sizeof(MAT_KERNEL(double)));
}

NFN_IO_PROC_DECL_STD(double, avx, , , fma_pack_right)
{
        (void)axes;
        (void)auxiliary;
        memcpy(destination, (const void *)(uintptr_t)external_mem->address,
               positions[2].width * sizeof(MAT_KERNEL(double)));
}

NFN_IO_PROC_DECL_STD(double, 512, , , fma_pack_right)
{
        (void)axes;
        (void)auxiliary;
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t depth = positions[2].width;

        const size_t pitch = (depth + 1) & ~(size_t)1;
        if (pitch * bytes > external_mem->size) {
                return;
        }

        for (size_t k = 0; k < depth; k += 2) {
                const double *first = (const double *)(src + k * bytes);
                __m512d x0 = _mm512_loadu_pd(first);
                __m512d x1 = _mm512_loadu_pd(first + 8);
                __m512d x2 = _mm512_setzero_pd();
                __m512d x3 = _mm512_setzero_pd();
                if (k + 1 < depth) {
                        const double *second = (const double *)(src + (k + 1) * bytes);
                        x2 = _mm512_loadu_pd(second);
                        x3 = _mm512_loadu_pd(second + 8);
                }

                double *out = (double *)(dst + k * bytes);
                _mm512_storeu_pd(out, _mm512_shuffle_f64x2(x0, x2, _MM_SHUFFLE(1, 0, 1, 0)));
                _mm512_storeu_pd(out + 8, _mm512_shuffle_f64x2(x0, x2, _MM_SHUFFLE(3, 2, 3, 2)));
                _mm512_storeu_pd(out + 16, _mm512_shuffle_f64x2(x1, x3, _MM_SHUFFLE(1, 0, 1, 0)));
                _mm512_storeu_pd(out + 24, _mm512_shuffle_f64x2(x1, x3, _MM_SHUFFLE(3, 2, 3, 2)));
        }
}

/* C = A * B. Initialize the entire strip on its first fetch only.
 * Tile offsets and final write-back belong to the strip owner.
 */
NFN_IO_PROC_DECL(fma_pack_ans)
{
        (void)positions;
        (void)axes;
        (void)auxiliary;
        memset(destination, 0, external_mem->size);
}

#endif
