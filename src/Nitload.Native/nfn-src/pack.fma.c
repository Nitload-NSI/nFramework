#include "nfn_intrinsic.std.h"
#include "nfn_target.h"

#if NFN_IS_ARCH(NFN_ARCH_X86_64)

#include "nfn_intrinsic.context.x86.h"
#include <string.h>

/*
 * Packing plan for C(M,N) = A(M,K) * B(K,N). All offsets and strides
 * below are in 4x4 kernels, before any SIMD-specific interleaving.
 *
 * axis[0] = M (i), column length of A and C
 * axis[1] = N (j), row length of B and C
 * axis[2] = K (k), row length of A and column length of B
 *
 * Operand    (major, minor)   Column-major index   Packing direction
 * Left  A       (0, 2)        i + k * lda          group i at fixed k
 * Right B       (2, 1)        k + j * ldb          group j at fixed k
 * Output C      (0, 1)        i + j * ldc          advance j within a strip
 *
 * lda, ldb and ldc are the respective matrix column strides. Reuse A
 * across N and B across M. Map one C buffer per strip. Select the output
 * tile by its N offset relative to the strip start, using the actual
 * slice offsets since batch widths can differ. Accumulate K contributions
 * into the same tile, then write back the strip once all tiles are complete.
 */

/* external_mem already points at the slice origin. Each k produces one
 * tightly packed line of M kernels (A) or N kernels (B). FP32 groups contain 1, 2 or 4
 * kernels. Missing inputs are zero registers in the same interleave as
 * full groups. Each output vector holds one column per 128-bit lane,
 * in kernel order. Round each line independently.
 */
NFN_IO_PROC_DECL_STD(float, sse, , fma_pack_left)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t m = rectangle_range->column_length;
        const size_t lda = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->row_length; ++k) {
                const unsigned char *line = src + k * lda * bytes;
                unsigned char *packed = dst + k * m * bytes;
                memcpy(packed, line, m * bytes);
        }
}

NFN_IO_PROC_DECL_STD(float, avx, , fma_pack_left)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t m = rectangle_range->column_length;
        const size_t lda = rectangle_range->source_stride;

        const size_t pitch = (m + 1) & ~(size_t)1;
        if (rectangle_range->row_length == 0 || pitch * bytes > external_mem->size / rectangle_range->row_length) {
                return;
        }

        for (size_t k = 0; k < rectangle_range->row_length; ++k) {
                const unsigned char *line = src + k * lda * bytes;
                unsigned char *packed = dst + k * pitch * bytes;
                size_t i = 0;
                for (; i + 2 <= m; i += 2) {
                        unsigned char *out = packed + i * bytes;
                        __m256 x00 = _mm256_loadu_ps((const float *)(line + i * bytes));
                        __m256 x01 = _mm256_loadu_ps((const float *)(line + i * bytes) + 8);
                        __m256 x10 = _mm256_loadu_ps((const float *)(line + (i + 1) * bytes));
                        __m256 x11 = _mm256_loadu_ps((const float *)(line + (i + 1) * bytes) + 8);

                        __m256 y0 = _mm256_permute2f128_ps(x00, x10, 0x20);
                        __m256 y1 = _mm256_permute2f128_ps(x00, x10, 0x31);
                        __m256 y2 = _mm256_permute2f128_ps(x01, x11, 0x20);
                        __m256 y3 = _mm256_permute2f128_ps(x01, x11, 0x31);

                        _mm256_storeu_ps((float *)out, y0);
                        _mm256_storeu_ps((float *)out + 8, y1);
                        _mm256_storeu_ps((float *)out + 16, y2);
                        _mm256_storeu_ps((float *)out + 24, y3);
                }
                if (i < m) {
                        unsigned char *out = packed + i * bytes;
                        __m256 x00 = _mm256_loadu_ps((const float *)(line + i * bytes));
                        __m256 x01 = _mm256_loadu_ps((const float *)(line + i * bytes) + 8);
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

NFN_IO_PROC_DECL_STD(float, 512, , fma_pack_left)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t m = rectangle_range->column_length;
        const size_t lda = rectangle_range->source_stride;

        const size_t pitch = (m + 3) & ~(size_t)3;
        if (rectangle_range->row_length == 0 || pitch * bytes > external_mem->size / rectangle_range->row_length) {
                return;
        }

        for (size_t k = 0; k < rectangle_range->row_length; ++k) {
                const unsigned char *line = src + k * lda * bytes;
                unsigned char *packed = dst + k * pitch * bytes;
                size_t i = 0;
                for (; i + 4 <= m; i += 4) {
                        unsigned char *out = packed + i * bytes;
                        __m512 x0 = _mm512_loadu_ps((const float *)(line + i * bytes));
                        __m512 x1 = _mm512_loadu_ps((const float *)(line + (i + 1) * bytes));
                        __m512 x2 = _mm512_loadu_ps((const float *)(line + (i + 2) * bytes));
                        __m512 x3 = _mm512_loadu_ps((const float *)(line + (i + 3) * bytes));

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
                if (i < m) {
                        unsigned char *out = packed + i * bytes;
                        __m512 x0 = _mm512_loadu_ps((const float *)(line + i * bytes));
                        __m512 x1 = i + 1 < m ?
                                _mm512_loadu_ps((const float *)(line + (i + 1) * bytes)) : _mm512_setzero_ps();
                        __m512 x2 = i + 2 < m ?
                                _mm512_loadu_ps((const float *)(line + (i + 2) * bytes)) : _mm512_setzero_ps();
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

NFN_IO_PROC_DECL_STD(float, sse, , fma_pack_right)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t n = rectangle_range->row_length;
        const size_t ldb = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->column_length; ++k) {
                const unsigned char *line = src + k * bytes;
                unsigned char *packed = dst + k * n * bytes;
                for (size_t j = 0; j < n; ++j) {
                        memcpy(packed + j * bytes, line + j * ldb * bytes, bytes);
                }
        }
}

NFN_IO_PROC_DECL_STD(float, avx, , fma_pack_right)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t n = rectangle_range->row_length;
        const size_t ldb = rectangle_range->source_stride;

        const size_t pitch = (n + 1) & ~(size_t)1;
        if (rectangle_range->column_length == 0 || pitch * bytes > external_mem->size / rectangle_range->column_length) {
                return;
        }

        for (size_t k = 0; k < rectangle_range->column_length; ++k) {
                const unsigned char *line = src + k * bytes;
                unsigned char *packed = dst + k * pitch * bytes;
                size_t j = 0;
                for (; j + 2 <= n; j += 2) {
                        unsigned char *out = packed + j * bytes;
                        __m256 x00 = _mm256_loadu_ps((const float *)(line + j * ldb * bytes));
                        __m256 x01 = _mm256_loadu_ps((const float *)(line + j * ldb * bytes) + 8);
                        __m256 x10 = _mm256_loadu_ps((const float *)(line + (j + 1) * ldb * bytes));
                        __m256 x11 = _mm256_loadu_ps((const float *)(line + (j + 1) * ldb * bytes) + 8);

                        __m256 y0 = _mm256_permute2f128_ps(x00, x10, 0x20);
                        __m256 y1 = _mm256_permute2f128_ps(x00, x10, 0x31);
                        __m256 y2 = _mm256_permute2f128_ps(x01, x11, 0x20);
                        __m256 y3 = _mm256_permute2f128_ps(x01, x11, 0x31);

                        _mm256_storeu_ps((float *)out, y0);
                        _mm256_storeu_ps((float *)out + 8, y1);
                        _mm256_storeu_ps((float *)out + 16, y2);
                        _mm256_storeu_ps((float *)out + 24, y3);
                }
                if (j < n) {
                        unsigned char *out = packed + j * bytes;
                        __m256 x00 = _mm256_loadu_ps((const float *)(line + j * ldb * bytes));
                        __m256 x01 = _mm256_loadu_ps((const float *)(line + j * ldb * bytes) + 8);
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

NFN_IO_PROC_DECL_STD(float, 512, , fma_pack_right)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(float));
        const size_t n = rectangle_range->row_length;
        const size_t ldb = rectangle_range->source_stride;

        const size_t pitch = (n + 3) & ~(size_t)3;
        if (rectangle_range->column_length == 0 || pitch * bytes > external_mem->size / rectangle_range->column_length) {
                return;
        }

        for (size_t k = 0; k < rectangle_range->column_length; ++k) {
                const unsigned char *line = src + k * bytes;
                unsigned char *packed = dst + k * pitch * bytes;
                size_t j = 0;
                for (; j + 4 <= n; j += 4) {
                        unsigned char *out = packed + j * bytes;
                        __m512 x0 = _mm512_loadu_ps((const float *)(line + j * ldb * bytes));
                        __m512 x1 = _mm512_loadu_ps((const float *)(line + (j + 1) * ldb * bytes));
                        __m512 x2 = _mm512_loadu_ps((const float *)(line + (j + 2) * ldb * bytes));
                        __m512 x3 = _mm512_loadu_ps((const float *)(line + (j + 3) * ldb * bytes));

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
                if (j < n) {
                        unsigned char *out = packed + j * bytes;
                        __m512 x0 = _mm512_loadu_ps((const float *)(line + j * ldb * bytes));
                        __m512 x1 = j + 1 < n ?
                                _mm512_loadu_ps((const float *)(line + (j + 1) * ldb * bytes)) : _mm512_setzero_ps();
                        __m512 x2 = j + 2 < n ?
                                _mm512_loadu_ps((const float *)(line + (j + 2) * ldb * bytes)) : _mm512_setzero_ps();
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

NFN_IO_PROC_DECL_STD(double, sse, , fma_pack_left)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t m = rectangle_range->column_length;
        const size_t lda = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->row_length; ++k) {
                const unsigned char *line = src + k * lda * bytes;
                unsigned char *packed = dst + k * m * bytes;
                memcpy(packed, line, m * bytes);
        }
}

NFN_IO_PROC_DECL_STD(double, avx, , fma_pack_left)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t m = rectangle_range->column_length;
        const size_t lda = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->row_length; ++k) {
                const unsigned char *line = src + k * lda * bytes;
                unsigned char *packed = dst + k * m * bytes;
                for (size_t i = 0; i < m; ++i) {
                        const unsigned char *in = line + i * bytes;
                        unsigned char *out = packed + i * bytes;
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

NFN_IO_PROC_DECL_STD(double, 512, , fma_pack_left)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t m = rectangle_range->column_length;
        const size_t lda = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->row_length; ++k) {
                const unsigned char *line = src + k * lda * bytes;
                unsigned char *packed = dst + k * m * bytes;
                for (size_t i = 0; i < m; ++i) {
                        const unsigned char *in = line + i * bytes;
                        unsigned char *out = packed + i * bytes;
                        __m512d x0 = _mm512_loadu_pd((const double *)in);
                        __m512d x1 = _mm512_loadu_pd((const double *)in + 8);

                        _mm512_storeu_pd((double *)out, x0);
                        _mm512_storeu_pd((double *)out + 8, x1);
                }
        }
}

NFN_IO_PROC_DECL_STD(double, sse, , fma_pack_right)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t n = rectangle_range->row_length;
        const size_t ldb = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->column_length; ++k) {
                const unsigned char *line = src + k * bytes;
                unsigned char *packed = dst + k * n * bytes;
                for (size_t j = 0; j < n; ++j) {
                        memcpy(packed + j * bytes, line + j * ldb * bytes, bytes);
                }
        }
}

NFN_IO_PROC_DECL_STD(double, avx, , fma_pack_right)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t n = rectangle_range->row_length;
        const size_t ldb = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->column_length; ++k) {
                const unsigned char *line = src + k * bytes;
                unsigned char *packed = dst + k * n * bytes;
                for (size_t j = 0; j < n; ++j) {
                        const unsigned char *in = line + j * ldb * bytes;
                        unsigned char *out = packed + j * bytes;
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

NFN_IO_PROC_DECL_STD(double, 512, , fma_pack_right)
{
        const unsigned char *src = (const unsigned char *)(uintptr_t)external_mem->address;
        unsigned char *dst = destination;
        const size_t bytes = sizeof(MAT_KERNEL(double));
        const size_t n = rectangle_range->row_length;
        const size_t ldb = rectangle_range->source_stride;

        for (size_t k = 0; k < rectangle_range->column_length; ++k) {
                const unsigned char *line = src + k * bytes;
                unsigned char *packed = dst + k * n * bytes;
                for (size_t j = 0; j < n; ++j) {
                        const unsigned char *in = line + j * ldb * bytes;
                        unsigned char *out = packed + j * bytes;
                        __m512d x0 = _mm512_loadu_pd((const double *)in);
                        __m512d x1 = _mm512_loadu_pd((const double *)in + 8);

                        _mm512_storeu_pd((double *)out, x0);
                        _mm512_storeu_pd((double *)out + 8, x1);
                }
        }
}

/* C = A * B. Initialize the entire strip on its first fetch only.
 * Tile offsets and final write-back belong to the strip owner.
 */
NFN_IO_PROC_DECL(fma_pack_ans)
{
        (void)rectangle_range;
        memset(destination, 0, external_mem->size);
}

#endif
