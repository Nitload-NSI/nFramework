# VSS Architecture

> **Project**: Nitload.UserInterface (NFramework)
> **Author**: Nitload-NSI
> **Date**: 2026-12-07
> **Status**: Architecture draft

## Purpose

View, State, Service (VSS) organizes interactive applications whose work continues when all views close. A microscope can keep stitching images while its operator moves from a graphical panel to a terminal. View, State, and Service share an Infrastructure layer.

Each running application has exactly one **`StateHost`**. It owns the authoritative State for the application and remains alive when all views detach. Every view reads a local snapshot derived from that same source and submits commands to it.

## Responsibilities

![VSS architecture overview](VSS_Architecture.svg)

| Part | Responsibility | Microscope example |
| --- | --- | --- |
| View | Declares required data, reads its local snapshot, submits user intent, manages local interaction | Control panel, monitor, TTY |
| State | Accepts commands, resolves conflicts, holds committed observable state, delegates to Services | Exposure reading, task phase, progress, result handles |
| Service | Performs business and device operations, owns raw data, reports results | Camera, stage, OpenCV stitcher |
| Infrastructure | Schedulers, resource leases, subscription scopes, command queues, module lifetime | Dispatchers, buffer pools, attach scopes |

## State ownership and lifetime

The application creates the singleton `StateHost` at startup. All views and services share that authority, including views attached later. A single writer orders changes within each consistency boundary. The host can own several such boundaries without giving each view its own copy of the application state.

Closing a view releases its subscriptions and resource leases. The host and services remain alive. Task policy and device interlocks determine whether an unattended device continues running.

Each view owns its local interactions. Two monitors can zoom the same image independently. Zoom belongs in shared State only when the monitors must stay synchronized.

## Commands, commits, and observations

1. A view submits a command to State. A state change requests a target value, such as exposure. An operation requests an action, such as capturing one frame.
2. State orders requests, applies business rules, and commits a consistent version. Readers see only committed values.
3. Services perform device operations and report their results as new inputs to State. A pause request can be accepted while the microscope is still stopping. State records the device as paused once the device confirms it.
4. Each view receives an initial snapshot on attachment and subsequent snapshots when its observed values change. A late view can read the current task without replaying earlier user interactions.

A command receipt reports the outcome of a particular request. A snapshot reports the latest observed values. A rejected request can leave every value unchanged, so a caller needs the receipt even when no snapshot follows.

## Integration

Business logic remains testable with ordinary C# objects. Views declare their dependencies at the binding boundary. Handwritten and generated bindings share the same contracts. Business rules, permissions, and the order of device operations remain explicit in application code.

See the [VSS design](VSS_Design.md) for the proposed interfaces, prototype scope, acceptance scenario, and verification cases.
