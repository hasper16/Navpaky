# Proposal

## Why

Navpaky is coming to macOS (Swift) and Linux (Rust with GTK4). Both need the detection and correction rules of `Navpaky.Core`, which only .NET programs can call today. Writing the rules again in two more languages would let the three apps drift apart, so the engine becomes a native library that each app calls through one C interface.

## What Changes

- A new project, `src/Navpaky.EngineLibrary`, publishes the engine with NativeAOT as `navpaky_engine.dll`, `libnavpaky_engine.so` and `libnavpaky_engine.dylib`. Users need no .NET runtime.
- A C header with six functions: read the interface version, create an engine, handle an event, read the word lists, free an answer, destroy the engine. Calls return a status number. Events, actions and settings travel as UTF-8 JSON.
- The library names keys by position, Layouts by the host's own identifier plus a Language, and applications by one text. Hosts need no Windows identifiers except the documented table of key positions.
- A reference for host authors, `docs/engine-library.md`, with the messages, the rules for threads, memory and time, and the key table for macOS and Linux.
- CI builds the library on Windows, Linux and macOS (arm64 and x64), runs `Navpaky.Core.Tests` there, and calls the library from a C program.
- ADR 0007 records the stack. The roadmap replaces the study row with the macOS and Linux changes.

The Windows app is unchanged: it goes on using `Navpaky.Core` directly, and neither its code, its output nor its package is touched.

## Capabilities

### New Capabilities

- `engine-library`: calling the engine from a program that is not written in .NET: versions, messages, identifiers, memory, threads, errors and privacy.

### Modified Capabilities

None.

## Impact

- New: `src/Navpaky.EngineLibrary`, `tests/Navpaky.EngineLibrary.Tests`, `tests/engine-library-smoke`, `.github/workflows/engine-library.yml`, `docs/engine-library.md`, `docs/adr/0007-*.md`.
- Changed: `Navpaky.slnx`, `docs/roadmap.md`, `openspec/config.yaml`, and with the text the owner approved on 2027-01-01:
  - `AGENTS.md`: the new project, the rules for Swift and Rust, one change at a time per system;
  - `GLOSSARY.md`: a Layout on any system, and the Linux terms Helper and Session Part;
  - `docs/agents/orchestration.md`: one change at a time per system, and the paths of the new project, `macos/` and `linux/` in the security table.
- `src/Navpaky.Core` is not changed. Some of its tests may need a guard to run outside Windows.
- No new package: the AOT compiler is part of the .NET SDK's own packages and is restored only when the library is published.

Not in this change: an app for macOS or Linux, signing, packaging, reading keys or retyping text on those systems, and recognising the Hotkey, which stays with each app.
