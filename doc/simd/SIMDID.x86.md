# SIMDID — Common Format and x86-64 Profile

**Status:** Public v1 Draft  
**Format Major:** 1  
**Representation:** Unsigned 64-bit integer  
**Project:** nFramework

---

## 1. Purpose and Scope

SIMDID is a compact capability descriptor used by nFramework to describe the instruction capabilities available within a processor execution scope.

It is intended for:

- SIMD capability detection.
- Worker execution-domain classification.
- Kernel requirement matching.
- Capability intersection across processors.
- Runtime dispatch and native kernel selection.

SIMDID describes usable instruction capabilities, including relevant operating-system support.

SIMDID does not describe:

- A specific CPU model.
- A complete microarchitecture identity.
- A performance ranking.
- A memory or matrix packing layout.
- A native function-table ABI.

Performance characteristics and scheduling policies are separate concerns.

This document defines the common format and the x86-64 profile. Other architecture profiles may define their own interpretation of the architecture-specific payload.

## 2. Common Binary Format

SIMDID currently uses an unsigned 64-bit representation.

Bit 0 is the least significant bit (LSB).

Byte `i` is extracted using:

```c
byte_i = (value >> (8 * i)) & 0xFF;
```

When serialized, byte 0 is written first.

### 2.1 Common Header

| Byte | Bits | Field | Definition |
|---:|---:|---|---|
| 0 | 7:0 | RootISA | Root instruction-set architecture |
| 1 | 15:8 | VendorID | Architecture-specific vendor identifier |
| 2 | 23:16 | FormatMajor | SIMDID format major version |
| 3–7 | 63:24 | Profile | Architecture-specific capability payload |

### 2.2 RootISA

Current architecture identifiers:

| Value | Architecture |
|---:|---|
| 0 | Unknown |
| 1 | x86-64 |
| 2 | AArch64 |
| 3 | PPC64LE |
| 4 | RISC-V 64-bit |
| 5 | LoongArch |
| 6 | s390x (IBM z/Architecture) |

Other values are currently unassigned.

An assigned RootISA value does not imply that its architecture profile has already been implemented or specified.

### 2.3 VendorID

VendorID is interpreted within the selected RootISA.

- `0`: Unknown, mixed, or unspecified vendor.
- Other values: Architecture-specific vendor identifiers.

VendorID is descriptive metadata. It is not, by itself, an instruction requirement.

### 2.4 FormatMajor

The current format uses:

```text
FormatMajor = 1
```

Zero does not represent v1.

Consumers must validate FormatMajor and RootISA before interpreting the architecture-specific payload.

## 3. Versioning and Compatibility Policy

SIMDID is a versioned capability encoding, not a permanently frozen binary layout.

The purpose of FormatMajor is to distinguish incompatible interpretations.

Within the same major version, existing field semantics should remain stable where practical.

However, nFramework may revise the format when required by:

- New instruction-set architectures.
- Significant ISA evolution.
- New hardware execution models.
- Changes in operating-system execution requirements.
- Fundamental limitations or mistakes discovered in the existing encoding.

A major revision may reorganize fields, redefine capability groups, or replace the existing representation. It may also require corresponding API or ABI changes.

No binary compatibility is implied between different major versions.

Consumers must not:

- Interpret an unknown major version using an older decoder.
- Assume that an older SIMDID can be converted into a newer one without an explicit conversion rule.
- Persist or exchange raw SIMDID values as a permanently stable hardware identifier.

### 3.1 Reserved Bits

Writers must clear bits that are unassigned in the format they emit.

Reserved bits must not be used for private application metadata.

Within a major version, new independent capability flags may be assigned to available reserved positions where practical.

If an existing field must be moved or fundamentally reinterpreted, a new major version should be introduced.

Readers may ignore unknown advertised optional flags when evaluating known requirements. However, an unknown required feature must never be treated as satisfied.

An unknown format, unsupported profile, or all-zero SIMDID cannot authorize execution of a native kernel.

## 4. Execution Scope and Capability Detection

SIMDID describes capabilities available within an execution scope, not merely capabilities advertised by a processor.

Detection must account for:

- Hardware instruction support.
- Operating-system support for the corresponding register state.
- Applicable execution permissions.
- Processor affinity and migration constraints.

The detection scope must match the execution scope.

If a Worker is pinned to a particular processor, its SIMDID should describe that processor's usable capabilities.

If a Worker may execute on multiple processors, its advertised capabilities must be restricted to capabilities common to all processors in its allowed execution set.

For heterogeneous processors, do not advertise the maximum capability of the entire machine as the capability of every Worker.

A kernel declares its minimum instruction requirements. The Runtime selects it only when all requirements are satisfied.

## 5. x86-64 Profile

This profile applies when:

```text
FormatMajor = 1
RootISA     = 1
```

VendorID assignments:

| Value | Vendor |
|---:|---|
| 0 | Unknown / Mixed |
| 1 | Intel |
| 2 | AMD |
| 3 | VIA / Zhaoxin |
| 4 | Hygon |
| 5–255 | Unassigned |

The x86-64 profile uses one byte for each capability family, with X86Level as a separate ordinal field.

Bit numbers in the following tables are relative to their respective bytes.

### 5.1 X86Level — Byte 3

X86Level is an ordinal dispatch classification.

| Value | Level |
|---:|---|
| 0 | NONE |
| 1 | SSE through SSE4.2 |
| 2 | AVX2 |
| 3 | AVX512 |
| 4 | AVX10 |
| 5–255 | Unassigned |

X86Level indicates the highest recognized primary capability tier.

It is a dispatch index, not a complete description of optional instruction support.

Optional features must still be checked through their corresponding capability bytes.

### 5.2 AVX Family — Byte 4

| Bit | Feature |
|---:|---|
| 0 | AVX |
| 1 | AVX2 |
| 2 | FMA |
| 3 | F16C |
| 4–7 | Unassigned |

AVX2, FMA and F16C require usable AVX support and their respective hardware features.

AVX without AVX2 is representable.

The field is an AVX-family capability set, not an assertion that every AVX2-related feature is present.

### 5.3 AVX512 — Byte 5

| Bit | Feature |
|---:|---|
| 0 | AVX512.BASE |
| 1 | AVX512.VNNI |
| 2–7 | Unassigned |

AVX512.BASE represents the complete baseline bundle:

- AVX512F
- AVX512CD
- AVX512VL
- AVX512DQ
- AVX512BW

All five subsets must be usable before BASE is advertised.

AVX512.VNNI requires AVX512.BASE and the corresponding VNNI feature.

BASE does not imply a native-width 512-bit execution unit.

Dual-pumping, execution-port configuration, and P/E core classification are performance and scheduling information, not instruction capability bits.

### 5.4 AVX10 — Byte 6

| Bit | Feature |
|---:|---|
| 0 | AVX10.V1 |
| 1 | AVX10.V2 |
| 2–3 | Unassigned |
| 4 | AVX10.VNNI_INT |
| 5–7 | Unassigned |

AVX10 version flags are cumulative:

- Version 1 sets V1: `0x01`.
- Version 2 or later sets V1 and V2: `0x03`.

AVX10.VNNI_INT is represented independently and may be set when V1 is usable and the corresponding feature is detected.

Without usable V1, the AVX10 byte must be zero.

Do not copy the raw CPUID version number directly into this field.

Do not predict future version bits or silently round an unsupported kernel requirement down to an older version.

### 5.5 AMX — Byte 7

All eight bits are currently unassigned and reserved exclusively for future AMX capability definitions.

For v1:

```text
AMX = 0x00
```

No AMX instruction may be authorized by this profile.

Any future AMX extension must account for tile state, operating-system support, and execution-thread permissions.

## 6. x86-64 Detection Rules

### 6.1 AVX State

Check OSXSAVE before executing XGETBV.

AVX-family execution requires XCR0 bits:

- Bit 1: XMM state.
- Bit 2: YMM state.

AVX512 and AVX10 additionally require:

- Bit 5: Opmask state.
- Bit 6: Upper ZMM state.
- Bit 7: High ZMM registers.

Hardware support without the corresponding operating-system state support must not be advertised as usable capability.

### 6.2 AVX512 Detection

AVX512.BASE is advertised only when all five baseline subsets are available.

AVX512.VNNI is advertised only when BASE and VNNI are both usable.

Do not infer native-width execution from BASE.

### 6.3 AVX10 Detection

AVX10 detection requires:

1. CPUID leaf and subleaf availability.
2. The convergence flag at `CPUID.7.1:EDX[19]`.
3. The AVX10 version at `CPUID.24H.0:EBX[7:0]`.

Translate usable versions into cumulative flags.

For AVX10.VNNI_INT, query `CPUID.24H.1:ECX[2]` when the subleaf is available.

Do not interpret `CPUID.24H.0:EBX[18:16]` as vector-width bits.

## 7. Capability Matching

Capability matching must be performed using architecture-specific and family-specific rules.

For an individual feature byte:

```c
(available & required) == required
```

Examples:

| Kernel requirement | Required mask |
|---|---:|
| AVX | `0x01` |
| AVX + AVX2 | `0x03` |
| AVX + AVX2 + FMA | `0x07` |
| AVX512.BASE + VNNI | `0x03` |
| AVX10.V2 | `0x03` |
| AVX10.V1 + VNNI_INT | `0x11` |

A host advertising AVX2 without FMA (`0x03`) cannot execute an AVX2+FMA kernel (`0x07`).

A host advertising AVX10.V1 with VNNI_INT (`0x11`) cannot execute a V2 kernel (`0x03`), despite the larger numeric value.

AVX512.VNNI and AVX10.VNNI_INT are independent features. Do not infer one from the other.

X86Level may be used for coarse dispatch filtering, but it cannot replace feature requirement checks.

Whole-word numeric comparisons and whole-word bitwise inclusion tests are invalid.

## 8. Capability Intersection

When deriving a common capability descriptor from multiple processors:

1. Require identical FormatMajor values.
2. Require identical RootISA values.
3. Retain VendorID only if all descriptors agree; otherwise use zero.
4. Intersect each known capability family independently.
5. Recompute X86Level from the resulting shared capabilities.

For each feature family:

```c
common = capability_a & capability_b;
```

AVX10 cumulative flags are intersected using the same byte-local operation.

For example:

```text
0x11 & 0x03 = 0x01
```

The common capability is AVX10.V1 only.

Do not perform a whole-word AND operation on SIMDID.

The SSE baseline is considered common only when both input descriptors establish the known SSE baseline.

## 9. Native Representation and Serialization

For C and C++ implementations, use explicitly named unsigned byte fields for architecture-specific capability access.

Do not rely on compiler-specific bit-field allocation order.

When accessing a union representation, access the actual union object rather than casting unrelated storage to a union pointer.

The serialized representation writes byte 0 first.

On big-endian hosts, decode the serialized bytes explicitly before interpreting the numeric word.

Example:

```c
static inline int supports_avx2_fma(SIMDID host)
{
    const uint8_t required =
        SIMDID_X86_AVX |
        SIMDID_X86_AVX2 |
        SIMDID_X86_AVX_FMA;

    if (host.x86.format_major != SIMDID_FORMAT_MAJOR ||
        host.x86.root_isa != SIMDID_ROOT_X86_64)
    {
        return 0;
    }

    return (host.x86.avx_family & required) == required;
}
```

## 10. Encoding Examples

Bytes are shown in serialization order, byte 0 first.

| Capability | Serialized bytes | Unsigned value |
|---|---|---|
| AVX2 without FMA | `01 00 01 02 03 00 00 00` | `0x0000000302010001` |
| AVX2 + FMA, AVX512 BASE + VNNI, AVX10 V2 + VNNI_INT | `01 00 01 04 07 03 13 00` | `0x0013030704010001` |

## 11. Architecture Profile Extensions

Each RootISA defines its own interpretation of the architecture-specific payload.

An architecture profile may use different capability groups, detection mechanisms, and feature relationships.

The x86-64 profile must not be treated as a universal model for other architectures.

Future profiles should define:

- Their capability fields.
- Their detection and operating-system requirements.
- Their feature matching rules.
- Their capability intersection rules.
- Their reserved and extension fields.

A RootISA assignment alone does not authorize interpretation of an undefined profile.

---
