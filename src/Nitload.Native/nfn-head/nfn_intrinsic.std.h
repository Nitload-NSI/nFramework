#ifndef NFN_INTRINSIC_CALLCONV_STD
#define NFN_INTRINSIC_CALLCONV_STD

#include "nfn_internal.h"
#include "nfn_intrinsic.matkernel.h"
#include "nfn_intrinsic.h"

#ifndef static_assert
#define static_assert _Static_assert
#endif

#define NFN_STD_TARGET_ATTR(T_arch, T_feature) NFN_STD_TARGET_ATTR_IMPL(T_arch, T_feature)

#pragma region mk_proc attributes
#define MK_PROC_NAME_STD(T_type, T_arch, T_feature, T_op) \
        T_type##_multi_kernel_proc_##T_op##_##T_arch##_##T_feature
#define GET_MK_PROC_STD(T_type, T_arch, T_feature, T_op) \
        ((UNI_MK_PROC)MK_PROC_NAME_STD(T_type, T_arch, T_feature, T_op))
#define NFN_MK_PROC_DECL(P_name)                                                        \
        INTERNAL void NFN_DECL P_name(void **buffer, uint32_t *axis_width, uint32_t *axis_batch, \
                                      __m256 *scalar_pack)
#define NFN_MK_PROC_DECL_STD(T_type, T_arch, T_feature, T_op)                                    \
        INTERNAL NOINLINE NFN_STD_TARGET_ATTR(T_arch, T_feature) void NFN_DECL MK_PROC_NAME_STD( \
                T_type, T_arch, T_feature, T_op)(void **buffer, uint32_t *axis_width,             \
                                                 uint32_t *axis_batch, __m256 *scalar_pack)
#pragma endregion

#pragma region sk_proc attributes
#define SK_PROC_NAME_STD(T_type, T_arch, T_feature, T_op) \
        T_type##_single_kernel_proc_##T_op##_##T_arch##_##T_feature
#define GET_SK_PROC_STD(T_type, T_arch, T_feature, T_op) \
        ((UNI_SK_PROC)SK_PROC_NAME_STD(T_type, T_arch, T_feature, T_op))
#define NFN_SK_PROC_DECL_STD(T_type, T_arch, T_feature, T_op)                                    \
        INTERNAL NOINLINE NFN_STD_TARGET_ATTR(T_arch, T_feature) void NFN_DECL SK_PROC_NAME_STD( \
                T_type, T_arch, T_feature,                                                       \
                T_op)(MAT_KERNEL(T_type) const *left, MAT_KERNEL(T_type) const *right,           \
                      MAT_KERNEL(T_type) *restrict ans, uint64_t                scalar)
#pragma endregion

#pragma region mk_cache_io_proc attributes

#define IO_PROC_NAME_STD(T_type, T_arch, T_feature, T_op) \
        T_type##_multi_kernel_cache_io_proc_##T_op##_##T_arch##_##T_feature
#define GET_IO_PROC_STD(T_type, T_arch, T_feature, T_op) \
        ((UNI_IO_PROC)IO_PROC_NAME_STD(T_type, T_arch, T_feature, T_op))
#define NFN_IO_PROC_DECL(P_name)                                              \
        INTERNAL NOINLINE void NFN_DECL P_name(nfn_L4_address_source   *external_mem, \
                                               void                    *destination,  \
                                               matrix_rectangle_stride *rectangle_range)
#define NFN_IO_PROC_DECL_STD(T_type, T_arch, T_feature, T_op)                                    \
        INTERNAL NOINLINE NFN_STD_TARGET_ATTR(T_arch, T_feature) void NFN_DECL IO_PROC_NAME_STD( \
                T_type, T_arch, T_feature, T_op)(nfn_L4_address_source * external_mem,           \
                                                 void                    *destination,           \
                                                 matrix_rectangle_stride *rectangle_range)

#pragma endregion

#define _NFN_STD__PROBE_0 0
#define _NFN_STD__PROBE_1 1
#define NFN_STD__PROBE_PRINT(x) _NFN_STD__PROBE_##x
#define NFN_STD__PROBE(x) NFN_STD__PROBE_PRINT(x)

#pragma region param styles

#define _NFN_MATPROC_LEFT_RIGHT_ANS 1
#define _NFN_MATPROC_RIGHT_ANS 1
#define _NFN_MATPROC_LEFT_RIGHT_ANS_SCALAR 1
#define _NFN_MATPROC_RIGHT_ANS_SCALAR 1
#define _NFN_MATPROC_ANS_SCALAR 1

#define _NFN_MK_EXPAND_BUFFER_PTR(access, name, i) \
        NFN_MAT_KERNEL_LOCAL access *name = (NFN_MAT_KERNEL_LOCAL const *)buffer[i];

#define _NFN_MK_EXPAND_RIGHT_ANS(T)                                                   \
        NFN_MAT_KERNEL_LOCAL const *right  = (NFN_MAT_KERNEL_LOCAL const *)buffer[1]; \
        NFN_MAT_KERNEL_LOCAL *restrict ans = (NFN_MAT_KERNEL_LOCAL *)buffer[3];

#define _NFN_MK_EXPAND_LEFT_RIGHT_ANS(T)                                              \
        NFN_MAT_KERNEL_LOCAL const *left   = (NFN_MAT_KERNEL_LOCAL const *)buffer[0]; \
        NFN_MAT_KERNEL_LOCAL const *right  = (NFN_MAT_KERNEL_LOCAL const *)buffer[1]; \
        NFN_MAT_KERNEL_LOCAL *restrict ans = (NFN_MAT_KERNEL_LOCAL *)buffer[3];

#define _NFN_MK_EXPAND_RIGHT_ANS_SCALAR(T)                                            \
        NFN_MAT_KERNEL_LOCAL const *right  = (NFN_MAT_KERNEL_LOCAL const *)buffer[1]; \
        NFN_MAT_KERNEL_LOCAL *restrict ans = (NFN_MAT_KERNEL_LOCAL *)buffer[3];       \
        T *scalar                          = (T *)scalar_pack;

#define _NFN_MK_EXPAND_LEFT_RIGHT_ANS_SCALAR(T)                                       \
        NFN_MAT_KERNEL_LOCAL const *left   = (NFN_MAT_KERNEL_LOCAL const *)buffer[0]; \
        NFN_MAT_KERNEL_LOCAL const *right  = (NFN_MAT_KERNEL_LOCAL const *)buffer[1]; \
        NFN_MAT_KERNEL_LOCAL *restrict ans = (NFN_MAT_KERNEL_LOCAL *)buffer[3];       \
        T *scalar                          = (T *)scalar_pack;

#define _NFN_MK_EXPAND_ANS_SCALAR(T)                                            \
        NFN_MAT_KERNEL_LOCAL *restrict ans = (NFN_MAT_KERNEL_LOCAL *)buffer[3]; \
        T *scalar                          = (T *)scalar_pack;

#define _NFN_PARAM_STYLE(T) _NFN_MATPROC_##T
#define _NFN_MK_EXPAND_PARAM(style, T) _NFN_MK_EXPAND_##style(T)

#pragma endregion

#define __mk_param_std(param, T)                                \
        typedef MAT_KERNEL(T) NFN_MAT_KERNEL_LOCAL;             \
        _NFN_MK_EXPAND_PARAM(param, T)

#define __sk_param_std(T)                           \
        typedef MAT_KERNEL(T) NFN_MAT_KERNEL_LOCAL; \
        (void)scalar
#endif // !NFN_INTRINSIC_PARAM_EXPAND
