# VSS Design

> **Project**: Nitload.UserInterface (NFramework)
> **Author**: Nitload-NSI
> **Date**: 2026-12-07
> **Status**: Pre-implementation design draft. Work on Nitload.UserInterface has yet to begin. The prototype scope and verification cases describe planned work.

This proposal applies the [VSS architecture](VSS_Arch.md) to the first Nitload.UserInterface prototype. Type names and C# snippets illustrate proposed behavior. The public API remains open.

## 1. Acceptance Scenario

A microscope is stitching images automatically.

1. The user closes all windows. The device keeps running with the committed configuration.
2. Later, the user connects through a TTY and immediately reads the current task progress. The user submits a pause command.
3. The reopened GUI shows the same task and the **device-confirmed** paused state.

The whole flow requires no camera-service rebuild and no replay of old UI events.

---

## 2. Design Constraints

- **Plain C# first.** A view author can construct State and Service with constructors and call ordinary methods. Attributes are declarations at the boundary; they never replace method bodies.
- **Declarations only at boundaries.** Views annotate the members they need. Business code keeps its normal shape.
- **Explicit wiring.** A minimal example shows who creates State, who attaches views, when commits happen, and who detaches. The core path needs no DI container, global service locator, IDE plug-in, or external configuration file.
- **Explainable generation.** Generators emit mechanical property, snapshot, and command forwarding code. Business rules, permission checks, and side-effect ordering stay in readable C#. Diagnostics point at the declaration site.
- **Shared minimal interfaces.** Hand-written and generated bindings use the same small interfaces.
- **Runtime requirements.** The repository targets `net10.0` with `LangVersion` 14 (see `Directory.Build.props`). Generic attributes (C# 11) and partial properties (C# 13) are available.

---

## 3. Prototype Scope

The application creates one `StateHost` at startup. The panel and terminal share its camera State and Service throughout the scenario in Section 1.

| Tier | Included | Deferred until a concrete need appears | Optimize only after measurement |
| --- | --- | --- | --- |
| Scope | Same process, explicit attach and detach, single writer, initial snapshot, value filtering, two command kinds | Detached-view linking, dynamic loading, IPC, permission arbitration, cross-state consistency, device-specific view adapters | Dirty masks, projection deduplication, automatic memory layout, DAG or SCC scheduling |

If the prototype adds property-to-property propagation, it must include the non-recursive queue and propagation budget described in Section 8.

**Review gate**: show a minimal plain-C# program in which two views share one State, then show what the generator removes. Any abstraction must justify its cost on the simplest caller. Otherwise it stays out of the prototype.

---

## 4. View Interface

Views declare dependencies with partial members. The first prototype uses typed contracts. String symbols are reserved for the decoupled case (Section 5.3).

```csharp
public partial class CameraPanel
{
    [Observe<ICameraState>]
    private partial double Exposure { get; }

    [Observe<ICameraState>]
    private partial int FrameRate { get; }

    [Execute<ICameraState>]
    private partial CommandReceipt StartCapture();

    [Execute<ICameraState>]
    private partial CommandReceipt Capture(int count);
}
```

| Declaration | Generated behavior |
| --- | --- |
| `get` on an observed member | Reads the view's current committed snapshot. Never blocks on State. |
| `partial` operation method | Submits an operation command with a request ID and returns a receipt (see Section 7.2) |

Writes are deliberately not part of the view property surface. Setting a property would hide the request ID and outcome; see Issue I-1.

Default member mapping uses the same name. Renamed members are mapped explicitly. Generic attributes require C# 11 or later; partial properties require C# 13 or later.

---

## 5. Assembly and Binding

### 5.1 Same process (prototype)

The application host passes both views the same typed contract from its singleton `StateHost`. Views can receive the contract through their constructors without looking up the host globally.

```csharp
ICameraState state = stateHost.CameraState;
var panel = new CameraPanel(state);
panel.Detach();                    // the task continues with no views
var tty = new CameraTty(state);     // receives the current task progress
var reopened = new CameraPanel(state);
tty.Detach();
reopened.Detach();
```

### 5.2 Snapshot delivery contract

- A view must receive an initial snapshot on attach, even if all values are defaults.
- Registration and reading of the initial snapshot share one commit boundary. No intermediate update may be lost between them.
- Subsequent deliveries follow the value rules in Section 6.

### 5.3 Decoupled assembly (deferred)

For views compiled separately from State and resolved at runtime, the design uses:

1. **Export table** generated by State: module ID, member ID, kind, type or parameter signature, access rights, accessor.
2. **Import table** generated by the view: the fields, commands, and snapshot layout it actually uses.
3. **Link step** in the infrastructure: verifies versions, member presence, types, parameter order, and permissions, then publishes the binding. Missing required members return a full diagnostic and release acquired resources.
4. **Runtime**: resolved handles read state and submit commands without reflection or string lookup on the hot path.

Open question: a generated struct in two separately compiled modules has different CLR type identities. Parameterized commands need a shared contract type or a shared encoding description (see I-7).

---

## 6. Snapshots and Change Delivery

After each successful commit, State gives registered snapshot makers read-only access to one consistent version. Makers may see every field they are authorized for. Each view receives only its local snapshot. Borrowed access ends when generation returns.

- The comparison baseline is the **last successfully published local snapshot**.
- Unrelated updates are filtered by dependency mask in a later version. The first version compares values directly.
- Comparison covers observed content only. A global commit version is for ordering and diagnostics. Putting it into default equality would trigger every view on every commit.
- If the observed value is unchanged, the state-driven view update is skipped. A value that changes 100 → 200 → 100 within one commit cycle produces no refresh for a view that observes the final value.
- A changed value publishes a complete snapshot. Each consumer runs on its own scheduler. A slow view may coalesce updates when it only needs the latest value. Producers reuse only buffers whose release is confirmed.
- Window exposure, resizing, local interaction, and texture arrival can still trigger redraws independently.
- Alarm edges and per-capture results need full history. They use events or command receipts, not snapshots.

### 6.1 Value semantics and ownership

| Observed value | Comparison | Historical snapshot storage |
| --- | --- | --- |
| Fixed-size value | `unmanaged` with a type-specific equality (see I-5) | Copied by value |
| Variable-length sequence | Element-wise comparison of values | Owned buffer, or a lease that is immutable for the read window |
| Text | UTF-16 code-unit comparison | Owned variable-length region, or immutable string where managed references are allowed |
| Large image, matrix, GPU texture | Resource identity, generation, content version | Resource handle with valid lease, handed to monitors as needed |

`unmanaged` constrains only composition. Floating-point equality, padding bytes, and custom equivalence still need per-type rules.

Snapshot fields must not store `ReadOnlySpan<T>` for long periods. If a span refers to memory mutated in place, the old and new spans compare equal and changes are missed. A fixed header plus an offset-and-length variable region, with a span built on read, avoids this.

State, Service, and view share the infrastructure resource layer. A resource's ownership can be transferred, lent for a limited time, or shared as a read-only lease. Camera frames are typically owned by the Service, and monitors subscribe to the frame stream on demand. CPU-to-GPU upload and format conversion are costed separately.

---

## 7. Commands and Arbitration

### 7.1 Command kinds

| Question | State change | Operation |
| --- | --- | --- |
| Example | Set exposure, switch display mode | Capture, save, start stitching |
| Intent | Request that the state reaches a value | Request that one action happens |
| Repeated requests | May be coalesced when semantics allow | Ordered; each occurrence is kept by default |
| Result | Accepted, corrected, or rejected; authoritative value pushed back | Receipt, completion, or failure; may update State |

Both kinds pass through a single writer executor in State, which orders them and records the source and request ID. Source order applies within one source only. The property or operation contract decides actual arbitration.

### 7.2 Receipts

Every submitted command returns a **receipt** with the request ID. The receipt reports one of: accepted, corrected (with the new value), rejected (with a reason), or completed/failed for operations. Receipts are separate from snapshots, because a corrected value that equals the current snapshot produces no snapshot change. See I-3.

Retrying the same request ID is deduplicated. Three independent captures are three requests.

Operation boundaries are respected when commands coalesce. `Exposure 10 → Capture → Exposure 20` must let the capture observe the expected value 10.

---

## 8. Propagation Inside State

### 8.1 Recommended execution model

- Each root commit creates one **PropagationContext** owned by the executor. Generated setters and dispatchers use it. Developers do not add cancellation-like parameters to every method.
- Writes compare first. Equal values return immediately. Changed values enqueue the property ID.
- The queue drains in a loop. Each step consumes the commit's shared budget. Derived handlers may write, and those writes join the same queue.
- On budget exhaustion or handler failure, the commit aborts and the trace records the propagation path and the failing handler.
- After the queue empties, the commit gets a stable version. The local snapshots are produced in the same read window and delivered asynchronously.
- Commands that arrive during publication join the next batch.

Internal derived handlers may modify the working state. External commit notifications may only observe committed versions. This requires a working copy or write log. Directly writing and throwing leaves partially modified state. External device effects cannot be rolled back in memory. They must be issued after validation, and the hardware acknowledgement arrives as a later input (I-4).

### 8.2 Feedback control

| Mechanism | Solves | Limit |
| --- | --- | --- |
| Compile-time dependency check | Reports the path and source location of an explicit cycle | Cannot see dynamic calls; strict rejection also rejects cycles that would converge |
| Per-path depth limit | Caps long causal chains | Wide fan-out can still create large work |
| Per-commit step budget | Caps total scheduling work for loops and branches | Exhaustion means "not converged within budget", not divergence |
| Strongly connected component (SCC) analysis | Separates feedback groups from acyclic parts; allows explicit iteration policies | Needs a complete dependency graph and a defined update order |

Example: starting from `A = B = 0`, computing `A = min(B + 1, 10)` and then `B = A` converges to 10 for both. Computing `A = 1 - B` and then `B = A` oscillates forever in the same order. The first prototype should provide equality checks, a queue, a total budget, and diagnostics. Compile-time rejection of explicit cycles is a later decision (I-10).

Cross-cycle feedback is separate. Commands produced by callbacks move to the next cycle, which removes synchronous re-entry. Two views that each submit reverse commands on every snapshot can still oscillate forever. Views observe by default. Exactly one owner controls automatic behavior. Intentional cross-cycle coupling carries a causal ID and a termination condition or limit. Continuous hardware control loops have their own timing and stop semantics.

---

## 9. Deployment, Lifecycle, and Unload (Deferred)

- **In-process hosting.** A view can be packaged separately. A launcher asks the host for attachment over IPC. The host resolves a trusted deployment path, loads the view assembly, and calls an `Attach` entry that receives a context. The launcher exits after the host confirms readiness and reports errors otherwise.
- **Out of process or remote.** A TTY that depends on the original process's terminal keeps a session proxy. A remote maker cannot borrow host objects; it submits a projection description, and the host filters and transmits snapshots. Cross-process resources need shared memory or a transport protocol.
- **Detach.** Stops new deliveries, revokes subscriptions and command entries, waits for in-flight work, and releases leases. The host also clears makers, delegates, types, and reflection caches. A collectible `AssemblyLoadContext` supports cooperative unload; `Unload()` only starts the request. Shared contract assemblies load once in the host.
- **Native AOT.** Reflection must be statically known or preserved by metadata. Source-generated static tables reduce this dependency. A Native AOT host uses pre-compiled module registration or out-of-process attach. Loading new managed view DLLs at runtime requires a host that supports dynamic loading. Check AOT compatibility of the State library separately from the full application deployment.

---

## 10. Verification Cases

The first prototype uses two plain C# objects to simulate a panel and a TTY. It verifies attach, observe, submit, detach, and re-attach.

| Scenario | Pass condition |
| --- | --- |
| No view running, then re-attach | The same StateHost, camera State, and Service instances survive the gap. The late TTY receives a consistent initial snapshot, concurrent submissions during initialization are preserved, and the reopened panel sees the same task and device-confirmed pause. |
| Two views observe different fields | When an unrelated field changes, the unaffected view's update count stays zero |
| A value changes and returns within one commit | No redundant snapshot notification; the separate receipt is still delivered |
| Repeated capture and retry | Three independent requests execute three times; retry with the same request ID follows the contract |
| Convergent and oscillating feedback | Convergent feedback commits; oscillating feedback aborts within budget, and readers never see a half-written state |
| Reused buffer with delayed consumption | Old snapshot remains readable; in-place update is not missed; the buffer is reusable after release |
| Detach then re-attach | Old callbacks stop; old handles are invalid; the new instance receives exactly one initial snapshot |
| Deployment check | Static registration sample passes an AOT publish check; dynamic host verifies load and unload independently |

Hardware-dependent cases and separately compiled assemblies are enabled together with their features.

---

## 11. Design Issues

These issues were found while evaluating the earlier draft. The status column distinguishes proposed resolutions from open decisions.

| ID | Issue | Impact | Proposed direction | Status |
| --- | --- | --- | --- | --- |
| I-1 | A property setter cannot return a request ID or outcome | Callers cannot tell whether a write was accepted, corrected, or rejected | Remove the setter from the view surface. Use explicit methods such as `RequestExposure(double)` that return a receipt | Open, decision needed |
| I-2 | Read-after-write is not guaranteed; `get` returns the previous snapshot until publication | A panel may show a stale value right after submitting | The view keeps a local draft and reconciles it with the receipt or the next snapshot | Open |
| I-3 | A corrected value that equals the current snapshot produces no snapshot change | Waiting views can hang if they rely only on snapshots | Receipts are the only completion signal for submissions | Partly addressed (Section 7.2) |
| I-4 | Transactions cannot roll back external device effects | Partial failure can leave hardware and State inconsistent | Validate in State, issue device commands after commit, treat hardware acknowledgements as new inputs | Open |
| I-5 | Equality for floating-point fields is undefined. `IEquatable<T>` treats `-0.0` and `0.0` as equal and `NaN` as equal to itself | A bit-level change may be suppressed, or a change may be missed | Define per-type equality: bitwise for raw data, `IEquatable<T>` for semantic values. Document the choice | Open |
| I-6 | `ReadOnlySpan<T>` cannot be stored in snapshots, and in-place mutation can hide changes | Missed updates for buffer-backed data | Fixed header plus owned or leased variable region (Section 6.1) | Addressed in design; per-type rules pending |
| I-7 | Parameterized commands across separately compiled modules need a shared type or encoding | Decoupled assembly cannot share generated struct types | Use a shared contract type or a versioned parameter encoding; defer until decoupled assembly is needed | Deferred |
| I-8 | Cross-State consistency is undefined. Camera and stage may need one sampling time or joint version | Views may see mixed-time data | Keep one State per consistency boundary for the prototype. Define a joint version only when a real case appears | Open |
| I-9 | The contract between Services and the State writer is not defined. Device callbacks arrive on arbitrary threads | Race conditions in the single-writer model | Services post device events to the State executor as inputs. Define the posting API and its ordering | Open |
| I-10 | Feedback loops across cycles cannot be found by a static graph; a DAG or SCC check cannot see dynamic calls | Oscillation may show up only at runtime | Use the budget and diagnostics in the prototype. Decide later whether explicit static cycles are compile errors | Open |
| I-11 | The unit of the propagation budget is undefined (handler calls, property writes, or time) | Budget behavior is not comparable across implementations | Count handler invocations per commit. Revisit after measuring | Open |
| I-12 | Duplicate commands are ambiguous: the same request ID is a retry, while identical values from separate requests are separate events | Accidental coalescing or duplicate execution | Dedupe by request ID only. Coalescing is a per-contract policy | Open |
| I-13 | Result callbacks may run on any thread after `ConfigureAwait(false)` | View code may touch UI objects from the wrong thread | Each consumer declares its scheduler. Results and snapshots are queued to it | Open |
| I-14 | Detach during in-flight commands has no defined order | Lost receipts or calls into detached views | Detach stops new submissions, waits for in-flight work with cancellation, then releases leases | Open |
| I-15 | Reflection-based discovery conflicts with trimming and Native AOT | Plugin-style loading may not work in AOT builds | Prefer source-generated static tables. Plugin loading is limited to hosts that support it | Open |
| I-16 | Attributes use string or type-based symbols with no cross-assembly check in the decoupled case | Misspelled names fail only at runtime | Use typed contracts in the prototype. Diagnostics must point at the declaration | Open |
| I-17 | Contract versioning between separately deployed views and States is undefined | A view may bind to an incompatible State | Each export table carries a version. The link step rejects mismatches with a full diagnostic | Deferred |
| I-18 | Partial properties and generic attributes depend on language version | Build failure on older SDKs | Repository uses `LangVersion` 14, so no action now. Keep the requirement documented | Verified, no action |

---

## 12. Open Decisions

1. Adopt receipts-only writes (I-1) before any view code is written.
2. Choose the equality rule for floating-point and raw-buffer fields (I-5, I-6).
3. Decide whether State is one object per consistency boundary, and how cross-State reads are described (I-8).
4. Fix the Service-to-State posting API and its thread and ordering rules (I-9, I-13).
5. Measure per-commit allocation, projection comparison cost, and slow-consumer memory before choosing masks or projection deduplication.

---

## 13. Related Documents

- [Generator/PanelStateIncrementalGenerator.Architecture.md](../../src/Nitload.UserInterface/Generator/PanelStateIncrementalGenerator.Architecture.md): separate generator design notes. The VSS binding contract is defined in Section 4.
- [Generator/IncrementalGeneratorFramework.md](../../src/Nitload.UserInterface/Generator/IncrementalGeneratorFramework.md): generator framework notes.
