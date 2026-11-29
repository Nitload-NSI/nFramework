# Introduction to L4

This document describes L4's current interfaces, memory layout, prediction and publication mechanisms, and lifetime rules. Implemented mechanisms and future design directions are listed separately; the presence of a mechanism does not establish end-to-end correctness.

## 1. Purpose and Responsibilities

An `L4` instance is bound to one NUMA node. It owns a NUMA-local arena that contains the payload allocator and the double-buffered Swiss mapping table.

The main responsibilities are:

- **L4** manages local allocation, source mapping, predictor traversal, buffer publication, and phase coordination.
- **TLSF** allocates payload blocks and maintains their embedded cache-line metadata.
- **Swiss** stores and looks up `AddressSource` keys and their cache-line metadata pointers. It does not interpret source layouts.
- **Predictors** describe upcoming source accesses through `PredictMission`. Typed predictors can also expose workload missions through `TryGetNextMission`.
- **Callers** populate mapped blocks, coordinate payload readiness, and release handles after use. The interpretation and execution of `PackInstruction` belong to the caller.

Prediction creates or reuses mappings; it does not populate their payloads. A successful `Map` returns a handle to allocated storage and does not guarantee that its data has been fetched. `IL4Predictor` has no `Prefetch` member in the current interface.

L4 treats source descriptions and pack instructions as opaque key data. It does not infer a packed format or provide an automatic writeback or rollback protocol.

## 2. Arena, Sources, and Handles

The L4 constructor allocates one NUMA-local region containing payload storage, a fixed allocator-metadata reservation, and the Swiss table's two buffers. The constructor defaults to a `bufferSize` of `8192 * 8192` bytes (64 MiB) and a `maxCacheLineSize` of 8192 bytes.

The arena reservation rounds payload capacity up to 4096 bytes and exposes that value through `ByteCapacity`; `AllocSize` also includes metadata, alignment padding, and both Swiss buffers. The TLSF constructor currently receives the original `bufferSize`, so a rounded `ByteCapacity` is not a guarantee that all reserved bytes are allocatable. The public constructor's `align` argument is currently unused; it does not configure TLSF alignment.

`AddressSource` is a 24-byte struct with an explicit layout:

| Offset | Field | Type | Meaning |
| --- | --- | --- | --- |
| 0 | `Description` | `ulong` | Workload-defined source/layout description |
| 8 | `Size` | `uint` | Requested payload size in bytes |
| 12 | `PackInstruction` | `uint` | Workload-defined packing instruction |
| 16 | `Address` | `ulong` | Source address or identity |

The internal `SizeAndPackInstruction` field overlays bytes 8 through 15. Equality and `GetHashCode` include `Address`, `SizeAndPackInstruction`, and `Description`: all four public fields participate in key identity. Sources with the same address but different sizes, descriptions, or pack instructions are different keys.

Each allocated block has a 32-byte `CacheLineMetadata` node:

| Offset | Fields | Purpose |
| --- | --- | --- |
| 0 through 7 | Four `short` links | TLSF free-list and physical-neighbor links |
| 8 | `Position` | Payload offset from the L4 arena base |
| 12 | `SizeMask` | Allocator block size |
| 16, 20, 24 | `PredictCount`, `MapCount`, `ConsumeCount` | Access-lifetime accounting |
| 28 | `FetchState` | Payload-fetch coordination |
| 31 | `State` | Allocator state |

`L4.Handle` is an 8-byte value containing only a metadata pointer. `Offset` and `Size` read that metadata; the internal `L4.GetAddress(handle)` resolves the payload as arena base plus offset. `Size` is the allocator block size and can differ from the requested source size.

Disposing a handle increments `ConsumeCount` and clears that handle value's pointer. It does not free the allocation, pack data, or write results back. Copies share the metadata pointer but have independent cleared-pointer state, so disposing multiple copies would overcount consumption. Handles and resolved addresses must not outlive the owning L4.

The active-entry limit is 8192. It is separate from arena byte capacity, the Swiss slot count, and predictor-ring capacity; free blocks also require allocator metadata.

## 3. Swiss Mapping Table

The storage declarations reserve 1024 probe groups with 16 slots per group, for 16384 slots in each buffer. Each buffer contains a contiguous control-byte region followed by an array of 32-byte key/value records:

| Record offset | Field | Size on x64 |
| --- | --- | --- |
| 0 | `AddressSource` key | 24 bytes |
| 24 | `CacheLineMetadata*` value | 8 bytes |

Control bytes are stored separately from these records, and the 16-slot probe group remains the lookup unit. Each value points to metadata; the payload address is resolved from the owning arena and the metadata's position.

The Swiss x64 hash uses CRC32C over `Address`, `SizeAndPackInstruction`, and `Description`. This is separate from the managed `AddressSource.GetHashCode` implementation. Control-byte comparisons use SSE2, and backend dispatch checks SSE4.2 support. Other ISA backends are not implemented.

Each table maintains a published read buffer and an inactive write buffer:

- `TryGet` reads the published-buffer pointer once using `Volatile.Read` and searches that snapshot.
- Writers update the inactive buffer.
- `SwapBuffers` atomically publishes the write buffer and makes the old published buffer the next write buffer.
- `TryRehash` prepares the next write buffer after a swap. Below 2048 tombstones it copies the published buffer; otherwise it rebuilds from published entries.

Atomic pointer exchange alone does not make the old buffer safe to reuse. The caller must enforce a phase barrier so readers no longer access the old buffer before it is overwritten.

## 4. Predictor Interface and Ring

The current predictor interface is:

```csharp
public interface IL4Predictor
{
    int Id { get; set; }
    int PredictMission(in Span<L4.AddressSource> RequiredBuffer);
    void ReturnAsyncHandle();
    bool TryGetAsyncHandle();
}

public interface IL4Predictor<TMission> : IL4Predictor
{
    bool TryGetNextMission(out TMission mission);
}
```

`PredictMission` runs synchronously and fills a caller-owned span; L4 currently supplies four stack-allocated entries. A positive return value is the number of source entries written and must fit the supplied span. Neither the span nor references into it may escape the call. The current traversal treats a nonpositive return as a reason to advance to the next predictor; there is no separate temporary-backpressure result.

The async-handle methods expose predictor-defined coordination. L4's `Predict()` does not call them, and the interface does not specify a synchronization algorithm or token lifetime. They do not cause L4 to fetch payloads or schedule background work.

The registry is a fixed 256-entry ring stored directly in `L4`; there is no separate `PredictorMonitor` type. Internal `RegistPredictor`, `DropPredictor`, and cursor methods provide registration, removal, and traversal mechanisms. Registration waits for ring space. The current source does not advance `_consume`, and `DropPredictor` only searches the range before `_predict`; sustained slot reuse and the full registration lifecycle remain incomplete.

`Predict()` extends the inactive Swiss buffer under caller-provided writer serialization:

1. Read up to four source descriptions from the current predictor.
2. For an existing key, increment `PredictCount` and perform counter normalization when needed.
3. For a new key, attempt eviction at the active-entry limit, allocate a block, increment its `PredictCount`, and insert its metadata pointer. Allocation resets `FetchState` to `NotFetched`; no payload packer runs here.
4. Credit the completed group to the refill total. Return after the total reaches at least 2048 source accesses, or continue with the next predictor when the current one returns no work.

The returned total counts source accesses, including repeated keys, rather than new allocations or missions. The budget is checked after a complete group. `Predict()` neither publishes the Swiss buffer nor updates `_predict_count`; its caller does that. An early return during eviction can leave a partially processed group whose accesses are not included in the returned total. Partial-group recovery and eviction accounting remain unverified.

## 5. Map and Publication Flow

`_predict_count` measures published source accesses that have not yet been mapped. It does not count resident entries, ready payloads, or completed missions. `Map` takes a snapshot of this count to select a lookup path:

| Remaining predictions | Current behavior |
| --- | --- |
| Below 512 | If a predictor remains, one caller may acquire the writer lock and synchronously run `Predict()`. On a positive refill, it closes the swap gate, drains counted readers, swaps buffers, credits the returned access count, and prepares the next write buffer with `TryRehash`. If the queue is exhausted or the writer lock is held, use the counted lookup path. |
| From 512 to below `512 + 2 * LogicalCoreCount` for the bound NUMA node | Use a lookup path protected by the swap gate and reader counter. |
| At or above that upper threshold | Use the direct lookup path without incrementing the reader counter. |

If `Predict()` returns zero, the writer keeps the published table without swapping. The writer performs its own lookup while holding the writer lock and releases the swap gate and writer lock in `finally`.

The counted reader protocol waits for the swap gate to open, increments the reader counter, then checks the gate again. If the gate closed in between, it decrements the counter and retries admission. The swap writer closes the gate and waits for counted readers to leave before exchanging buffers.

Every lookup uses the published table. A missing key throws `InvalidOperationException`: `Map` does not allocate or fetch on a miss and does not retry the miss. On a hit, it increments `MapCount`, decrements `_predict_count`, and returns a handle. Queue exhaustion keeps callers on the guarded tail path; there is no separate exhaustion mode.

The direct, uncounted fast path depends on prediction lead and phase timing. Those assumptions do not by themselves prove that a preempted reader cannot still access a buffer when it is reused. The safety invariant between this path and buffer reuse remains to be verified.

## 6. Payload Readiness

`CacheLineMetadata.FetchState` defines three values:

| Value | Name | Meaning |
| --- | --- | --- |
| 0 | `NotFetched` | Payload has not been populated |
| 1 | `OnFetching` | Payload population is in progress |
| 2 | `HasFetched` | Payload has been reported ready |

Allocation initializes the state to `NotFetched`. L4's prediction and mapping paths do not populate the payload, advance it through the remaining states, or wait for readiness. Publishing a Swiss mapping makes the allocation discoverable; it does not publish ready payload contents.

Callers must coordinate writes, readiness publication, and reads with appropriate synchronization while retaining the associated handles. L4 provides no fetch-dispatch method, failure state, or fetch-recovery protocol. The state field alone does not supply those mechanisms.

## 7. Entry Lifetime, Eviction, and Writeback

The per-entry counters represent different stages:

| Counter | Incremented by | Meaning |
| --- | --- | --- |
| `PredictCount` | `Predict()` for each source occurrence | Predicted accesses to this entry |
| `MapCount` | Successful `Map` | Accesses handed to consumers |
| `ConsumeCount` | Handle disposal | Accesses reported consumed |

Eviction currently checks `ConsumeCount == PredictCount` before removing an entry from the write table and freeing its allocator block. `MapCount` and `FetchState` are not part of that predicate. Counter normalization subtracts the observed consume count from all three counters when it exceeds `ushort.MaxValue`; this maintains relative accounting without defining workload completion or writeback.

Consumers must retain each handle until all associated payload access is finished. If an entry contains results that must survive eviction, completion must also include an explicit workload-specific commit, writeback, rollback, or discard decision. Handle disposal by itself provides none of those operations.

The current code does not retain predictor identity and writeback context per entry or per in-flight batch. Shared entries would require explicit ownership and writeback routing; a single owner field would be insufficient when multiple predictors claim the same key.

L4 disposal frees the arena without draining readers, outstanding handles, or fetches. The owner must stop and join its consumers before disposing the arena. Direct `Map` and lookup paths do not provide a complete concurrent-disposal protocol.

## 8. Implemented and Unresolved

Implemented in source:

- NUMA-bound L4 arena allocation with TLSF payload allocation and embedded allocator metadata.
- A double-buffered Swiss table with atomic publication.
- An x64 CRC32C hash and SSE2 control-byte scanning, guarded by SSE4.2 support checks.
- A fixed predictor ring, basic registration/removal methods, and a synchronous prediction traversal.
- Map reader-gate/counter logic and prediction thresholds.
- A 24-byte source key, 32-byte metadata node, 8-byte handle, and 32-byte Swiss key/value record.
- Per-entry predict/map/consume counters and fetch state.
- Predictor interfaces for source prediction, typed mission acquisition, and caller-defined coordination.

Not yet implemented or not yet verified end to end:

- Complete predictor registration, cursor advancement, removal, ring-slot reuse, and ownership rules.
- End-to-end validation of predictor registration, initial prediction, Swiss publication, mapping, payload readiness, and handle release.
- Correctness tests for Swiss record addressing and enumeration, eviction accounting, partial prediction groups, and allocation-failure recovery.
- Caller coordination around payload readiness, fetch failure, and handle-copy lifetimes.
- An in-flight batch store that retains predictor identity and completion/writeback context.
- A complete writeback or rollback protocol and eviction protection for shared or unfinished work.
- Proof or stress tests that the uncounted Map fast path cannot overlap reuse of its published buffer.
- Concurrency tests covering registration, publication, Map, eviction, handle disposal, and L4 disposal.

## 9. Design Directions

The intended architecture distinguishes three resources that must not be conflated:

- **Predictor registry:** ordered predictors waiting to produce work. A capacity of 256 is currently used by L4's ring; a separate monitor is a possible future abstraction.
- **Swiss entries:** source-to-cache-line metadata mappings and lookup state.
- **In-flight batches:** predictor-produced work that has not completed and may still require predictor identity, mission state, or writeback context.

Predictor calls are currently synchronous. Any handoff of predicted source descriptions to another thread or NUMA node must copy them out of L4's stack-allocated prediction span into storage with an explicit lifetime. Future asynchronous queues should be bounded and avoid blocking the Map fast path.

A future predictor monitor could make registration order, prediction completion, mission completion, and removal explicit. Fetch failure, source mutation or invalidation, shared ownership, and writeback routing also need explicit protocols. These are design directions rather than guarantees of the current implementation.

## Source References

- [L4 arena and address resolution](../src/Nitload.Common/HighPerformance/Memory/L4.cs)
- [Source, metadata, handle, and fetch-state layouts](../src/Nitload.Common/HighPerformance/Memory/L4.CacheLine.cs)
- [L4-specific TLSF allocator](../src/Nitload.Common/HighPerformance/Memory/L4.Tlsf.cs)
- [Swiss storage and publication](../src/Nitload.Common/HighPerformance/Memory/L4.SwissTable.cs) and [x64 hashing and lookup](../src/Nitload.Common/HighPerformance/Memory/L4.Swiss_X86.cs)
- [Predictor interfaces](../src/Nitload.Common/HighPerformance/Memory/L4Predictor.cs), [prediction and registry](../src/Nitload.Common/HighPerformance/Memory/L4.Predict.cs), and [Map paths](../src/Nitload.Common/HighPerformance/Memory/L4.Map.cs)
- [NUMA domain and worker management](../src/Nitload.Common/HighPerformance/Memory/L4Manager.cs)
