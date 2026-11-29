#include "nfn_target.h"

/* clang-format off */

#if NFN_IS_ARCH(NFN_ARCH_X86_64)
#include "nfn_intrinsic.h"
#include "NitloadFrameWork.h"
static SIMDID global_simdid = { 0 };

#include "nfn_intrinsic.context.x86.h"

#include <immintrin.h>
#include <string.h>
#if defined(_MSC_VER)
#include <intrin.h>
#else
#include <cpuid.h>
#endif

static void get_cpuid(int leaf, int subleaf, int *eax, int *ebx, int *ecx, int *edx)
{
#if defined(_MSC_VER)
        int regs[4];
        __cpuidex(regs, leaf, subleaf);
        *eax = regs[0];
        *ebx = regs[1];
        *ecx = regs[2];
        *edx = regs[3];
#else
        unsigned int a, b, c, d;
        __cpuid_count((unsigned int)leaf, (unsigned int)subleaf, a, b, c, d);
        *eax = (int)a;
        *ebx = (int)b;
        *ecx = (int)c;
        *edx = (int)d;
#endif
}

/* XCR0 is per logical processor. Reading it after thread affinity is applied
 * verifies that the OS saves/restores the register state needed by this core. */
static unsigned long long read_xcr0(void)
{
#if defined(_MSC_VER)
        return _xgetbv(0);
#else
        return __builtin_ia32_xgetbv(0);
#endif
}

#define XCR0_XMM (1ull << 1)
#define XCR0_YMM (1ull << 2)
#define XCR0_OPMASK (1ull << 5)
#define XCR0_ZMM_HI256 (1ull << 6)
#define XCR0_HI16_ZMM (1ull << 7)
#define XCR0_AVX_STATE (XCR0_XMM | XCR0_YMM)
#define XCR0_AVX512_STATE \
        (XCR0_AVX_STATE | XCR0_OPMASK | XCR0_ZMM_HI256 | XCR0_HI16_ZMM)

NFN_API SIMDID NFN_DECL nfn_get_simd_level_local(void)
{
        SIMDID simdid = { 0 };

        int eax = 0;
        int ebx = 0;
        int ecx = 0;
        int edx = 0;
        simdid.x86.root_isa = SIMDID_ROOT_X86_64;
        simdid.x86.format_major = SIMDID_FORMAT_MAJOR;

        get_cpuid(0, 0, &eax, &ebx, &ecx, &edx);
        const int max_basic_leaf = eax;

        char vendor[13];
        memcpy(vendor + 0, &ebx, 4);
        memcpy(vendor + 4, &edx, 4);
        memcpy(vendor + 8, &ecx, 4);
        vendor[12] = '\0';

        const int is_intel = (strcmp(vendor, "GenuineIntel") == 0);
        const int is_amd = (strcmp(vendor, "AuthenticAMD") == 0);
        const int is_hygon = (strcmp(vendor, "HygonGenuine") == 0);
        const int is_centaur = (strcmp(vendor, "CentaurHauls") == 0);
        const int is_zhaoxin = (strcmp(vendor, "  Shanghai  ") == 0);
        const int is_via = is_centaur || is_zhaoxin;

        if (is_intel) {
                simdid.x86.vendor_id = SIMDID_X86_MANU_INTEL;
        } else if (is_amd) {
                simdid.x86.vendor_id = SIMDID_X86_MANU_AMD;
        } else if (is_hygon) {
                simdid.x86.vendor_id = SIMDID_X86_MANU_HYGON;
        } else if (is_via) {
                simdid.x86.vendor_id = SIMDID_X86_MANU_VIA;
        }
        if (max_basic_leaf < 1) return simdid;
        get_cpuid(1, 0, &eax, &ebx, &ecx, &edx);
        const unsigned sse_edx = (1u << 25) | (1u << 26);
        const unsigned sse_ecx = 1u | (1u << 9) | (1u << 19) | (1u << 20);
        const int has_sse = (edx & sse_edx) == sse_edx && (ecx & sse_ecx) == sse_ecx;
        const unsigned avx_os = (1u << 27) | (1u << 28);
        const uint64_t xcr0 = (ecx & avx_os) == avx_os ? read_xcr0() : 0;
        if ((xcr0 & XCR0_AVX_STATE) == XCR0_AVX_STATE) {
                simdid.x86.avx2 = SIMDID_X86_AVX;
                if (ecx & (1u << 12)) simdid.x86.avx2 |= SIMDID_X86_AVX_FMA;
                if (ecx & (1u << 29)) simdid.x86.avx2 |= SIMDID_X86_AVX_F16C;
        }
        if (simdid.x86.avx2 && max_basic_leaf >= 7) {
                get_cpuid(7, 0, &eax, &ebx, &ecx, &edx);
                const unsigned max_subleaf = (unsigned)eax;
                if (ebx & (1u << 5)) simdid.x86.avx2 |= SIMDID_X86_AVX2;
                if ((xcr0 & XCR0_AVX512_STATE) == XCR0_AVX512_STATE) {
                        const unsigned base = (1u << 16) | (1u << 17) | (1u << 28) | (1u << 30) | (1u << 31);
                        if ((ebx & base) == base) {
                                simdid.x86.avx512 = SIMDID_X86_AVX512_BASE;
                                if (ecx & (1u << 11)) simdid.x86.avx512 |= SIMDID_X86_AVX512_VNNI;
                        }
                        if (max_basic_leaf >= 0x24 && max_subleaf >= 1) {
                                get_cpuid(7, 1, &eax, &ebx, &ecx, &edx);
                                if (edx & (1u << 19)) {
                                        get_cpuid(0x24, 0, &eax, &ebx, &ecx, &edx);
                                        const unsigned version = (unsigned)ebx & 0xffu;
                                        if (version >= 1) simdid.x86.avx10 = SIMDID_X86_AVX10_V1;
                                        if (version >= 2) simdid.x86.avx10 |= SIMDID_X86_AVX10_V2;
                                        if (version && (unsigned)eax >= 1) {
                                                get_cpuid(0x24, 1, &eax, &ebx, &ecx, &edx);
                                                if (ecx & (1u << 2)) simdid.x86.avx10 |= SIMDID_X86_AVX10_VNNI_INT;
                                        }
                                }
                        }
                }
        }
        simdid.x86.level = simdid_x86_level(simdid.x86, has_sse);
        return simdid;
}

NFN_API SIMDID NFN_DECL nfn_get_simd_level_global(void)
{
        if (global_simdid.mask) {
                return global_simdid;
        }

        global_simdid = nfn_get_simd_level_local();
        return global_simdid;
}



#endif
