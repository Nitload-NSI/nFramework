#ifndef NFN_INTRINSIC_CONTEXT_BASE_H
#define NFN_INTRINSIC_CONTEXT_BASE_H

#define SIMDID_FORMAT_MAJOR 1u

#define SIMDID_ROOT_UNKNOWN 0u // Unrecognized root ISA.
#define SIMDID_ROOT_X86_64 1u // Supported.
#define SIMDID_ROOT_AARCH64 2u // Support planned.
#define SIMDID_ROOT_PPC64LE 3u // Of interest, but not scheduled.
#define SIMDID_ROOT_RISCV64 4u // Of interest, but not scheduled.
#define SIMDID_ROOT_LOONGARCH 5u // Of interest, but not scheduled.
#define SIMDID_ROOT_S390X 6u // Of interest, but not scheduled.

#define SIMDID_MANU_UNKNOWN 0u
#define SIMDID_X86_MANU_INTEL 1u
#define SIMDID_X86_MANU_AMD 2u
#define SIMDID_X86_MANU_VIA 3u
#define SIMDID_X86_MANU_HYGON 4u

#define SIMDID_X86_LEVEL_NONE 0u
#define SIMDID_X86_LEVEL_SSE 1u
#define SIMDID_X86_LEVEL_AVX2 2u
#define SIMDID_X86_LEVEL_AVX512 3u
#define SIMDID_X86_LEVEL_AVX10 4u

#define SIMDID_X86_AVX 0x01u
#define SIMDID_X86_AVX2 0x02u
#define SIMDID_X86_AVX_FMA 0x04u
#define SIMDID_X86_AVX_F16C 0x08u

#define SIMDID_X86_AVX512_BASE 0x01u
#define SIMDID_X86_AVX512_VNNI 0x02u

#define SIMDID_X86_AVX10_V1 0x01u
#define SIMDID_X86_AVX10_V2 0x02u
#define SIMDID_X86_AVX10_VNNI_INT 0x10u

#endif