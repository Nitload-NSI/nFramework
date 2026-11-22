#ifndef NFN_INTRINSIC_CONTEXT_BASE
#define NFN_INTRINSIC_CONTEXT_BASE

#define SIMDID_FORMAT_MAJOR 1u
#define SIMDID_ROOT_UNKNOWN 0x0 // cannot find root isa, error branch
#define SIMDID_ROOT_X86_64 0x1 // support
#define SIMDID_ROOT_AARCH64 0x2 // schedualed
#define SIMDID_ROOT_PPC64LE 0x3 // willing, but no plan yet
#define SIMDID_ROOT_RISCV64 0x4 // willing, but no plan yet
#define SIMDID_ROOT_LOONGARCH 0x5 // willing, but no plan yet

#define SIMDID_MANU_UNKNOWN 0u
#define SIMDID_MANU_INTEL 1u
#define SIMDID_MANU_AMD 2u
#define SIMDID_MANU_VIA 3u
#define SIMDID_MANU_HYGON 4u

#define SIMDID_MAIN_LVL_NONE 0u
#define SIMDID_MAIN_LVL_SSE 1u
#define SIMDID_MAIN_LVL_AVX2 2u
#define SIMDID_MAIN_LVL_AVX512 3u
#define SIMDID_MAIN_LVL_AVX10 4u

#define SIMDID_AVX 0x01u
#define SIMDID_AVX2 0x02u
#define SIMDID_AVX_FMA 0x04u
#define SIMDID_AVX_F16C 0x08u
#define SIMDID_AVX512_BASE 0x01u
#define SIMDID_AVX512_VNNI 0x02u
#define SIMDID_AVX10_V1 0x01u
#define SIMDID_AVX10_V2 0x02u
#define SIMDID_AVX10_VNNI_INT 0x10u

#endif