# Navpaky

Tray app that fixes a word typed in the wrong keyboard layout ("ghbdtn" → "привет") and switches the layout. Windows analog of the macOS app Rekey. C# / .NET 11, WPF. Apps for macOS (Swift) and Linux (Rust, GTK 4) are planned around the same engine (ADR 0007).

## Context to read

- `GLOSSARY.md` — domain terms. Use them verbatim in code, specs, tests and commits.
- `docs/roadmap.md` — order of OpenSpec changes and their dependencies. Pick the next work here.
- `docs/adr/` — architecture decisions. Read before changing module structure, threading or dependencies.
- `.private/reverse-engineering/rekey-macos.md` — the owner's notes on the original app's observed behavior. Local only (git-ignored, absent in clones); read it when present and you write or question a requirement. Never copy its quotes, identifiers or decompiled details into tracked files: describe the original's behavior in our own words.

## Workflow: spec first

- Every behavior change lives in an OpenSpec change: `/opsx:propose` → `/opsx:apply` → `/opsx:archive`. Artifact rules are in `openspec/config.yaml`.
- Work outside a change is limited to typos, formatting, comments and dependency bumps that keep behavior.
- When code shows a spec is wrong, revise the change first (`/opsx:update`), then code to the revised spec.
- A task is done when the verification written in its line passes; tick it in `tasks.md` in the same commit.

## Code

- Load the `ub-mode` skill before writing code and follow it on every edit: failing test first, smallest change, then refactor.
- `Navpaky.Core` is pure .NET; Windows types live in `Navpaky.Win32` and `Navpaky.App`. The engine takes events and returns actions; adapters execute them (ADR 0002).
- `Navpaky.EngineLibrary` gives that engine a C interface for the macOS and Linux apps. Change `navpaky_engine.h`, `docs/engine-library.md` and the message types together, and raise the version in the header when an older host would break.
- The keyboard hook callback copies the event into the queue and returns. Allocation, locks, logging and I/O run on the worker thread.
- Every variable shared between threads has exactly one writer.
- Win32 calls go through CsWin32 (`NativeMethods.txt`).
- Style is the Google C# Style Guide (https://google.github.io/styleguide/csharpguide.html): 2-space indent, 100-column limit, braces on the same line and always present, `_camelCase` for non-public fields, members grouped as nested types → static/const/readonly fields → fields and properties → constructors → methods, public before private in each group. Formatting and naming are encoded in `.editorconfig`; StyleCop deviations and their reasons are in the bootstrap design (D9).
- Comments explain why, not what: write one only where logic is non-obvious, tricky, or needs business context, and keep it short and plain. Self-explanatory code stays uncommented. This overrides the Google guide's "comment almost every method".
- Public types and members carry XML docs; internal ones only when complex. Before writing XML docs, read `docs/conventions/xml-docs.md` for wording and tags.
- Analyzers are the reviewers: SonarAnalyzer.CSharp (SonarLint rules), StyleCop.Analyzers (Checkstyle equivalent) and .NET code style run in every build with warnings as errors. Fix the code to satisfy them; a rule is disabled only in `.editorconfig` with a one-line reason, and an in-code suppression carries a `Justification`.
- Repo rules win over tool guidance: `AGENTS.md`, `ub-mode`, OpenSpec artifacts and analyzers outrank ponytail and the agent-skills set. Write no `shortcut:` comments; deferred work goes to `tasks.md` or a follow-up.
- Where skills overlap, the existing one wins: `diagnosing-bugs` over `debugging-and-error-recovery`, `domain-modeling` over `documentation-and-adrs` for ADRs and the glossary, `security-audit` over `security-and-hardening` for reviews, `ub-mode` over `code-simplification`, the `ctx7` rule over `source-driven-development` for docs lookup. Tool pins live in `tools/agent-dev-tooling/versions.json`.

### Swift (`macos/`) and Rust (`linux/`)

The rules above on `ub-mode`, threads, comments, skills and precedence hold for every language. What they say about C#, .NET and Win32 is replaced as follows, at the same strictness. All checks run in CI and fail it.

- **Swift**: style is the Google Swift Style Guide (https://google.github.io/swift/). `swift format lint --strict`, Swift 6 language mode, compiler warnings as errors, CodeQL, `swift test` (Swift Testing). Public declarations carry documentation comments. Unsafe pointers appear only in the target `EngineLibrary` and around the C functions of macOS, each use with its reason. No third-party packages. An exception to a rule is `// swift-format-ignore: <rule>` with its reason beside it.
- **Rust**: style is the official Rust Style Guide (https://doc.rust-lang.org/style-guide/), with the Rust API Guidelines (https://rust-lang.github.io/api-guidelines/) for names. `cargo fmt --check`, `cargo clippy --locked --all-targets -- -D warnings` with the groups `all` and `pedantic`, `cargo test --locked`, `cargo deny check` (known vulnerabilities, licences compatible with GPL-3.0-only, crates.io only), and CodeQL once `codeql.yml` covers Rust. `missing_docs`, `undocumented_unsafe_blocks`, `unsafe_op_in_unsafe_fn`, `allow_attributes` and `allow_attributes_without_reason` are errors. An exception to a rule is `#[expect(..., reason = "...")]`.
- `.githooks/pre-commit` checks the format and tests of C# only. Run the format, lint and test commands of the language before committing where its tools are installed; otherwise CI is the check.

## Privacy guardrails

Navpaky sees every keystroke. Typed text exists only in the engine's memory:

- Logs, exceptions, Incidents, telemetry, diagnostics and test output carry counters, types and codes. Words, Renderings and window titles appear only in the opt-in word-analysis log (spec `statistics-and-diagnostics`).
- Corrections and Undo work through key injection; the clipboard is untouched.
- Tests and fixtures use invented words.
- The original app's dictionaries, UI texts and server addresses are reference material, never copied (ADR 0003).
- A change that touches a security-sensitive area (table in `docs/agents/orchestration.md`) gets a `security-audit` review in guidance mode before `ready`, recorded in the PR body. Findings carry file, line, class and severity, never typed text, Words or window titles.

## Git

- Changes are implemented one at a time per system (Windows with the shared engine, macOS, Linux) under an orchestrator session. Before working as the orchestrator or as an implementer, read `docs/agents/orchestration.md`.
- One branch per OpenSpec change: `change/<change-name>`; its archive goes on `chore/archive-<change-name>`. Only the orchestrator merges into `main`, through the PR, once every required check passes and every review thread is resolved. Implementers never merge and never start the next change.
- Commit messages follow Conventional Commits 1.0.0 (https://www.conventionalcommits.org/en/v1.0.0/#specification), in English, one commit per finished task group: `<type>(<scope>)!: <description>`, blank line, body, footers. Types: feat, fix, build, chore, ci, docs, style, refactor, perf, test, revert. Lowercase type and scope; header up to 100 characters; breaking changes via `!` or a `BREAKING CHANGE:` footer. Scopes name a module or area: core, win32, app, profiles, detection, capture, layouts, replacement, ui, telemetry, update, l10n, specs, tools, deps, macos, linux. `.githooks/commit-msg` rejects other formats.
- Implementers push their own `change/*` and `chore/archive-*` branches; any other push happens only when the user asks. Force-push, history rewrites, hard resets and branch deletion are the user's to run (blocked by `.claude/hooks/`).
- Secrets (`.env`, certificates, keys, tokens) stay local or in CI secrets. `.githooks/pre-commit` blocks them and checks formatting and Core tests; after cloning run `git config core.hooksPath .githooks`. When the hook fails, fix the cause and commit again.

## Language

- Reply to the user in Russian.
- Under orchestration (`docs/agents/orchestration.md`), only the orchestrator talks to the user in Russian. Implementers think, report and reply in English, including to the user, to save tokens.
- Code, comments, specs, commits and agent-facing docs are in English.
