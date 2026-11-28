# Porting Raven from C# to Sable

The compiler is Vixen's `Raven/Vixen.Raven` (C#, on `Core/Vixen.Core.Syntax`), ported to Sable in
phases. This file is where each phase says what it did and how, for the next: the layout, the
conventions, the state of every C# file, and what Sable lacks. Each phase extends it.

| Phase | Scope | State |
|---|---|---|
| 1 | Text, diagnostics, syntax description, lexer, parser, incremental reparse | done |
| 2 | Symbols and binding (`Symbols/`, `Binding/`, `SemanticModel`, `SymbolInfo`, `Compilation`) | done (references to compiled libraries came with phase 5; the binding halves of mixed test files it left were ported in phase 3) |
| 3 | IR and lowering (`IR/`, `Lowering/`, `CodeGen/CallGraph`, `Reflection/ShaderLayout`) | done (linking referenced libraries came with phase 5; the tests that generate code, reflect or link were ported in their phases) |
| 4 | SPIR-V and GLSL code generation (`CodeGen/`), and the reflection plans they read (`BindingPlan`, `StreamPlan`, `StageInterface`) | done (the tests that also reflect, build or reference a library were ported in phase 5) |
| 5 | Reflection and artefacts (`Reflection/`, `Artefacts/`), references (`RavenReference`, `Symbols/Metadata/`, linking) | done |
| 6 | Command line and transpiler (`Vixen.Raven.Cli`, `Vixen.Raven.Transpile`) | done: the command line (`Raven.Cli`, the `raven` executable) and the transpiler (`Raven.Transpile`, the `essl` target); the library built by both CLIs compared byte for byte; the timing |

**Summary.** Every C# project of Vixen's Raven is ported: `Vixen.Raven` (but `SyntaxRewriter`,
which nothing uses), the parts of `Vixen.Core.Syntax` it needs (the rest is Sable.Syntax),
`Vixen.Raven.Transpile`, `Vixen.Raven.Cli` (the `raven` executable), and the tests of
`Vixen.Raven.Tests` and `Vixen.Raven.Transpile.Tests` (but the ANTLR differential tests, replaced
by the C# compiler as oracle, `GoldenFileTests` and `DiagnosticCoverageTests`; the tables below).
The C# compiler is the oracle throughout: the trees and syntax diagnostics of 251 files and 976
mutants, the IR, GLSL, SPIR-V, GLSL ES, reflection, `.rvnfx` and `.rvnlib` of the corpus and of
the library in 34 variants, all byte for byte (`tests/snapshots/`); and the whole library built
by both command lines, 7398 files the same. The Sable CLI compiles the library in about a quarter
of the C# CLI's time and a third of its memory (the timing, below). The package depends on the
Sable toolchain alone (`package.sb`: `dependencies: []`; SPIRV-Cross, for `essl` only, is
opened at run time if it is there). Fourteen compiler and library gaps are worked around, each
marked and listed under "Compiler and stdlib gaps"; what was not run is under "Not done, not
verified".

The C# source is the Vixen checkout at commit `7d70c4fc` (2026-11-16); the snapshots in
`tests/snapshots/` were written from it.

## Layout

A Sable package holds several modules: every `.sb` file under `src/` is the library, and a file's
`module` line, not its place, says which module it is in. Here each module is a directory of
`src/` of the same name, as Sable's own `lib/` does. Modules form a DAG (a cycle is an error), so
a module imports only those before it:

```
Raven.Text  ←  Raven.Diagnostics  ←  Raven.Syntax  ←  Raven.Parsing  ←  Raven.Binding  ←  Raven.IR  ←  Raven.Reflection  ←  Raven.Lowering
                                                                                  Raven.IR, Raven.Reflection  ←  Raven.CodeGen  ←  Raven.CodeGen.Glsl, Raven.CodeGen.Spirv  ←  Raven.CodeGen.Targets
Raven.Json  ←  Raven.Binding                               Raven.Lowering, Raven.Reflection, Raven.CodeGen  ←  Raven.Artefacts
                                                                                  Raven.CodeGen.Targets, Raven.IR  ←  Raven.Transpile
                                                          Raven.Artefacts, Raven.Transpile  ←  Raven.Cli  ←  src/bin/raven.sb (the executable)
```

| Module | What | C# |
|---|---|---|
| `Raven.Text` | `SourceText` (with its edit history), `LinePosition`, `LinePositionSpan` | `Core.Syntax/Text` |
| `Raven.Diagnostics` | `Diagnostic`, `DiagnosticBag`, `DiagnosticDescriptor`, `DiagnosticSeverity`, `Location`, `DiagnosticFormatter`; Raven's descriptors (`SyntaxDiagnostics`, and later `SemanticDiagnostics`, `LoweringDiagnostics`, `LibraryDiagnostics`, `BackendDiagnostics`) | `Core.Syntax/Diagnostics`, `Vixen.Raven/Diagnostics` |
| `Raven.Syntax` | The `@syntax` description of Raven's tree (`Raven.sb`, from `Syntax.xml`), which writes `RavenKind`, a view per node kind and category, and `RavenVisitor`; `SyntaxFacts`; `SyntaxFactory` | `Vixen.Raven/Syntax` |
| `Raven.Parsing` | `RavenTokenKind`, `LexedToken`, `RavenLexer`, `RavenParser`, `MemberReuse` (with `ReuseContext`), `RavenSyntaxTree`, `ParseOptions` | `Vixen.Raven/Parsing`, `Syntax/SyntaxTree.cs`, `Core.Syntax/Parsing` |
| `Raven.IR` | The IR: `IrType` (with `IrStructType`), `IrValue`, `IrVariable`, `IrAccess`, `IrPlace`, `IrInstruction` and its structs, `IrStatement`, `IrBlock`, `IrFunction`, `IrModule`, `IrShader` and its interface (`IrBinding`, `IrStageIo`, `IrStream`, `IrSharedVariable`, `IrPermutation`, `IrValueParameter`, `IrEntryPoint`), the ops, `IrIntrinsic`, `IrPrinter`, `IrVerifier`, `IrCapabilities`; and `CallGraph` | `IR/`, `CodeGen/CallGraph.cs` |
| `Raven.Json` | `DotNetJson`: JSON written as .NET's System.Text.Json writes it (its escaping over Sable.Serialize's `JsonWriter`), so the artefacts are C#'s byte for byte (phase 5) | — |
| `Raven.Reflection` | `ShaderLayout` and `LayoutRule` (std140/std430, phase 3: lowering's push-constant check measures with them); `BindingPlan` (`PlannedBinding`), `StreamPlan` (`PlannedStream`), `StageInterface` (phase 4: both backends read them); `RavenReflection` and its parts, `ReflectionBuilder` (phase 5) | `Reflection/` |
| `Raven.Artefacts` | `CompiledEffect` (`EffectModule`), `CompiledEffectFormat` (`CompiledEffectWriter`, `CompiledEffectReader`), `ReflectionJson` (the reflection's JSON, both ways), `LibraryBuilder` (phase 5) | `Artefacts/CompiledEffect.cs`, `CompiledEffectFormat.cs`, `LibraryBuilder.cs` |
| `Raven.CodeGen` | `GeneratedSource`, `ShaderStageNames`, the `TargetBackend` protocol, `ImageAccess` (`ImageAccessResult`) | `CodeGen/ITargetBackend.cs`, `ImageAccess.cs` |
| `Raven.CodeGen.Glsl` | `GlslBackend`, `GlslOptions`, `GlslEmitter`, `GlslTypes`, `GlslIntrinsics` | `CodeGen/Glsl/` |
| `Raven.CodeGen.Spirv` | `SpirvBackend`, `SpirvOptions`, `SpirvEmitter` (and `+Instructions`), `SpirvModule`, `SpirvInstruction`, `SpirvOp`, `SpirvEnums`, `SpirvIntrinsics`, `SpirvNames`, `SpirvTypes` | `CodeGen/Spirv/` |
| `Raven.CodeGen.Targets` | `TargetBackends`, the table of backends by name: a module of its own, as it names both backends and each imports `Raven.CodeGen` | `ITargetBackend.cs`'s `TargetBackends` |
| `Raven.Transpile` | `EsslBackend` (the `essl` target, registered into `TargetBackends` by `EsslBackend.register()`), `SpirvCrossTranspiler` (SPIRV-Cross's C API bound at run time with Sable.Interop's `DynamicLibrary`) and `SpirvCrossError`, `GlslDialect`, `CombinedSampler`, `TranspiledShader` (phase 6). No module before it names it, as no C# project before `Vixen.Raven.Transpile` did | `Vixen.Raven.Transpile` |
| `Raven.Lowering` | `Lowerer` (in parts: `+Types`, `+Statements`, `+Expressions`, `+Inheritance`, `+Stages`, `+Linking`), `Monomorphiser`, `ImportPruner`, `LoweringResult`, `LibraryIrCodec` (`LibraryIrEncoder`, `LibraryIrDecoder`, `IrNames`), and the compilation's entry points (`Compilation+Lowering.sb`) | `Lowering/`, `Artefacts/LibraryIrCodec.cs` |
| `Raven.Cli` | `ExitCode`, `CompileRequest`, `CompileDriver` (console-free: it writes to two `TextWriter`s), `RavenCommand` (the `raven compile` command line on Sable.CommandLine's `ArgumentParser`) (phase 6) | `Vixen.Raven.Cli` |
| `Raven.Binding` | The symbols (`Symbols/`: the hierarchy, built-in types, intrinsics, conversions, source symbols and their checks in `Symbols/Source/`, the symbols read from a library in `Symbols/Metadata/`), the binder and bound trees (`Binding/`), `Compilation` (with its references), `RavenReference`, `SemanticModel`, `SymbolInfo`/`TypeInfo`, `PermutationValues`, `ComposeBindings`, `GlslBuiltIns`'s names, and the library artefact's model and format (`Artefacts/`: `CompiledLibrary`, `LibraryIr`, `CompiledLibraryFormat`, `ArtefactError`) | `Vixen.Raven/Symbols`, `Binding`, `Compilation.cs`, `SemanticModel.cs`, `SymbolInfo.cs`, `PermutationValues.cs`, `ComposeBindings.cs`, `CodeGen/Glsl/GlslBuiltIns.cs` (the set) |

C#'s `Artefacts/` is split over three modules by the cycle it was in: `Symbols/Metadata/` (in
Raven.Binding) reads `CompiledLibrary`, and Raven.IR imports Raven.Binding, so the library's model
and its reader and writer are in Raven.Binding (`src/Raven.Binding/Artefacts/`); its IR half
cannot name Raven.IR's enums there, so `LibraryIr` holds them as their C# names (departures); the
codec that maps them to the IR is in Raven.Lowering, which links with it; `LibraryBuilder` reads
the lowering and `CompiledEffect` the reflection and the backends' units, so they are in a module
after both, Raven.Artefacts.

The executable is `src/bin/raven.sb` (`module Main`), the target `.executable("raven", path:
"src/bin/raven.sb")` in `package.sb`; a package's library leaves `src/bin/` out, so the library is
still every module under `src/`. Its `main` runs `RavenCommand.run` on the process's arguments,
environment and standard streams and exits with the status. `sable build` writes
`target/dev/raven`, `sable build --release` `target/release/raven`.

Data:

- `Library/`: Vixen's shader library (`Raven/Library`, the `.rvn` files and their `.reflect.json`),
  copied as it is.
- `tests/fixtures/`: `Vixen.Raven.Tests/Fixtures` as it is (`.rvn`, the syntax goldens `.tree`, and
  the IR/GLSL/SPIR-V goldens for later phases).
- `tests/cases/`: small inputs taken from the C# tests (most of them broken on purpose) and corner
  cases of the lexer and parser, made by hand; part of the snapshot corpus.
- `tests/snapshots/`: what the C# compiler made of the corpus (below). Do not edit by hand.
- `.gitattributes` keeps `.rvn`, `.tree` and `.mutants` files byte for byte (a corpus file with
  `\r\n` is a test of `\r\n`).

`Symbols/`, `Binding/` and `Compilation` are one module, `Raven.Binding`, because they refer to each
other in a circle: a source symbol binds its type through a binder, a binder reads the
compilation's namespaces and permutation values, and the compilation makes the symbols. Its files
are in `src/Raven.Binding/` as C# has them: `Symbols/`, `Symbols/Source/`, `Binding/`, and the
front door (`Compilation.sb`, `SemanticModel.sb`, `PermutationValues.sb`) at the top.

`CallGraph` is in `Raven.IR` rather than a code-generation module: `IrCapabilities` (in C#'s `IR/`) and
lowering's stage checks walk it, and C#'s `IR` and `CodeGen` namespaces referred to each other.

Tests are in `tests/<Module>/`, a module per file (`module ParserTests`); `tests/Raven.Parsing/
TestSupport.sb` (`module RavenTestSupport`) is what they share. They run from the package's root
and read their data by paths from it.

## Building and testing

```sh
SABLE=/path/to/sable          # the driver; no build of Sable is needed
nice $SABLE test              # every test (see the counts under phase 5's snapshots; --doc adds the doc examples)
nice $SABLE test --doc        # and the doc examples
SABLE_GENERICS=unspecialised nice $SABLE test
SABLE_CHECK_SHARED=1 nice $SABLE test
RAVEN_SPIRV_CROSS=.../libspirv-cross.dylib nice $SABLE test   # the essl tests need SPIRV-Cross's C library (else they skip)
nice $SABLE test --coverage   # lines and branches of src/
nice $SABLE fmt src tests     # format; --check to check
nice $SABLE build             # the raven executable: target/dev/raven (--release: target/release/raven)
tools/snapshots/make-snapshots.sh   # write tests/snapshots/ again from the C# compiler (trees, IR, GLSL, SPIR-V, artefacts)
```

### The snapshots

The ANTLR differential tests (`LexerDifferentialTests`, `ParserDifferentialTests`, `Oracle/`) are
not ported. In their place the C# parser itself is the oracle: `tools/snapshots/` is a small C#
program on `Vixen.Raven.csproj` that writes, for each file of the corpus (`Library/**/*.rvn`,
`tests/fixtures/*.rvn`, `tests/cases/*.rvn`), its tree and syntax diagnostics to
`tests/snapshots/<file>.tree`; `make-snapshots.sh` builds and runs it with every build output in a
temporary directory (`--artifacts-path`), so neither checkout is written to. It needs `dotnet` and
a Vixen checkout (`VIXEN`, by default `~/Projects/Vixen`).

The form, one line each, children two spaces in:

```
CompilationUnit                     a node: its kind
  List                              a list of two or more; a list of one is its item, an empty one nothing
    ~EndOfLineTrivia "\n"           a token's leading trivia, then the token
    ImportKeyword "import"          a token: kind and text, or `Kind missing`
!RVN1001 Error 117+0 "Syntax error: expected an identifier, found end of line"
```

Diagnostics come last, with UTF-8 offsets. Lists are written as `Vixen.Core.Syntax` stores them
(it cannot tell a list of one from its item), so the Sable writer (`snapshot` in `TestSupport.sb`)
does the same. `SnapshotTests` compares every file; **all 251 match** (115 library shaders, 4
fixtures, 132 cases; 436 diagnostics among them).

Recovery is also checked on broken files by the hundred: for `Library/Example1.rvn` and
`tests/fixtures/all_constructs.rvn`, every line taken out and the file cut after every line (976
mutants). Their snapshots would be large, so `tests/snapshots/mutants/<file>.mutants` has the
SHA-256 of each mutant's snapshot (`drop <n> <hash>`, `cut <n> <hash>`); `MutantTests` compares and
names the mutants that differ. **All 976 match.**

### The IR snapshots (phase 3)

The C# lowerer is the oracle for lowering the same way. With `--ir=tools/snapshots/library-variants.txt`
the tool also writes `tests/snapshots/ir/`: for each file of the corpus but the library's that binds
on its own, `<file>.ir`, IrPrinter's dump of its module and then each lowering or verifier
diagnostic (`!` and its text, a line each); and for the whole library as one compilation (the
seventeen packages of Vixen's LibraryTreeTests, each file named by its file name), in each of 34
variants (permutation values and compose bindings, the variants LibraryTreeTests lowers), the
SHA-256 of that text (`Library.hashes`), the first variant's dumped in full (`Library.ir`, 1.4 MB).
`IrSnapshotTests` compares; a variant that differs is written to `target/ir/` and the first line
that differs is named. **All match**: 135 corpus files (9 bind on their own and are lowered; the rest do not
bind alone and have none) and all 34 library variants.

### The code generation snapshots (phase 4)

The C# backends are the oracle for code generation the same way. The tool also writes
`tests/snapshots/codegen/`: for each file of the corpus whose IR it wrote and whose lowering and
verification reported no error, `<file>.glsl` and `<file>.spirv`; and for the library, in every
variant, the SHA-256 of each target's text (`Library.hashes`, `<variant> <target> <hash>`), the
first variant's in full (`Library.glsl` 2.4 MB, `Library.spirv` 2.2 MB). A target's text is each
unit the backend generated, `== <name> <stage>` (for SPIR-V, and the SHA-256 of the module's
bytes) and then its code (the GLSL; the SPIR-V listing), then each backend diagnostic after a `!`.
So SPIR-V is compared byte for byte through the hash, and its listing line by line.
`CodeGenSnapshotTests` compares; a variant that differs is written to `target/codegen/`.
**All match**: 136 corpus files per target (9 generate units; the rest bind or lower to no
shader and generate nothing, as in C#) and all 34 library variants, GLSL and SPIR-V: 340 cases.

### The artefact snapshots (phase 5)

The C# reflection and artefact writers are the oracle the same way. With `--artefacts` the tool
also writes `tests/snapshots/artefacts/` (its header comment has every format): for each corpus
file it generated code for, `<file>.effects` (per target and shader, the SHA-256 of the `.rvnfx`
bytes `CompiledEffectWriter` writes, and the `.rvnfx`'s JSON header); for each it lowered,
`<file>.library` (the SHA-256 of the `.rvnlib` bytes of `LibraryBuilder`'s library of it, its
diagnostics, its indented JSON); for the library, the first variant's reflection of every shader
in full (`Library.reflect`, 1 MB) and, in all 34 variants, the hashes of the reflection and of
every shader's effect per target (`Library.hashes`), and the whole library built as a library
(`Library.library`: the hash and 474 diagnostics); the library of the exported packages (Core,
Shading, Geometry, as LibraryTreeTests builds them) as C#'s bytes (`Exported.rvnlib`, 1 MB), its
indented JSON (`Exported.json`, 2.5 MB) and its hash under each of the 21 names LibraryTreeTests
gives it (`Exported.hashes`); and `tests/artefacts/Consumer.rvn` (LibraryTreeTests' consumer)
compiled against those libraries written to `.rvnlib` files and read back as references: its IR,
GLSL and SPIR-V (`Consumer.ir`, `.glsl`, `.spirv`), so linking is compared too.
`ReflectionSnapshotTests` and `LibrarySnapshotTests` (`tests/Raven.Artefacts/`) compare.
**All match, byte for byte**: 136 corpus files per kind (9 have effects and a library; the rest do
not bind alone and have none, as in C#), the 102 library hashes (34 variants × reflection and two
targets' effects), `Library.reflect`, `Library.library`, `Exported.rvnlib` (Sable writes C#'s
bytes, and reads C#'s and writes them back unchanged), `Exported.json`, the 21 names, and the
consumer's IR, GLSL and SPIR-V. The JSON is System.Text.Json's in every detail that shows:
property order, computed properties (`IsMatrix`, `QualifiedName`), nulls written or left out as
each format's options say, `[Flags]` names (`"Vertex, Fragment"`), and its escaping (`\u003C`,
`\u00E9`, surrogate pairs), which `Raven.Json.DotNetJson` reproduces.

### The essl snapshots (phase 6)

The C# essl target (`Vixen.Raven.Transpile`) is the oracle the same way. With `--essl` the tool
(which then references `Vixen.Raven.Transpile.csproj`, and registers the internal `EsslBackend`
by reflection, as the C# CLI registers it) also writes `tests/snapshots/essl/`: for each corpus
file it generated code for, `<file>.essl`, and for the library in the first variant,
`Library.essl` (66 units, 72 RVN4001 refusals and the RVN4003 notes): each unit `== <name>
<stage>` and its GLSL ES 3.00, then each backend diagnostic after a `!`, as `<file>.glsl` is. The
C# binds the same SPIRV-Cross (`Silk.NET.SPIRV.Cross.Native` 2.23.0's library) that
`RAVEN_SPIRV_CROSS` names here. `EsslSnapshotTests` (`tests/Raven.Transpile/`) compares; a unit
needs SPIRV-Cross, so without it those cases skip. **All match, byte for byte**: 136 corpus files
(9 have code; one, `lambert.rvn`, has units, the rest bind or lower to no shader and generate
nothing, as in C#) and `Library.essl`. Only the new files were added: the tool was run into a
temporary directory, and everything else it wrote was the same as `tests/snapshots/` (`diff -r`).

### The library built by the command line (phase 6)

`tools/library-build/build-library.py <raven> <out>` compiles the whole of `Library/` with a
`raven` executable as Vixen's build compiles shaders (`build/Build.Shaders.cs`, CheckShaders): a
shader's import closure, followed from the `import` lines, is one compilation given with
`--source`, and `--shader` picks what is written. Its 133 jobs: the whole library as one
compilation (LibraryCompileWorkTests' compilation) for `spirv`, `glsl` and `essl`, with
`--emit-effect --emit-reflection --emit-ir` (and `--emit-listing`); each of the 17 packages'
closure as a `.rvnlib` (`--emit-library`); and each of the 113 `Library/<Package>/<F>.rvn` as
CheckShaders compiles one (`--target spirv --shader <F> --emit-effect --emit-reflection`). Every
job binds the compose slots as LibraryTreeTests does (CheckShaders binds none: its shaders have
no slot, but Pipeline's do; a binding no slot takes is ignored, by both compilers). Each job's
status and both streams are kept, and `--compare <a> <b>` compares two builds file by file.

Run with the C# CLI (`Vixen.Raven.Cli`, Release, built with `--artifacts-path` outside the Vixen
checkout) and with `target/release/raven` (`RAVEN_SPIRV_CROSS` naming the same SPIRV-Cross the
C# loads): **all 7398 files are the same, byte for byte**: 3225 `.rvnfx`, 3225 `.reflect.json`,
3 `.rvnlib` (Core, Geometry, Shading: the other 14 packages are refused by the export checks,
RVN5001/5002/5006/5007/5008, with the same diagnostics), 262 `.spv`, 141 `.glsl`, 141 `.spvasm`,
2 `.ir`, and the 133 statuses, standard outputs and error outputs (55 jobs fail in both, the same
way: 29 files declare no entry point, 11 name a `--shader` the file does not declare, the
whole-library `essl` job is refused by the ES 3.00 gate (RVN4001) and SPIRV-Cross (RVN4002), and
the rest are the refused libraries). The comparison is not a test: it needs `dotnet` and Vixen.

### Timing (phase 6)

`tools/library-build/time-library.py [--runs N] <raven-a> <raven-b>` runs the same jobs with two
executables, taking turns, after one unmeasured run of each, and prints the median wall time and
the median peak resident set size (each child's own, by `wait4`). Not a test. The C# CLI is
`dotnet build -c Release` of `Vixen.Raven.Cli` (an apphost over the JIT, as `dotnet run` and
CheckShaders run it; not ReadyToRun or AOT); the Sable one `sable build --release`
(`opt-level` 3, ThinLTO, the release profile's defaults). macOS, Apple silicon, 10 cores, a shared
machine (load average 4 to 10 while measuring): two runs of 5 each, a few minutes apart.

Medians of each run (run 1 / run 2; load average 4 to 8 during the first, 3 to 12 during the
second):

| Job | C# time | Sable time | Sable/C# time | C# peak RSS | Sable peak RSS |
|---|---|---|---|---|---|
| whole library, one compilation, `spirv` (+ effects, reflection, IR, listings) | 1.312 / 1.237 s | 0.337 / 0.323 s | 0.26 / 0.26 | 328 / 328 MB | 103 / 103 MB |
| whole library, one compilation, `glsl` (+ effects, reflection, IR) | 1.201 / 1.165 s | 0.335 / 0.327 s | 0.28 / 0.28 | 296 / 296 MB | 101 / 101 MB |
| all 132 jobs but `essl` (132 processes, time summed, RSS the largest) | 62.0 / 66.9 s | 7.98 / 8.45 s | 0.13 / 0.13 | 328 / 267 MB | 104 / 105 MB |

The ranges within a run were narrow (whole-library jobs within 0.1 s for C#, 0.03 s for Sable).
The target, within 1.2x of C#, is met by a wide margin: the Sable CLI takes about a
quarter of C#'s time and a third of its memory for one compilation of the whole library, and an
eighth of its time for the build's 132 processes, where .NET's start and JIT (0.17 s for the C# CLI
on `lambert.rvn` alone, against under 0.01 s) are paid per process. So nothing was profiled or
optimised, and no compiler or library gap stands in the way. What this does not say: how C# does
warm, in one long-lived process (a host compiling again and again), which these runs do not
measure.

The counts with `--doc` after phase 6: see "Not done, not verified".

## Conventions (C# → Sable)

- **Names.** Types keep their C# names; methods and properties are lowerCamelCase (`ParseText` →
  `parse`, `GetMessage()` → `message`, `Id` → `id`, `IsMissing` → `isMissing`). A C# name that is a
  Sable keyword gets another (`Location.None` → `Location.nowhere`; locals `package`, `open`,
  `prefix` → `packageDirective`, `opener`, `prefixKind`); a generated slot of that name is written
  in backquotes (`` unit.`package` ``, `` make(`default`: …) ``, `` ifStatement.`else` ``).
  Static descriptors are `public static let` in lowerCamelCase (`SyntaxDiagnostics.syntaxError`).
- **The tree is Sable.Syntax's.** `SyntaxKind` is `RavenKind` (written by `@syntax`; same names,
  other numbers, 0 a list's). A C# red `XSyntax` class is the generated `XSyntax` view (a struct over
  a `SyntaxNode`, `XSyntax.cast(node)`); `SyntaxFactory.X(...)` is `XSyntax.make(...)`, which
  builds a `GreenNode`. The parser builds green nodes throughout and makes no red ones. A view of
  several kinds (`PrefixUnaryExpression`) takes the kind first: `make(.UnaryMinusExpression, ...)`.
  A list slot is always a list (`GreenNode.list([])` when empty), where C# has null.
- **Diagnostics are in a bag, not in the tree**, as in C#: the parser reports where it stands,
  often on a token not yet built, and `MemberReuse` judges a member by the old parse's
  diagnostics around it. `RavenSyntaxTree.diagnostics` has them; the green nodes have none.
- **Offsets are UTF-8 bytes** (Sable.Syntax's), where C# counted UTF-16 units; a `LinePosition`'s
  column counts UTF-16 units, as C#'s and an editor's do. On ASCII text the two agree.
- **C# `SyntaxTree` is `RavenSyntaxTree`**, as Sable.Syntax has a `SyntaxTree` of its own (which
  `RavenSyntaxTree.syntax` gives). `WithChangedText(SourceText)` is `withChangedText`;
  `SourceText.WithChanges` is `withChanges`, `GetChangeRanges` is `changes(since:)`, which gives
  Sable.Syntax `TextChange`s.
- **Partial classes** are a class and `extension`s in files named `Class+Part.sb`
  (`RavenParser+Members.sb`).
- **Doc comments** on every public type, with ```` ```sable ```` examples, which `sable test --doc`
  runs; the C# remarks that explain a defect and its fix are kept, shortened, as comments.
- **Tests** in Sable's style: `@test`, `expect`, `require`, `assertEqual(Text)`, and
  `@test(arguments:)` for the C# theories and for data files (`SnapshotTests` takes the corpus
  from `corpus()`). No test depends on the clock, the network or scheduling; the counts of work
  (`IncrementalParseTests`) are of green nodes, never of time.
- `SPDX-FileCopyrightText: Copyright (c) Rikarin` / `SPDX-License-Identifier: Apache-2.0` at the
  top of every file, as Vixen's.
- **A workaround of a Sable gap** is marked `// GAP: <name>` where it is, and listed below.
- **Symbols and bound nodes are class hierarchies**, as in C# (Sable has single inheritance and
  `open`/`abstract` members). A C# property a subclass overrides is a **method** of the same name
  (`field.type()`, `type.baseType()`, `type.getMembers()`, `expression.constantValue()`,
  `method.parameters()`); one fixed when the symbol is made is a stored property set through
  `init` (`kind`, `name`, `containingSymbol`, `typeKind`, `specialType`, `resourceKind`,
  `methodKind`); a non-virtual C# property stays a property (`isBinding`, `arity`,
  `containingType`). That is the gap `class-property-override`; when it is fixed the methods go
  back to properties.
- **Equality.** C# `==` on a symbol or bound node is reference equality: `===` here. C#'s
  `Equals` (structural for arrays, tuples, buffers, textures, constructed types) is
  `equals(_:)`, with `hashInto(_:)` its hash. A symbol is not itself `Equatable` (gap
  `subclass-key`): a dictionary or set of symbols is keyed by `SymbolKey`, which compares with
  `equals`, so it is keyed as C#'s were; a set of bound nodes by a key of the node's identity.
- **`object` values are `ConstantValue`**, a union (`Bool`, `Int` (I32), `UInt` (U32), `Int64`,
  `UInt64`, `Float` (F32), `Double` (F64), `String`, `Vector`): a literal's, a folded
  expression's, a const's, a permutation value's. `ConstantEvaluator` folds as C# did: integers
  wrap, a division by zero or `int.MinValue / -1` folds to nothing, `System.Convert`'s rounding
  (half to even) and overflow (nothing) for conversions.
- **Diagnostic arguments are strings**: a symbol's `toDisplayString()`, a number's `"\(n)"`, an
  enum's name (C#'s `ToString()`, lower-cased where C# lower-cased it).
- **Locations come from the compilation.** C#'s `node.GetLocation()` asked the node's tree;
  a Sable.Syntax node does not know its tree, so `Compilation.location(of:)` finds the tree by
  the node's root (a node of no tree of the compilation is `Location.nowhere`). `Binder.location`
  forwards to it.
- Keyword clashes: `Conversion.None` is `Conversion.noConversion`, `SymbolInfo.None` and
  `TypeInfo.None` are `.nothing`; locals that C# called `set`, `prefix`, `postfix`, `package`,
  `protocol`, `out` are renamed.
- **`PermutationValues` and `ComposeBindings`** keep C#'s `Parse` (a malformed define traps,
  where C# threw), `TryParse` (`tryParse` gives the values and the message, a tuple), and
  `Create` (`PermutationValues.create` gives an `Outcome`, its error C#'s exception message).
  `GetValueOrDefault(key)` is `value(of:)`.
- **Tests that bind** are in `tests/Raven.Binding/`, one module per C# test class; what they share
  (`compile`, `diagnose`, `assertDiagnostics`, `findType`, `member`, `findNode`, and xUnit's
  asserts as the C# tests use them: `single`, `expectContains`, `assertEqualCs`) is
  `SemanticTestSupport.sb`. A C# test that reads the lowered module, the IR or the generated
  code is not ported (its phase); a test whose binding half stands alone is ported as that half,
  its helper named for what it does (`bindWith` for C#'s `LowerWith` without the lowering), and the
  tests that need lowering are named in a comment where they were.

- **Phase 3: the IR is values, not a class hierarchy.** `IrType` is a union (`.Scalar`, `.Vector`,
  `.Matrix`, `.Array`, `.Struct`, `.Texture`, `.StorageImage`, `.Sampler`, ...) with C#'s equality
  (structural, a struct nominal); `IrInstruction` is a union of one struct per C# instruction class
  (`.Load(IrLoadInstruction)`, ...), `IrStatement` a union (`.Block`, `.Instruction`, `.If`, `.Loop`,
  `.Return`, `.Break`, `.Continue`, `.Discard`), `IrAccess` a union (`.Field`, `.Index`, `.Swizzle`).
  C#'s type patterns are `match`/`if case`; nothing needs the `subclass-key` workaround. What has
  identity is a final class, equal only to itself and hashed by name: `IrStructType`, `IrVariable`,
  `IrFunction`, `IrStream`; `IrBlock`, `IrModule`, `IrShader`, `IrEntryPoint`, `IrBinding` are
  classes too. C#'s scalar singletons are `IrType.float`, `.int`, ... (and the `IrScalarType` enum).
- Phase 3 renames: `module` is a keyword, so a module is `irModule` (and `LoweringResult.irModule`);
  `IrBinding.Set` is `resourceSet`; `IrIfStatement.Else` is `otherwise`; `IrLoopStatement.Continue`
  is `step`; `IrVariable`'s prefix is `sigil`. C#'s `internal` members other modules call
  (`IrFunction.AddLocal`, `IrShader.Add`, ...) are `public` or `package`.
- **Lowering's entry points**: `Lowerer.lower(compilation, bag)` and `lowerWithLinks` as in C#;
  and on the compilation, `compilation.lower(bag)` and `compilation.lowerAndVerify()` (binding,
  lowering and verifier diagnostics with the module), an `extension Compilation` in
  Raven.Lowering, as Raven.Binding cannot name the lowerer.
- `Lowerer`'s symbol-keyed tables are keyed by `SymbolKey` (and `FunctionKey`/`InheritedKey`, C#'s
  tuple keys); C#'s search of `globals` for a variable's field is a second table (`globalFields`).
  C#'s `Emit(result => …)` is `emit(type, { … })`, and the result's id is taken before the closure
  runs, as C#'s was: the ids of a dump are the same.
- **Tests of lowering** are in `tests/Raven.Lowering/`, one module per C# class; a class whose
  binding half phase 2 ported keeps it in `tests/Raven.Binding/` and has its lowering half in
  `tests/Raven.Lowering/<Name>LoweringTests.sb`. `LoweringTestSupport.sb` is C#'s
  LoweringTestBase. A C# test that also checks generated code (phase 4) or reflection (phase 5) is
  ported as its IR half where that stands alone, marked "partial" in a comment by it; each file's
  header names the tests that wait. `ShaderLayoutTests` are in `tests/Raven.Reflection/`.

- **Phase 4: a backend is a `TargetBackend`** (C#'s `ITargetBackend`): `name`, `fileExtension`,
  `generate(irModule, bag)`; `TargetBackends.create("glsl")` makes one by name (matched ignoring
  case; a registered name is kept lower-cased), `register` adds one. `GeneratedSource.binary` is
  `U8[>..]?`. C#'s `internal` emitters and tables are `public` where the tests or another module
  use them (`GlslEmitter`, `GlslTypes`, `GlslIntrinsics`, `SpirvNames`, `SpirvModule.magicNumber`).
  `SpirvTypes` reports RVN4001 into the bag itself, where C# called back into the emitter (that
  would be an ARC cycle); `SpirvOpNames.Of` is `SpirvOp.name`, `SpirvBuiltIns.Of` is
  `SpirvBuiltIn.of` (it traps where C# threw); the unused `SpirvMemorySemantics` is dropped. The
  SPIR-V type cache's keys are C#'s strings, so types are interned in C#'s groups and ids.
- **Tests of code generation** are in `tests/Raven.CodeGen/`: the backends' own classes (`GlslBackendTests`,
  `GoldenGlslTests`, `SpirvBackendTests`, `SpirvNameTests`, `GoldenSpirvTests`,
  `SpirvValidationTests`, `SpirvDifferentialTests` with `SpirvInterface`, `TupleTests`,
  `FloatComparisonTests`, `ConventionTests`), and for a class whose other halves are elsewhere,
  `<Name>CodeGenTests.sb`; a "partial" of phase 3 is finished where it is. `CodeGenTestSupport.sb`
  is C#'s CodeGenTestBase, `SpirvTestSupport.sb` its SpirvTestBase, `ReferenceTools.sb` its
  `FindTool`, `Validate` and ReferenceCompiler.
- **The reference tools** (`spirv-val`, `spirv-dis`, and `glslc` or `glslangValidator`) are found
  on PATH (and `/opt/homebrew/bin`, `/usr/local/bin`), never downloaded, and run through
  `Sable.Process`; a test that needs one is `async` and starts with `try skip(if:
  !validatorAvailable(), validatorMissing)` (or the oracle's), so a runner without it skips with
  the reason. C#'s `Validate` returned silently without the validator, and its "the oracle is
  installed" tests failed; here both skip.

## Departures from C#

Deliberate, and each tested:

- **Phase 6.** SPIRV-Cross's C API is bound as the program runs (`DynamicLibrary.open`, the
  `spvc_*` functions by name, their C signatures; the option, enum and struct values those of
  `spirv_cross_c.h`, checked against Silk.NET's binding of the same library), where C# used
  Silk.NET's binding and loader. The library is looked for as `SpirvCrossTranspiler.candidates()`
  says: the file `RAVEN_SPIRV_CROSS` names, then `libspirv-cross-c-shared` (and `.0`) and
  `libspirv-cross` (`.dylib`, `.so`; on Windows `spirv-cross-c-shared.dll`, `spirv-cross.dll` and
  their `lib` forms) through the system loader, then in `/opt/homebrew/lib` and `/usr/local/lib`.
  `tryLoad()` gives `(loaded, reason)`, C#'s `TryLoad(out reason)`; the reason is the loader's
  for each file tried.
- Without the library, `EsslBackend` reports RVN4002 for each unit with that reason
  (`withoutTheLibraryAUnitIsRefusedWithTheLoadersReason`); C#'s `Cross.GetApi()` threw out of the
  backend. A missing `spirv` backend is `fatalError` with C#'s message, where C# threw.
- `EsslBackend.annotate` ends its lines with `\n` on every platform; C# used
  `Environment.NewLine` (the same on macOS and Linux, `\r\n` on Windows).
- The tests' promise variable keeps C#'s name, `VIXEN_REQUIRE_SPIRV_CROSS`: set to `1` or
  `true`, a test that would skip for want of SPIRV-Cross fails instead. Without
  `glslangValidator` a test that runs it skips with the reason, as phase 4's do; C# failed
  (`theOracleIsInstalledSoThisFileMeansSomething` skips too).
- `CombinedSampler.isFetch` (the pair has no sampler) is new; C# compared `Sampler.Length == 0`.
- **Phase 6.** The command line is parsed by Sable.CommandLine's `ArgumentParser`, not
  System.CommandLine, so what is said of a bad command line is its: `error: '<input>' is
  required`, `error: 'metal' is not a value of '--target': it is one of glsl, spirv`, then the
  usage and `For more information, try '--help'.`, all to the error writer, and the status 2 as in
  C# (`CliTests.aBadCommandLineIsAUsageError`); `--help` is ArgumentParser's help, written to the
  output, status 0 (`helpIsWrittenToTheOutputAndSucceeds`). Everything `CompileDriver` says, and
  every status, is C#'s: checked by running both executables on 21 command lines (every option,
  every error path) and comparing the statuses, both streams and every file written, byte for
  byte; all the same, but for the directory in .NET's full path of a missing reference (below).
- An option given more than once is given as `-D A -D B`; System.CommandLine's
  `AllowMultipleArgumentsPerToken` also took `-D A B`, which ArgumentParser does not (it would make
  the positionals ambiguous). `--target`'s values are checked by ArgumentParser's `choices`, read
  from `TargetBackends.names` as the parser is made, as C#'s `AcceptOnlyFromAmong` was.
- The writers are Sable.Core's `TextWriter` (a `String` in the tests, `StandardOutput` and
  `StandardError` in `main`), passed `inout`, where C# took `TextWriter` objects.
  `RavenCommand.run` takes the environment and whether the error stream is a terminal, so the
  colour rule (`colorIsWelcome`: a terminal, NO_COLOR unset or empty, TERM not `dumb`; never with
  `--no-color`) is tested without a terminal (`colourIsUsedOnlyWhereItIsWelcome`).
- A file that cannot be read or written is reported with Sable.IO's description of the error
  (`'<path>' may not be used so`), where C# printed .NET's exception message; a missing reference
  is .NET's `Could not find file '<full path>'.` (phase 5's message now names the full path, as
  .NET's does). An input's UTF-8 byte order mark is dropped, as `File.ReadAllText` dropped it.

- **Phase 5.** `LibraryIr` (in Raven.Binding, by the cycle above) holds Raven.IR's
  `IrTypeKind`, `IrTextureDimension`, `IrUnaryOp`, `IrBinaryOp`, `IrConversionKind` and
  `IrIntrinsic` as their C# names, which is what the JSON carries; `LibraryIrCodec`'s `IrNames`
  maps them with tables of the cases (Sable cannot list an enum's cases). An unknown name decodes
  as the enum's first case, C#'s default, where C#'s reader refused the file
  (`CompiledLibraryTests.anUnknownIrNameDecodesAsTheFirstCase`).
- C#'s statement and access record classes of `LibraryIr` are the cases of two unions
  (`LibraryIrStatement`, `LibraryIrAccess`); an if's `Else` is `otherwise`, a loop's `Continue`
  `step`, as in `IrStatement`. The JSON is the same (the snapshots).
- The JSON is written by hand (`ReflectionJson`, `CompiledLibraryWriter`) over `DotNetJson`, not
  by reflection over the types; read through Sable.Serialize's parser. A payload or header that
  is not JSON is `ArtefactError` with C#'s prefix ("Compiled library has an unreadable payload: ",
  "Compiled effect has an unreadable header.") and the Sable reader's own reason where C# gave
  System.Text.Json's; a missing optional property takes C#'s default, a missing required one is
  refused, an unknown one ignored, an enum read by name ignoring case or by number
  (`anUnreadablePayloadIsRefused`, `aMissingPropertyTakesCSharpsDefault`,
  `anUnreadableHeaderIsRejected`). C#'s `InvalidDataException` is `ArtefactError`; a file that
  cannot be read or written is `ArtefactError` too (.NET's "Could not find file '<path>'." for a
  missing one, `aMissingFileIsRefusedAsDotNetSaysIt`), where C# threw `IOException`.
- The reflection's and an effect's equality compares array contents; C#'s records compared
  `ImmutableArray`s by reference (`CompiledEffectTests.theWholeReflectionComesBackEqual`).
- `DescriptorSetInfo.Set` and `ParameterInfo.Set` are `resourceSet` (`set` is a keyword); the JSON
  key is still `Set`.
- The library encoder stops with `fatalError` (C#'s message) on a statement it cannot export,
  where C# threw; `LibraryBuilder` refuses those bodies first, so it is not reached.
- A metadata type's container is fixed when its symbol is made (declaring types first), where C#
  attached it afterwards; the result is the same (the snapshots).

- Phase 4: the GLSL oracle is `glslc` where it is installed, as in C#, and otherwise
  `glslangValidator -V --target-env vulkan1.0|vulkan1.2 -S <stage>`, the front end glslc wraps (only
  glslang is installed here). The ES 3.1 refusal the differential tests expect reads the same.
- C#'s golden regeneration (`UPDATE_GOLDEN=1`) is not ported: the golden tests only compare, and
  the goldens stay the C# ones (`tests/fixtures/lambert.*`).

- Offsets are UTF-8 bytes (above).
- A character outside the Basic Multilingual Plane is one scalar to the lexer: an invalid character
  is one diagnostic over its four bytes and one token of trivia, where C# made two of each, one per
  surrogate (`LexerTests.aCharacterOutsideTheBasicPlaneIsOneInvalidCharacter`). It is never part of
  a name, as in C#. None is in the corpus.
- `DiagnosticFormatter` ends lines with `\n` on every platform; C# used the host's line ending.
- Sable.Syntax's `childNodes` does not flatten lists (C#'s `ChildNodes()` did), and its
  `isEquivalent` compares trivia (C#'s `IsEquivalentTo` did not); `SyntaxNavigationTests` says so.
- The Unicode tables are Sable's, not .NET's; categories of characters new in one version and not
  the other could differ.

- `Compilation.getSemanticModel` of a tree that is not the compilation's traps; C# made a model.
- `SemanticModel.getTypeInfo` and `getSymbolInfo` take a `SyntaxNode` (and `getTypeInfo` an
  `ExpressionSyntax`); a token, which C# passed as a node, has overloads that answer nothing.
- A `\u` escape in a string literal that names a lone surrogate is left as written (C# kept the
  UTF-16 unit, which a Sable string cannot hold). A hexadecimal literal's digit that is no hex
  digit counts as 0 (C#'s `Convert.ToInt32(c, 16)` threw); the lexer makes no such literal.
- `ConstantValue` writes a real as .NET's round-trip format does (`1`, `0.5`, `100000000`,
  `4.294967E+09`, `1E-05`, `-0`, `Infinity`): the shortest digits, scientific once the exponent
  passes 9 digits for a float or 17 for a double, or the value is under 0.0001. Phase 2 had only
  dropped `.0`; the IR snapshots found the difference (a constant of the library), and phase 3
  fixed it.
- The symbol graph has cycles (a type and its namespace, a compilation and its semantic models),
  which ARC does not free: a compilation is never released. C# had a garbage collector. A
  host that compiles again and again (hot reload) will want this broken (weak back references),
  which is left for the phase that has such a host.

- An IR constant that is a vector (a `const` field of vector type, never a literal) is printed as
  the `ConstantValue` writes it (`[1, 0.5]`); C# printed the boxed array's type name. None is in
  the corpus or the library.
- An identifier is mangled by `Char.isLetter || isDigit` where C# had `char.IsLetterOrDigit`
  (Unicode decimal digits beyond ASCII would differ; Raven's names are ASCII).
- A call graph with a cycle (`IrFunction.body` holding a call to itself) is an ARC cycle that is
  never freed (the compiler warns S3460 on the type); the binder refuses recursion, so none is
  made, and a module is not freed anyway while its compilation lives (phase 2's note).

Kept although odd, to be the same:

- After a member is reused, the member loop records its reach again as the parser's own
  high-water mark, overwriting the reach `TryReuseMember` had lent it (C#'s `RecordReach` is called
  twice). `RavenParser.parseMemberOfList` does the same.

## The files

### Vixen.Raven

| C# file | Sable | State |
|---|---|---|
| `Diagnostics/SyntaxDiagnostics.cs` | `src/Raven.Diagnostics/SyntaxDiagnostics.sb` | ported |
| `Diagnostics/SemanticDiagnostics.cs` | `src/Raven.Diagnostics/SemanticDiagnostics.sb` | ported (108 descriptors, written from the C# by a script: codes, titles, messages, categories, severities) |
| `Diagnostics/LoweringDiagnostics.cs` | `src/Raven.Diagnostics/LoweringDiagnostics.sb` | ported (11 descriptors) |
| `Diagnostics/BackendDiagnostics.cs` | `src/Raven.Diagnostics/BackendDiagnostics.sb` | ported (3 descriptors) |
| `Diagnostics/LibraryDiagnostics.cs` | `src/Raven.Diagnostics/LibraryDiagnostics.sb` | ported (8 descriptors, RVN5001–5008) |
| `Parsing/RavenLexer.cs` | `src/Raven.Parsing/RavenLexer.sb` | ported |
| `Parsing/RavenParser.cs` | `src/Raven.Parsing/RavenParser.sb`, `RavenParser+Members.sb`, `+Statements.sb`, `+Expressions.sb` | ported |
| `Parsing/RavenTokenKind.cs` | `src/Raven.Parsing/RavenTokenKind.sb` | ported |
| `Parsing/ReuseContext.cs` | `src/Raven.Parsing/MemberReuse.sb` (`ReuseContext`) | ported |
| `Syntax/Syntax.xml`, `Syntax.xsd` | `src/Raven.Syntax/Raven.sb` | ported (the XSD dropped: `@syntax` checks the description) |
| `Syntax/SyntaxKind.cs` | `RavenKind`, written by `@syntax` from `Raven.sb` | ported (`None` dropped; `ListKind` is a list's 0) |
| `Syntax/SyntaxFacts.cs` | `src/Raven.Syntax/SyntaxFacts.sb` | ported (and `isPredefinedType`) |
| `Syntax/SyntaxTree.cs` | `src/Raven.Parsing/RavenSyntaxTree.sb`, `MemberReuse.sb` | ported (`Encoding` dropped: text is UTF-8) |
| `Syntax/SyntaxFactory.cs` | `src/Raven.Syntax/SyntaxFactory.sb` | ported (`Literal(long/double)`: a literal token of the text; no value) |
| `Syntax/NameColonSyntax.cs` | `SyntaxFactory.nameColon` | ported |
| `Syntax/RavenSyntaxExtensions.cs` | `SyntaxToken.ravenKind`, `SyntaxNode.ravenKind` in `SyntaxFacts.sb` | ported |
| `Syntax/RavenSyntaxNode.cs` | the generated views (`kind`) and `RavenVisitor` | dropped: Sable.Syntax's views and visitor do it |
| `Syntax/SyntaxVisitor.cs` | `RavenVisitor`, written by `@syntax` | dropped: generated |
| `Syntax/SyntaxRewriter.cs` | — | not yet: nothing in the compiler uses it; Sable.Syntax's `SyntaxNode.replacing(with:)` rebuilds a path, and a rewriter can come with the first user |
| `Syntax/InternalSyntax/` (the generator's output) | written by `@syntax` | dropped: generated |
| `ParseOptions.cs` | `src/Raven.Parsing/RavenSyntaxTree.sb` (`ParseOptions`) | ported |
| `Compilation.cs` | `src/Raven.Binding/Compilation.sb`; `src/Raven.Lowering/Compilation+Lowering.sb` | ported: declarations, diagnostics, entry points, the recursion and GLSL-name checks, `location(of:)`; the lowering entry points (phase 3: `lower`, `lowerAndVerify`, beside C#'s `Lowerer.Lower`); references (phase 5: `create(_, references:, _)` and the overload with values and bindings, `references`, `getReferencedTypes()`, `metadata`, RVN5003 and RVN5005) |
| `ComposeBindings.cs`, `PermutationValues.cs` | `src/Raven.Binding/PermutationValues.sb` | ported |
| `RavenReference.cs` | `src/Raven.Binding/RavenReference.sb` | ported (phase 5) |
| `SemanticModel.cs`, `SymbolInfo.cs` | `src/Raven.Binding/SemanticModel.sb` | ported (`getBoundBodies`, `getBoundNode` public, as lowering and the tests use them) |
| `Symbols/Symbol.cs`, `SymbolKind.cs`, `TypeKind.cs`, `TypeSymbol.cs`, `NamedTypeSymbol.cs` | `src/Raven.Binding/Symbols/Symbol.sb` | ported |
| `Symbols/PrimitiveTypeSymbol.cs`, `BuiltInNamedTypeSymbol.cs`, `ErrorTypeSymbol.cs`, `ArrayTypeSymbol.cs`, `TupleTypeSymbol.cs`, `SequenceTypeSymbol.cs`, `BufferTypeSymbol.cs`, `SampledTextureTypeSymbol.cs`, `StorageImageTypeSymbol.cs`, `ConstructedNamedTypeSymbol.cs`, `TypeParameterSymbol.cs`, `TypeMap.cs` | `src/Raven.Binding/Symbols/TypeSymbols.sb` | ported (swizzles cached in a plain dictionary: nothing here is shared between threads) |
| `Symbols/FieldSymbol.cs`, `PropertySymbol.cs`, `MethodSymbol.cs`, `ParameterSymbol.cs`, `LocalSymbol.cs` | `src/Raven.Binding/Symbols/MemberSymbols.sb` | ported |
| `Symbols/SubstitutedSymbols.cs` | `src/Raven.Binding/Symbols/SubstitutedSymbols.sb` | ported |
| `Symbols/NamespaceSymbol.cs` | `src/Raven.Binding/Symbols/NamespaceSymbol.sb` | ported (`replaceType` in phase 5) |
| `Symbols/SpecialType.cs`, `ShaderStage.cs` (with `WorkgroupSize`, `ResourceKind`, `ResourceSet`), `InterpolationMode.cs`, `CacheKeyTypes.cs` | `src/Raven.Binding/Symbols/SpecialType.sb` | ported (`IsCacheKeyType` is `SpecialType.isCacheKeyType`) |
| `Symbols/Conversion.cs`, `Conversions.cs` | `src/Raven.Binding/Symbols/Conversions.sb` | ported |
| `Symbols/BuiltInTypes.cs` | `src/Raven.Binding/Symbols/BuiltInTypes.sb` | ported (a resource's methods are made on first use rather than in a static constructor) |
| `Symbols/Intrinsics.cs` | `src/Raven.Binding/Symbols/Intrinsics.sb` | ported (overloads in C#'s order) |
| `Symbols/ImageFormats.cs`, `StageBuiltIns.cs` | `src/Raven.Binding/Symbols/ImageFormats.sb`, `StageBuiltIns.sb` | ported |
| `Symbols/Source/*.cs` (9 files) | `src/Raven.Binding/Symbols/Source/`: `DeclarationFacts.sb`, `TypeDeclarationInfo.sb` (with `ConstraintResolution`, `SuppliedValue`), `SourceFieldSymbol.sb` (with `SourceEnumMemberSymbol`), `SourceMethodSymbol.sb` (with the parameter, property and value-parameter symbols), `SourceNamedTypeSymbol.sb` and `+Validation.sb` | ported |
| `Symbols/Metadata/*.cs` (3 files) | `src/Raven.Binding/Symbols/Metadata/`: `MetadataLoader.sb` (with `MetadataScope`), `MetadataNamedTypeSymbol.sb`, `MetadataMembers.sb` | ported (phase 5) |
| `Binding/Binder.cs`, `Binders.cs`, `Binders.ImportBinder.cs`, `BindingContext.cs` | `src/Raven.Binding/Binding/Binder.sb` | ported |
| `Binding/Binder.Types.cs`, `.Conversions.cs` (with `.Operators.cs`), `.Expressions.cs`, `.Invocations.cs`, `.Statements.cs` (with `.Remainders.cs`) | `src/Raven.Binding/Binding/Binder+Types.sb`, `+Conversions.sb`, `+Expressions.sb`, `+Invocations.sb`, `+Statements.sb` | ported |
| `Binding/BoundNode.cs`, `BoundKind.cs`, `BoundExpressions.cs`, `BoundStatements.cs`, `BoundBody.cs`, `OperatorKind.cs` | `src/Raven.Binding/Binding/BoundNodes.sb` | ported (public: lowering is another module) |
| `Binding/ConstantEvaluator.cs`, `FlowAnalysis.cs`, `RecursionCheck.cs`, `LiteralParser.cs` | `src/Raven.Binding/Binding/` of the same names | ported |
| `IR/IrType.cs` | `src/Raven.IR/IrType.sb` | ported (a union; departures) |
| `IR/IrValue.cs` | `src/Raven.IR/IrValue.sb` (`IrValue`, `IrVariable`, `IrAccess`, `IrPlace`) | ported |
| `IR/IrInstruction.cs` | `src/Raven.IR/IrInstruction.sb` | ported (unions of structs; `IrBlock.instructions()` added, the walk every pass did) |
| `IR/IrFunction.cs`, `IrModule.cs` | `src/Raven.IR/IrFunction.sb` | ported |
| `IR/IrShader.cs` | `src/Raven.IR/IrShader.sb` | ported |
| `IR/IrOp.cs`, `IrIntrinsic.cs` | `src/Raven.IR/IrOp.sb` (and `IrAtomicOp`), `IrIntrinsic.sb` | ported |
| `IR/IrPrinter.cs`, `IrVerifier.cs`, `IrCapabilities.cs` | `src/Raven.IR/` of the same names | ported |
| `CodeGen/CallGraph.cs` | `src/Raven.IR/CallGraph.sb` | ported (into Raven.IR, above) |
| `Lowering/Lowerer.cs` | `src/Raven.Lowering/Lowerer.sb`, `Lowerer+Stages.sb` (its stage resolution and checks) | ported |
| `Lowering/Lowerer.Types.cs`, `.Statements.cs`, `.Expressions.cs`, `.Inheritance.cs` | `src/Raven.Lowering/Lowerer+Types.sb`, `+Statements.sb`, `+Expressions.sb`, `+Inheritance.sb` | ported |
| `Lowering/Lowerer.Linking.cs` | `src/Raven.Lowering/Lowerer+Linking.sb` (`ReferenceLink`, `UniqueNames`); the imported tables in `Lowerer.sb` | ported (phase 5) |
| `Lowering/Monomorphiser.cs`, `ImportPruner.cs`, `LoweringResult.cs` | `src/Raven.Lowering/` of the same names | ported |
| `Reflection/ShaderLayout.cs` | `src/Raven.Reflection/ShaderLayout.sb` | ported (phase 3, for lowering's push-constant check) |
| `CodeGen/ITargetBackend.cs`, `ImageAccess.cs` | `src/Raven.CodeGen/TargetBackend.sb`, `ImageAccess.sb`; `TargetBackends` in `src/Raven.CodeGen.Targets/TargetBackends.sb` | ported |
| `CodeGen/Glsl/*.cs` (6 files) | `src/Raven.CodeGen.Glsl/` of the same names | ported; `GlslBuiltIns`'s set of names is `src/Raven.Binding/Symbols/GlslBuiltIns.sb` (phase 2: the binder reports a name that collides, RVN2142), and nothing more of it was needed |
| `CodeGen/Spirv/*.cs` (11 files) | `src/Raven.CodeGen.Spirv/` of the same names (`SpirvEmitter.Instructions.cs` is `SpirvEmitter+Instructions.sb`) | ported |
| `Reflection/BindingPlan.cs`, `StreamPlan.cs`, `StageInterface.cs` | `src/Raven.Reflection/` of the same names | ported (phase 4, as the backends read them) |
| `Reflection/RavenReflection.cs`, `ReflectionBuilder.cs` | `src/Raven.Reflection/` of the same names | ported (phase 5; `ShaderStages` is a `@flags` enum whose `name` is .NET's `Enum.ToString`) |
| `Artefacts/CompiledEffect.cs`, `CompiledEffectFormat.cs` | `src/Raven.Artefacts/` of the same names; the reflection's JSON in `ReflectionJson.sb` | ported (phase 5) |
| `Artefacts/CompiledLibrary.cs`, `CompiledLibraryFormat.cs`, `LibraryIr.cs` | `src/Raven.Binding/Artefacts/` of the same names | ported (phase 5; in Raven.Binding by the cycle, the layout) |
| `Artefacts/LibraryIrCodec.cs` | `src/Raven.Lowering/LibraryIrCodec.sb` | ported (phase 5; `IrNames` maps the IR's enums to their names) |
| `Artefacts/LibraryBuilder.cs` | `src/Raven.Artefacts/LibraryBuilder.sb` | ported (phase 5) |
| `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt` | — | dropped: Sable's access levels are the API |

Every file of `Vixen.Raven` is ported but `Syntax/SyntaxRewriter.cs` (above).

### Vixen.Raven.Transpile

| C# file | Sable | State |
|---|---|---|
| `GlslDialect.cs` | `src/Raven.Transpile/GlslDialect.sb` (`version`, `describe()`) | ported |
| `TranspiledShader.cs` | `src/Raven.Transpile/TranspiledShader.sb` (`CombinedSampler`, `TranspiledShader`) | ported |
| `SpirvCrossTranspiler.cs` | `src/Raven.Transpile/SpirvCrossTranspiler.sb` (`SpirvCrossError`, `SpirvCrossTranspiler`, and the bound API, `SpirvCross`) | ported (bound at run time; departures) |
| `EsslBackend.cs` | `src/Raven.Transpile/EsslBackend.sb` | ported (`Refuses` and `Annotate` as C#'s) |
| `Vixen.Raven.Transpile.csproj` | — | dropped: no package; the library is found at run time |

### Vixen.Raven.Transpile.Tests

| C# test | Sable | State |
|---|---|---|
| `CrossCompilationTests` | `tests/Raven.Transpile/CrossCompilationTests.sb` | ported, every test (11), and `withoutTheLibraryAUnitIsRefusedWithTheLoadersReason` new |
| `CrossCompilerRequirement` | `tests/Raven.Transpile/CrossCompilerRequirement.sb` (`requireSpirvCross()`) | ported |
| `EsslOracle` | `tests/Raven.Transpile/EsslOracle.sb` (`validator()`, `validate`), over `ReferenceTools` | ported |
| — | `tests/Raven.Transpile/EsslSnapshotTests.sb` | new: the C# essl target as oracle (the essl snapshots) |

### Vixen.Raven.Cli

| C# file | Sable | State |
|---|---|---|
| `ExitCode.cs`, `CompileRequest.cs`, `CompileDriver.cs`, `RavenCommand.cs` | `src/Raven.Cli/` of the same names | ported (phase 6; `RavenCommand.create` registers the `essl` target, `EsslBackend.register()`, as C#'s did) |
| `Program.cs` | `src/bin/raven.sb` | ported |
| `Vixen.Raven.Cli.csproj` | `package.sb`'s `targets:` | ported |
| — (Vixen's `build/Build.Shaders.cs`, CheckShaders, compiles shaders with the CLI) | `tools/library-build/build-library.py`, `time-library.py` | new: the whole library built with a `raven`, two builds compared, two `raven`s timed (above) |

### Vixen.Core.Syntax

| C# file | Sable | State |
|---|---|---|
| `InternalSyntax/GreenNode.cs`, `SyntaxToken.cs`, `SyntaxTrivia.cs`, `SyntaxList.cs` | Sable.Syntax `GreenNode` | in Sable.Syntax |
| `SyntaxNode.cs`, `SyntaxToken.cs`, `SyntaxTrivia.cs`, `SyntaxNodeOrToken.cs`, `SyntaxListNode.cs` | Sable.Syntax `SyntaxNode`, `SyntaxToken`, `SyntaxTrivia`, `SyntaxElement` | in Sable.Syntax |
| `SyntaxList.cs`, ``SyntaxList`1.cs``, `SeparatedSyntaxList.cs` | Sable.Syntax `SyntaxList`, `SeparatedSyntaxList`, `SyntaxTokenList` | in Sable.Syntax |
| `SyntaxKinds.cs` | `GreenNode.listKind` | in Sable.Syntax |
| `ISyntaxTree.cs` | Sable.Syntax `SyntaxTree`; `RavenSyntaxTree` | in Sable.Syntax / ported |
| `Text/TextSpan.cs`, `Text/TextChange.cs` | Sable.Syntax `TextSpan`, `TextChange` | in Sable.Syntax (`TextChangeRange` is a `TextChange`: its new text, not only its length) |
| `Text/SourceText.cs` | `src/Raven.Text/SourceText.sb` | ported |
| `Text/LinePosition.cs` | `src/Raven.Text/LinePosition.sb` | ported |
| `Diagnostics/Diagnostic.cs`, `DiagnosticBag.cs`, `DiagnosticDescriptor.cs`, `DiagnosticSeverity.cs`, `Location.cs` | `src/Raven.Diagnostics/Diagnostic.sb` | ported |
| `Diagnostics/DiagnosticFormatter.cs` | `src/Raven.Diagnostics/DiagnosticFormatter.sb` | ported |
| `Parsing/SyntaxParser.cs` | `RavenParser` (its token stream: `advance`, `peek`, `resetTo`, `resumeAt`, `splitCurrentToken`, the reach) | ported, into the parser |
| `Parsing/LexedToken.cs` | `src/Raven.Parsing/LexedToken.sb` | ported (the flags are two `Bool`s) |
| `Parsing/SlidingTextWindow.cs` | `RavenLexer` (its window over the UTF-8 bytes) | ported, into the lexer |
| `Parsing/Blender.cs`, `ReuseCandidate.cs` | `src/Raven.Parsing/MemberReuse.sb`, on Sable.Syntax's `SyntaxReuse` | ported |
| `ExceptionUtilities.cs` | — | dropped: `precondition` and `fatalError` |

### Vixen.Raven.Tests

| C# test | Sable | State |
|---|---|---|
| `GoldenSyntaxTests` (+ `SyntaxDumper`) | `tests/Raven.Parsing/GoldenSyntaxTests.sb` (`goldenDump`) | ported |
| `LexerDifferentialTests`, `ParserDifferentialTests`, `Oracle/` | `SnapshotTests`, `MutantTests` | replaced (the C# parser is the oracle) |
| `ParserTests`, `ExpressionPrecedenceTests`, `ElseIfTests` (syntax) | `tests/Raven.Parsing/ParserTests.sb` | ported |
| `RecoveryTests`, `RoundTripTests`, `LineBreakTests`, `NestedGenericTests`, `RemovedConstructsTests` (syntax) | `tests/Raven.Parsing/RecoveryTests.sb` | ported |
| `SyntaxNavigationTests`, `RedTreeTests` | `tests/Raven.Parsing/SyntaxNavigationTests.sb` | ported (adapted to Sable.Syntax's red tree) |
| `IncrementalParseTests`, `IncrementalParseWorkTests` | `tests/Raven.Parsing/IncrementalParseTests.sb` | ported, with `aReparseMakesNodesForTheEditNotForTheFile` |
| `DiagnosticsTests`, `DiagnosticFormatterTests` | `tests/Raven.Diagnostics/DiagnosticsTests.sb` | ported (but for the parts that bind) |
| `GreenNodeTests` | `tests/Raven.Syntax/SyntaxTests.sb` | ported, over Raven's kinds |
| — | `tests/Raven.Parsing/LexerTests.sb` | new: the lexer by itself |
| `GoldenFileTests` | — | dropped: the C# snapshot helper's own tests |
| The parts of `RemovedConstructsTests`, `LineBreakTests`, `RecoveryTests`, `RoundTripTests`, `DiagnosticFormatterTests` that bind | `tests/Raven.Binding/SyntaxBindingTests.sb` | ported |
| The parts of `ElseIfTests` and the others above that lower or emit | `tests/Raven.Lowering/ElseIfTests.sb` | what lowers ported in phase 3 (the tests table below); what emits ported in phase 4 (`tests/Raven.CodeGen/ElseIfCodeGenTests.sb`) |
| `BindingTests`, `SymbolTests`, `SemanticModelTests`, `FlowAnalysisTests`, `ModifierAndConstraintTests`, `ShaderSemanticsTests`, `SemanticDiagnosticsTests` | `tests/Raven.Binding/` of the same names | ported, every test |
| `TypeSystemTests`, `EnumValueTests` | `tests/Raven.Binding/TypeSystemTests.sb` | ported, every test |
| `NegativeDiagnosticTests` | `tests/Raven.Binding/NegativeDiagnosticTests.sb` (78), `tests/Raven.Lowering/NegativeDiagnosticLoweringTests.sb` (13) | 91 of 91 ported (the two that build a library in phase 5) |
| `PermutationTests`, `ComposeTests`, `ValueParameterTests`, `ComputeTests`, `SizedArrayTests`, `WritableResourceTests`, `InOutTests`, `AtomicTests`, `GroupSharedTests`, `Int64Tests`, `ConstructorTests` | binding halves in `tests/Raven.Binding/<Class>.sb`; lowering halves in `tests/Raven.Lowering/<Name>LoweringTests.sb` | the tests that bind or lower ported (with `onlyKeysThatWereReadAreReportedAsUsed`, `aReadValueParameterIsReportedAsUsed`, and three phase 2 missed: ComposeTests' `assigningToASlotIsRejectedWithAReason`, ConstructorTests' `thePositionalFormIsChecked`, WritableResourceTests' `theParticlePassKeepsItsArithmeticBindingFree`); those that generate code, reflect or build a library wait, each file's header names them |
| `LoweringTests`, `LoweringDiagnosticsTests`, `SourceOrderTests`, `ShortCircuitTests`, `ImplicitLodTests`, `CapabilityTests` | `tests/Raven.Lowering/` of the same names | ported, every test |
| `MonomorphisationTests`, `IrVerifierTests`, `InheritanceTests`, `NoContractionTests` | `tests/Raven.Lowering/` of the same names | ported, every test (what generates code in phase 4, `tests/Raven.CodeGen/`; A_library_whose_struct_table_holds_a_cycle_is_refused and ALibraryCarriesTheFlagAcross in phase 5) |
| `ShaderLayoutTests` | `tests/Raven.Reflection/ShaderLayoutTests.sb` | ported, every test |
| `GoldenIrTests` | `tests/Raven.Lowering/GoldenIrTests.sb` | ported (and `IrSnapshotTests`, new: the C# lowerer as oracle) |
| `StreamTests`, `InterpolationTests`, `RenderTargetTests`, `DiscardTests`, `ComposeInterfaceTests`, `SharedBindingTests`, `DynamicOffsetTests`, `PushConstantTests`, `MaterialRecordTests`, `DescriptorSetTests` | `tests/Raven.Lowering/` of the same names | ported, every test: what binds or lowers in phases 2–3, what generates code in phase 4 (below), what reflects or builds a library in phase 5 (the partials finished in place) |
| `StageBuiltInTests`, `BindlessTextureTests`, `TextureIntrinsicTests`, `SampleGradTests` | `tests/Raven.Binding/` of the same names | the binding halves; the code generation (phase 4) and reflection (phase 5) halves in `tests/Raven.CodeGen/<Name>CodeGenTests.sb` |
| `StorageImageTests`, `SampledTextureTests`, `DepthTextureTests`, `BitCastTests`, `RayQueryTests` | `tests/Raven.Lowering/` of the same names | ported, every test (code generation in phase 4, below; reflection in phase 5) |
| `UnprovenDiagnosticTests`, `OperatorOverloadTests`, `SwitchTests`, `ElseIfTests` (its lowering) | `tests/Raven.Lowering/` of the same names | ported (the backend tests in phase 4); `everyDeclaredDescriptorHasARaiseSite` covers every descriptor, LibraryDiagnostics' since phase 5 |
| `ReadmeExampleTests`, `LibraryExampleTests`, `LibraryTreeTests` | `tests/Raven.Lowering/` of the same names | ported (most as their IR halves; the GLSL-only ones in phase 4; LibraryTreeTests' five references tests, `.rvnlib`, in phase 5; ReadmeExampleTests' stream, compute, atomic and group-shared examples in phase 6, with README.md's `### Compute`, `### Workgroup-shared memory`, `### Atomics` and `### Streams` copied from Vixen's) |
| `GlslBackendTests`, `GoldenGlslTests`, `SpirvBackendTests`, `SpirvNameTests`, `GoldenSpirvTests`, `SpirvValidationTests`, `SpirvDifferentialTests` (+ `SpirvInterface`), `FloatComparisonTests` | `tests/Raven.CodeGen/` of the same names | ported (phase 4), every test |
| `TupleTests`, `ConventionTests` | `tests/Raven.CodeGen/` of the same names | ported, every test (the two that reflect in phase 5) |
| The code generation halves of the classes above (phase 4) | `tests/Raven.CodeGen/<Name>CodeGenTests.sb`, and the phase 3 "partial" tests finished where they are | every test ported: what needs only generated code or the plans in phase 4; what reflects (24 tests, 14 partials finished) or builds or references a library (17 cases) in phase 5 |
| `DiagnosticCoverageTests` | — | not ported: it checks the whole C# suite's numbers and documents this repository does not have |
| `ReflectionTests`, `LibraryReflectionTests` | `tests/Raven.Reflection/` of the same names (`ReflectionTestSupport.sb` what they share) | ported, every test (29, 5); LibraryReflectionTests compares every `Library/**/*.reflect.json` |
| `CompiledEffectTests`, `CompiledLibraryTests` | `tests/Raven.Artefacts/` of the same names (`ArtefactTestSupport.sb` what they share) | ported, every test (18 and 2 new; 24 and 4 new, of the departures) |
| — | `tests/Raven.Artefacts/ReflectionSnapshotTests.sb`, `LibrarySnapshotTests.sb` | new: the C# reflection and artefact writers as oracle (the artefact snapshots) |
| `CliTests` | `tests/Raven.Cli/CliTests.sb` | ported (phase 6), every test (`theEsslTargetIsRegisteredAndWritesGles` skips, with the loader's reason, without SPIRV-Cross); in process through `RavenCommand.run` and `CompileDriver.run` with strings for the writers, each in its own temporary directory; and 7 new: the colour rule, every option reaching the request, `--help`, `--shader`, `--capabilities` and a bad define, a named file's effect, reflection and IR, and `theBuiltExecutableRunsTheCommand`, which runs `target/<profile>/raven` as a child process and skips, saying so, when it is not built or is older than `src/` (`sable test` does not build it) |
| `LibraryCompileWorkTests` | `tests/Raven.Cli/LibraryCompileWorkTests.sb` | ported (phase 6), both tests: SSA values against green nodes (each counted once, by identity), never time. The library here is 28 485 values against 210 379 nodes, 0.135 a node (C#'s comment said 28 276 against 184 915 when it was written; the trees here have more nodes for the same text, a list slot always being a list, conventions above) |

The C# tests use `Vixen.Fuzz`'s raven target, which is not ported; its findings are rows of the
tests above.

The six phase 1 syntax classes were checked case by case against their C# (phase 6): C# methods
(cases) → Sable tests (cases).

| C# class | C# | Sable | Where |
|---|---|---|---|
| `RemovedConstructsTests` | 18 (62) | 12 (64) | `RecoveryTests` (the nine methods that only parse as two theories, the interpolation tests' parse halves as `anInterpolatedStringIsOneInvalidCharacter`), `SyntaxBindingTests` (the eight that bind) |
| `LineBreakTests` | 5 (13) | 5 (13) | `RecoveryTests` (the parse and trivia facts as one), `SyntaxBindingTests.breakingASignatureDoesNotChangeIt` |
| `RoundTripTests` (with `Example1RoundTripTests`) | 7 (87) | 5 (87) | `RecoveryTests` (the three fixture facts as one theory), `SyntaxBindingTests.anAttributedBlockIsToldItsAttributesDoNothing` |
| `DiagnosticFormatterTests` | 10 (10) | 11 (13) | `DiagnosticsTests` (and a parse-only `aRunOfDiagnosticsIsSeparatedByABlankLine`; `aSeverityHasAColourOfItsOwn` also checks Hidden), `SyntaxBindingTests.aRunOfDiagnosticsIsSeparatedByABlankLine` |
| `ExpressionPrecedenceTests` | 9 (9) | 9 (15) | `ParserTests` (the ladder a theory, with `\|`/`^` and `<<` rows of its own) |
| `NestedGenericTests` | 4 (13) | 4 (13) | `RecoveryTests` |

Every C# case has its counterpart but one, added then: `RoundTripTests`' `struct Widget` round trip.

## Candidates for Sable.Syntax

What Raven needed of `Vixen.Core.Syntax` and Sable.Syntax lacks, ported into this package for now:

- **The diagnostics model** (`Raven.Diagnostics`): `Diagnostic`, `DiagnosticDescriptor` (a code, a
  message with holes, a category, a severity), `DiagnosticSeverity`, `DiagnosticBag`, `Location`,
  `DiagnosticFormatter`. Sable.Syntax's `SyntaxDiagnostic` is a code, a message and a span, kept in
  the tree; a compiler's later phases report outside any tree and want descriptors and severities.
- **`SourceText`** (`Raven.Text`): a text with its line index and its edit history, so that a
  reparse can ask what changed (`withChanges`, `changes(since:)`), and line and column in UTF-16
  units. Sable.Syntax's `SyntaxTree` has the line index (columns in scalars) but not the history.
- **`LinePosition` and `LinePositionSpan`**.
- **A token stream for a hand-written parser** (C#'s `SyntaxParser`, `LexedToken`): lookahead over
  a list of tokens with trivia, mark and reset, a high-water mark of what the parse looked at, and
  splitting a token (`>>`). Here inside `RavenParser`; VXML and VCSS would want the same.
- **Reuse that is judged by more than the span** (C#'s `Blender`): `MemberReuse` adds to
  `SyntaxReuse` how far a node's parse looked past its end (its reach), the old tokens compared with
  the new ones up to the next visible token (characters no edit touched may lex otherwise), the
  loop that made the node (`ReuseContext`), and diagnostics kept outside the tree. `SyntaxReuse`
  could take a node's reach and a lexing check.
- **Equivalence that ignores trivia** (C#'s `IsEquivalentTo`): Sable.Syntax's `isEquivalent`
  compares trivia too. `SyntaxNavigationTests.sayTheSame` is the one use.
- **A token's value** (C#'s `SyntaxToken.Value`, `ValueText`): not needed by the parser, which
  makes no values; the binder parses a literal's text (`LiteralParser`, ported in phase 2).

## Compiler and stdlib gaps

Each is worked around where it is used, marked `// GAP: <name>`.

### `array-literal-implicit-members`

An array literal with no type from its context does not take its first element's type for the
implicit members after it.

```sable
enum Level: U8 {
    Low
    High
}

fn count() -> Int {
    return [Level.Low, .High].map({ $0 == .Low ? 1 : 2 }).count
}
```

```
error[S3021]: cannot infer what '.High' refers to here
```

Used: `tests/Raven.Diagnostics/DiagnosticsTests.sb`, `severitiesAreInOrderAndNamed` (the literal
is given a type: `let severities: DiagnosticSeverity[>..] = [...]`; undo by inlining it).

### `class-property-override`

An overriding property is not dispatched through the dynamic type once a class is in between
(or when it is written `=> expr`): the base's runs. An abstract property does not lower at all.

```sable
public open class QBase {
    public init() { }
    public open var q: String {
        get {
            return "base"
        }
    }
}
public abstract class QMid: QBase { }
public final class QDer: QMid {
    public override init() {
        super.init()
    }
    public override var q: String {
        get {
            return "derived"
        }
    }
}
fn read() -> String {
    let b: QBase = QDer()
    return b.q          // "base"
}
public abstract class T {
    public abstract var kind: Int { get }
}
```

```
(no diagnostic: `read()` returns "base")
error[S7000]: SIL lowering does not handle the property 'kind' of 'T' yet
```

Used: throughout the symbol, bound-node and binder hierarchies, each marked once at its root
(`src/Raven.Binding/Symbols/Symbol.sb`, `Binding/BoundNodes.sb`, `Binding/Binder.sb`): every
member a C# subclass overrides is a method (`type()`, `getMembers()`, `baseType()`,
`interfaces()`, `typeParameters()`, `typeArguments()`, `originalDefinition()`, `isStatic()`,
`declaringSyntax()`, `toDisplayString()`, the `FieldSymbol`/`ParameterSymbol`/`MethodSymbol`
flags, `BoundExpression.type()`/`constantValue()`/`symbol()`, `BoundNode.children()`, the
binders' `context()`/`containingType()`/`containingMember()`/`returnType()`/`isInLoop()`). Undo:
make each a property, `override var` in the subclasses, and drop the `()` at the call sites.

### `override-hides-overload`

Overriding one overload of a method hides the others the base class declares.

```sable
public open class B {
    public init() { }
    public open fn members() -> Int[>..] { return [] }
    public open fn members(_ name: String) -> Int[>..] { return members() }
}
public final class D: B {
    public override init() { super.init() }
    public override fn members() -> Int[>..] { return [1] }
}
fn f() -> Int { return D().members("x").count }
```

```
error[S3007]: 'members' cannot be called with these arguments: it takes 0 arguments, and this passes 1
```

Used: `src/Raven.Binding/Symbols/TypeSymbols.sb`, the nine `getMembers` overrides marked there
(`PrimitiveTypeSymbol`, `BuiltInNamedTypeSymbol`, `ArrayTypeSymbol`, `TupleTypeSymbol`,
`BufferTypeSymbol`, `SampledTextureTypeSymbol`, `StorageImageTypeSymbol`,
`ConstructedNamedTypeSymbol`, `TypeParameterSymbol`) each also override the other overload,
forwarding to what the base does. Undo: delete them.

### `super-inherited-member`

`super.m()` does not find a member the superclass inherits rather than declares.

```sable
public open class A {
    public init() { }
    public open fn m() -> Int { return 1 }
}
public open class B: A { }
public final class C: B {
    public override fn m() -> Int { return super.m() + 1 }
}
```

```
error[S2002]: 'B' has no member named 'm'
```

Used: the same nine overrides in `src/Raven.Binding/Symbols/TypeSymbols.sb` (marked with
`override-hides-overload`) do what `TypeSymbol`'s method does (`TypeSymbol.named(getMembers(),
name)`, or `[]`) instead of calling `super`. Undo: `return super.getMembers(name)`.

### `subclass-key`

A class's `Equatable` and `Hashable`, declared on a base class, do not reach its subclasses: `==`
is not found for two values of a subclass, a dictionary keyed by a subclass fails SIL
verification, and under `SABLE_GENERICS=unspecialised` so does every generic that compares a
subclass's values through the conformance (`Optional`'s `==`, which `x == none` of a `Local?`
may reach, and an array's).

```sable
public open class Symbol: Equatable, Hashable {
    public init() { }
    public operator == (lhs: Symbol, rhs: Symbol) -> Bool { return lhs === rhs }
    public fn hash(into hasher: inout Hasher) { }
}
public final class Local: Symbol { }
fn f(_ a: Local, _ b: Local) -> Bool {
    var seen: [Local: Int] = [:]
    seen[a] = 1
    return a == b
}
```

```
error[S3009]: '==' is not defined for 'Local' and 'Local'
internal error: SIL verification failed: @Sable.Core.Dictionary.find$by$_$_$of$Local$Int bb12: apply passes (Local, Local) to (Symbol, Symbol) -> Bool
(unspecialised) internal error: SIL verification failed: @Sable.Core.Optional.==$of$Local bb6: apply passes (Local, Local) to (Symbol, Symbol) -> Bool
```

Used: `Symbol` and `BoundNode` are not `Equatable` or `Hashable`; `SymbolKey`
(`src/Raven.Binding/Symbols/Symbol.sb`, marked) keys every dictionary and set of symbols
(`TypeSymbol.typeAndBases`; `Binding/Binder+Expressions.sb`, the user-defined operators' `seen`;
`Binding/Binder+Statements.sb`, the remainder check's `held`; `Binding/FlowAnalysis.sb`'s
`assigned`; `Symbols/Source/SourceNamedTypeSymbol+Validation.sb`'s layout `visited` and `seen`),
`CallNode` compares its member with `equals` by hand and `BoundNodeKey` keys the recursion
check's sets of bound nodes (`Binding/RecursionCheck.sb`, marked). Undo: `Symbol: Equatable,
Hashable` (its `==` calling `equals`), `BoundNode` by identity, and the collections keyed by
the symbols themselves, by the subclass where C# was.

### `optional-class-upcast`

An optional of a subclass does not convert to an optional of its base; `as Base?` type-checks
but fails SIL verification.

```sable
public open class Base { public init() { } }
public final class Derived: Base { public override init() { super.init() } }
fn maybe() -> Derived? { return Derived() }
fn f() -> Base? { return maybe() }
fn g() -> Base? { return maybe() as Base? }
```

```
error[S3004]: expected 'Base?' but found 'Derived?'
internal error: SIL verification failed: @g bb1: branch passes (Derived) to a block taking (Optional$Base)
```

Used (unwrapped with `if let`, then returned or assigned): `src/Raven.Binding/Symbols/Conversions.sb`
(`findCommonType`), `Symbols/NamespaceSymbol.sb` (`init`), `Binding/BoundNodes.sb`
(`BoundObjectCreationExpression.symbol`), `Binding/Binder+Types.sb` (`bindQualifiedType`);
phase 3: `src/Raven.Lowering/Lowerer.sb` (`declareInstantiation`, `lowerInstantiation`: the
instantiation's `ConstructedNamedTypeSymbol?` unwrapped into `currentSelfType`).
Undo: return or pass the optional as it is.

### `optional-coalesce`

`a ?? b` does not take an optional `b` (Swift's `T? ?? T? -> T?`).

```sable
fn f(_ a: String?, _ b: String?) -> String? {
    return a ?? b
}
```

```
error[S3011]: 'String' is not optional, so there is nothing to unwrap
error[S3004]: expected 'String' but found 'String?'
```

Used: `either(a, b)` (`src/Raven.Binding/Symbols/MemberSymbols.sb`) at each place marked:
`PermutationValues.sb` (`ComposeBindings.resolve`), `SemanticModel.sb` (`TypeInfo.init`,
`getTypeInfo`, `getDeclaredSymbol`, `findBound`), `Symbols/Source/SourceFieldSymbol.sb`
(`composedType`, twice; `constantValue`), `Symbols/Source/SourceMethodSymbol.sb`
(`SourceValueParameterSymbol.constantValue`), `Symbols/Source/SourceNamedTypeSymbol+Validation.sb`
(`reportComposeIssues`, `reportValueParameterIssues`), `Binding/Binder+Invocations.sb`
(`checkConstantIndex`); phase 4: `tests/Raven.CodeGen/ReferenceTools.sb` (`glslCompiler`, an `if let`
in place of `findTool("glslc") ?? findTool("glslangValidator")`). Undo: `a ?? b`, and delete `either`.

### `tuple-array-upcast`

An array literal of tuples does not take its element type from its parameter when a tuple's
element is of a subclass, and two subclasses in one literal are no common type.

```sable
fn take(_ parameters: (String, TypeSymbol)[:]) { }
fn f() {
    take([("uv", BuiltInTypes.float2)])
    take([("sampler", BuiltInTypes.sampler), ("uv", BuiltInTypes.float2)])
}
```

```
error[S3007]: 'take' cannot be called with these arguments: argument 1 is '(String, PrimitiveTypeSymbol)[]', and 'parameters' takes '(String, TypeSymbol)[:]'
error[S3015]: this element is '(String, PrimitiveTypeSymbol)' but the array holds '(String, BuiltInNamedTypeSymbol)'
```

Used: every built-in method's parameter list, written `[typed("uv", float2)]` (`typed` in
`src/Raven.Binding/Symbols/MemberSymbols.sb`): `Symbols/BuiltInTypes.sb`, `Symbols/Intrinsics.sb`,
`Symbols/TypeSymbols.sb`. Undo: `[("uv", float2)]`, and delete `typed`.

### `array-literal-class-upcast`

The same for plain arrays: an array literal of subclass values passed for a parameter of base
class elements.

```sable
fn take(_ types: TypeSymbol[:]) { }
fn f() {
    take([BuiltInTypes.int, BuiltInTypes.float])
}
```

```
error[S3007]: 'take' cannot be called with these arguments: argument 1 is 'PrimitiveTypeSymbol[]', and 'types' takes 'TypeSymbol[:]'
```

Used: the literal is given its type first (`let types: TypeSymbol[>..] = [...]`) in the doc
examples of `TupleTypeSymbol`, `ConstructedNamedTypeSymbol` and `TypeMap`
(`src/Raven.Binding/Symbols/TypeSymbols.sb`) and in `tests/Raven.Binding/TypeSystemTests.sb`
(`structuralTypesCompareByShapeNotIdentity`, `displayStringsReadLikeSource`, marked). Undo:
pass the literal.

### `global-computed-var`

A computed variable at the top level of a module cannot be read.

```sable
module Main

public var ready: Bool => 1 + 1 == 2

fn main() {
    print(ready ? "yes" : "no")
}
```

```
error[S7000]: SIL lowering does not handle the expression 'ready' (BoundFieldAccess) yet
```

Used: `tests/Raven.CodeGen/ReferenceTools.sb`, `validatorAvailable()` and `oracleAvailable()` are
functions (marked), called by every test that skips on a tool. Undo: make them `public var … =>`
and drop the `()` at the call sites.

### `flags-enum-conformance`

A `@flags` enum is not `Equatable`, `Hashable` or `Debug`, so a struct holding one cannot derive
them (its own `==` and `contains` work).

```sable
@flags
public enum Stages {
    None = 0
    Vertex = 1
}
@derive(Equatable, Hashable, Debug)
public struct Holder { public let stages: Stages }
```

```
error[S3072]: 'Holder' cannot derive 'Equatable': its field 'stages' is of type 'Stages', which is not 'Equatable'
error[S3072]: 'Holder' cannot derive 'Hashable': its field 'stages' is of type 'Stages', which is not 'Hashable'
error[S3072]: 'Holder' cannot derive 'Debug': its field 'stages' is of type 'Stages', which is not 'Debug'
```

Used: `src/Raven.Reflection/RavenReflection.sb`, `extension ShaderStages: Equatable, Hashable,
Debug` (marked), with `==`, `hash(into:)` and `debugDescription` by hand. Undo: delete the
extension.

### `is-narrowing-in-autoclosure`

An `is` test inside an autoclosure (an `assert`'s condition) followed by a use of the tested value
fails SIL verification; the same expression outside an autoclosure works.

```sable
module Main
open class Base {
    init() { }
    open fn kind() -> Int { return 0 }
}
final class Derived: Base {
    override init() { super.init() }
    override fn kind() -> Int { return 1 }
}
fn make() -> Base[>..] { return [Derived()] }
fn main() {
    let item = make()[0]
    assert(item is Derived && item.kind() == 1)
}
```

```
internal error: SIL verification failed: @Main.main$closure0 bb4: upcast of Main.Base to Main.Derived, which it does not inherit from
```

Used: the doc example of `MetadataParameterSymbol` (`src/Raven.Binding/Symbols/Metadata/MetadataMembers.sb`,
marked): the `is` test is an `assert` of its own. Undo: join the two asserts.

### `catch-let-converts-error`

In a function that throws one error type, a `do`/`catch let error` whose body tries a call that
throws another does not lower; `catch { … error … }` does, and so does `catch let error` in a
function that throws nothing.

```sable
module Main

@derive(Debug)
struct Outer: Error {
    let message: String
    fn description() -> String {
        return message
    }
}

@derive(Debug)
struct Inner: Error {
    fn description() -> String {
        return "inner"
    }
}

fn openIt() throws(Inner) -> Int {
    throw Inner()
}

fn load() throws(Outer) -> Int {
    do {
        var n = 0
        n = try openIt()
        return n
    } catch let error {
        throw Outer(message: error.description())
    }
}

fn main() {
    do {
        _ = try load()
    } catch let error {
        print(error.message)
    }
}
```

```
error[S7000]: SIL lowering does not handle an error of type Main.Inner converted to Main.Outer yet
```

Used: `src/Raven.Transpile/SpirvCrossTranspiler.sb`, `SpirvCross.load()` (marked): `catch`, with
the implicit `error`. Undo: `catch let error`.

### `textwriter-name-clash`

Sable.IO declares a struct `TextWriter<Inner: Writer>` (text over a byte `Writer`), and Sable.Core
the protocol `TextWriter` that `String`, `StandardOutput` and `StandardError` conform to. With
Sable.IO imported, `TextWriter` is the struct, and the protocol must be named by its module: two
spellings for one name, and the commoner one hidden.

```sable
module Main

import Sable.IO

fn log<W: TextWriter>(_ w: inout W) {
    w.write("x")
}

fn main() {
    var s = ""
    log(&s)
    print(s)
}
```

```
error[S3002]: 'TextWriter' takes 1 type argument(s)
error[S2002]: 'W' has no member named 'write'
```

Used (phase 6): `Sable.Core.TextWriter`, written out, in every generic signature that takes the
writers: `src/Raven.Cli/CompileDriver.sb` (`run`, `writeLibrary`, `write`, `reportNew`, `report`)
and `src/Raven.Cli/RavenCommand.sb` (`run`), each marked. Undo: `TextWriter` once Sable.IO's struct
has another name.

### Not gaps

- `T[>..]` has no `insert(_:at:)` or `remove(at:)` by design: a grow-only array grows
  (docs/03 §3.9), and `Sable.Collections.List` is the type for inserting and removing at an
  index. Phase 1 listed this as `array-insert`; its two uses stay as they are (an empty range
  replaced is an insertion, `RavenParser.splitCurrentToken`; the lines either side joined,
  `MutantTests`), which is simpler than a `List` there.
- `===` is not defined between `T?` and `T` (S3009); the tests unwrap first (`x! === y`).
- A `Diagnostic`'s `Formattable` is used for `"\(diagnostic)"`; a `TypeKind` or `ShaderStage`
  writes its case's name, lower-cased by `.name` where C# lower-cased it.

## Not done, not verified

- Phase 6: the command line, the transpiler and the leftovers (ReadmeExampleTests' four, the
  audit of the six phase 1 syntax classes) were ported by three agents in parallel from a common
  brief, and merged; checked by running the tests, by the essl snapshots, and by building the whole
  library with both CLIs (all the same), not each test read against its C# by a second person.
  The whole suite with `--doc` after the merge: 3303 tests (doc examples among them), 3302 passing and 1 skipped (`withoutTheLibraryAUnitIsRefusedWithTheLoadersReason`, as the library loads) in each of the three modes (default, `SABLE_GENERICS=unspecialised`, `SABLE_CHECK_SHARED=1`; macOS, with `RAVEN_SPIRV_CROSS` set and `target/release/raven` built, so `theBuiltExecutableRunsTheCommand` ran); the whole suite was not run without `RAVEN_SPIRV_CROSS`, only the transpiler's and the CLI's tests (194 with their doc examples: 183 pass and 11 skip with the loader's reason). The essl tests ran with
  `RAVEN_SPIRV_CROSS` naming Silk.NET.SPIRV.Cross.Native 2.23.0's `osx-arm64` library (the one the
  C# loads), and the transpiler's tests once without it (10 skip with the loader's reason; with
  `VIXEN_REQUIRE_SPIRV_CROSS=1` they fail). Not run: SPIRV-Cross from a system install (none here,
  and no header on disk: `spirv_cross_c.h`'s values were checked against Silk.NET's managed
  binding), Linux, Windows (`raven.exe`, `spirv-cross-c-shared.dll`) or WASI (no library to open:
  every essl unit would be RVN4002); the glslangValidator skip path (it is installed); the colour
  of diagnostics on a real terminal (`colourIsUsedOnlyWhereItIsWelcome` checks the rule in
  process). `CliTests.theBuiltExecutableRunsTheCommand` runs only after a `sable build` (`sable
  test` does not build the executable), and skips, saying so, before. The CLI comparison with C#
  (21 command lines, by the CLI's agent, and the library build above) and the timing are scripts
  run by hand, not tests: they need `dotnet` and Vixen.
- Phase 5: the reflection and effect half and the library half were ported by two agents in
  parallel from a common brief and merged; checked by running the tests and against the C#
  compiler by the artefact snapshots (all match), not each test read against its C# by a second
  person. The tests with `--doc` after the merge: 3104, all passing in each of the three modes (default, `SABLE_GENERICS=unspecialised`, `SABLE_CHECK_SHARED=1`; macOS). The `VIXEN_REGENERATE=1` path of
  LibraryReflectionTests was not exercised; the error paths for a header or payload that parses
  but is badly shaped are only partly exercised; the spirv-val skip path of the new tests was not
  exercised (the tools are installed). The metadata loader and the library builder add reference
  cycles of the kind phase 2 notes (S3460 on `MetadataLoader`), not broken. Phase 5 found two gaps
  (`flags-enum-conformance`, `is-narrowing-in-autoclosure`). Only 9 corpus files bind alone, so the
  corpus compares 9 effects and libraries; the library's 34 variants and the exported packages
  carry the weight.
- Phase 3: the C# tests of phase 3 were ported by four agents in parallel from a common brief and checked
  by running them, not each read against its C# by a second person; the lowering itself is
  checked against the C# compiler by `IrSnapshotTests` (the whole library in 34 variants).
- Phase 3 found no new compiler gap; it used `optional-class-upcast` twice.
- Phase 4: the backends were ported by two agents and the tests by three more, in parallel, from a
  common brief, and checked by running them (and the backends against the C# compiler's output by
  `CodeGenSnapshotTests`), not each test read against its C# by a second person. Every
  tool-gated test ran here (spirv-val, spirv-dis, glslangValidator installed); the skip paths,
  where a tool is missing, were not exercised, and `glslc` itself was never run. Phase 4 found one
  gap (`global-computed-var`) and used `optional-coalesce` once more.
- Coverage of the backends was not measured.
- The tests were run on macOS only (default, `SABLE_GENERICS=unspecialised`, `SABLE_CHECK_SHARED=1`,
  and `--doc`); not on Linux, Windows or WASI, and not with `SABLE_TEST_NATIVE`.
- No benchmark of the parser or the binder against the C# ones yet.
- Coverage of `src/` was not measured for phases 2 and 3.
- Phase 2: the binding halves of the mixed test files were ported in phase 3 (the tests table
  names them). The symbol graph's reference cycles (departures) are not broken.
- Phase 2's tests were ported from the C# with a script (a draft of each test method: its
  strings, asserts and names rewritten) and fixed by hand; every ported test passes, but a test
  the script dropped as "needs lowering" was judged by the helpers it calls, not read one by one.
