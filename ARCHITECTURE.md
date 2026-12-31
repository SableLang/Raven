# How Raven is built

The modules and what each holds, the choices that shape them, how the snapshots work, and what
Raven waits for in Sable. [docs/](docs/) has the language and the command line,
[CONTRIBUTING.md](CONTRIBUTING.md) the commands.

## Modules

A Sable package holds several modules: every `.sb` file under `src/` is the library, and a file's
`module` line, not its place, says which module it is in. Here each module is a directory of
`src/` of the same name. Modules form a DAG (a cycle is an error), so a module imports only those
before it:

```
Raven.Diagnostics  ←  Raven.Syntax  ←  Raven.Parsing  ←  Raven.Binding  ←  Raven.IR  ←  Raven.Reflection  ←  Raven.Lowering
                                                                                  Raven.IR, Raven.Reflection  ←  Raven.CodeGen  ←  Raven.CodeGen.Glsl, Raven.CodeGen.Spirv, Raven.CodeGen.Wgsl  ←  Raven.CodeGen.Targets
Raven.Json  ←  Raven.Binding                               Raven.Lowering, Raven.Reflection, Raven.CodeGen  ←  Raven.Artifacts
                                                                                  Raven.CodeGen.Targets, Raven.IR  ←  Raven.Transpile
                                                          Raven.Artifacts, Raven.Transpile  ←  Raven.Cli  ←  src/bin/raven.sb (the executable)
```

| Module | What |
|---|---|
| `Raven.Diagnostics` | Raven's descriptors: `SyntaxDiagnostics`, `SemanticDiagnostics`, `LoweringDiagnostics`, `LibraryDiagnostics`, `BackendDiagnostics`, and `RetiredDiagnostics`, the codes not to take again (the model, `Diagnostic` and the rest, is Sable.Syntax's) |
| `Raven.Syntax` | The `@syntax` description of Raven's tree (`Raven.sb`), which writes `RavenKind`, a view per node kind and category, and `RavenVisitor`; `SyntaxFacts`; `SyntaxFactory` |
| `Raven.Parsing` | `RavenTokenKind`, `RavenLexer`, `RavenParser` (on Sable.Syntax's `TokenStream`), `MemberReuse` (with `ReuseContext`, on `SyntaxReuse`), `RavenSyntaxTree`, `ParseOptions` |
| `Raven.Json` | `ArtifactJson`: the JSON of the artifacts, the same bytes for the same value (its escaping over Sable.Serialize's `JsonWriter`); `ArtifactFields`, the one way it is read, `ArtifactContainer`, what is around it in a file, and `ArtifactError` |
| `Raven.Binding` | The symbols (`Symbols/`: the hierarchy, built-in types, intrinsics, conversions, source symbols and their checks in `Symbols/Source/`, the symbols read from a library in `Symbols/Metadata/`), the binder and bound trees (`Binding/`), `Compilation` (with its references), `RavenReference`, `SemanticModel`, `SymbolInfo`/`TypeInfo`, `PermutationValues`, `ComposeBindings`, and the library artifact's model and format (`Artifacts/`: `CompiledLibrary`, `LibraryIr`, `CompiledLibraryFormat`) |
| `Raven.IR` | The IR: `IrType`, `IrValue`, `IrVariable`, `IrAccess`, `IrPlace`, `IrInstruction` and its structs, `IrStatement`, `IrBlock`, `IrFunction`, `IrModule`, `IrShader` and its interface, the ops (`IrOp.sb`), `IrIntrinsic`, `IrPrinter`, `IrVerifier`, `IrCapabilities`; `UniqueNames`, which every name of the output goes through; `CallGraph`; `BindingUse` and `BufferAccess`, the variables that a stage uses and those it writes; `Uniformity`, which values may differ between invocations; `ImageAccess`, what a stage does to each storage image; and `BoundParameters`, which takes images and arrays out of the calls of a stage |
| `Raven.Reflection` | `ShaderLayout` and `LayoutRule` (std140/std430; lowering's push-constant check measures with them too); `BindingPlan`, `StreamPlan`, `StageInterface`, which every backend reads; `RavenReflection` and its parts, `ReflectionBuilder` |
| `Raven.Lowering` | `Lowerer` (in parts: `+Types`, `+Statements`, `+Expressions`, `+Inheritance`, `+Receivers`, `+Buffers`, `+Layouts`, `+Targets`, `+Stages`, `+Keys`, `+Linking`), `Monomorphizer`, `ImportPruner`, `LoweringResult`, `LibraryIrCodec` (`LibraryIrEncoder`, `LibraryIrDecoder`), and the compilation's entry points (`Compilation+Lowering.sb`) |
| `Raven.CodeGen` | `GeneratedSource`, `ShaderStageNames`, the `TargetBackend` protocol, and `SourceWriter`, `SourceNames`, which the backends that write source write through; `CppNames` and `GlslBuiltIns`, the names that more than one target keeps clear of; `EntryPoints`, what every backend does before it writes an entry point; and `DiagnosticBag+Distinct.sb`, which says a thing once |
| `Raven.CodeGen.Glsl` | `GlslBackend`, `GlslEmitter`, `GlslTypes`, `GlslIntrinsics` |
| `Raven.CodeGen.Spirv` | `SpirvBackend`, `SpirvOptions`, `SpirvEmitter` (and `+Instructions`), `SpirvModule`, `SpirvInstruction`, `SpirvOp`, `SpirvEnums`, `SpirvIntrinsics`, `SpirvNames`, `SpirvTypes` |
| `Raven.CodeGen.Wgsl` | `WgslBackend`, `WgslEmitter` (and `+Instructions`), `WgslTypes`, `WgslIntrinsics`, `HostShape` |
| `Raven.CodeGen.Targets` | `TargetBackends`, the table of backends by name: a module of its own, as it names every backend and each imports `Raven.CodeGen` |
| `Raven.Artifacts` | `CompiledEffect` (`EffectModule`), `CompiledEffectFormat` (`CompiledEffectWriter`, `CompiledEffectReader`), `ReflectionJson` (the reflection's JSON, both ways), `LibraryBuilder` |
| `Raven.Transpile` | `EsslBackend` and `MetalBackend` (registered into `TargetBackends`) with `MetalLayout`, `SpirvCrossTranspiler` (SPIRV-Cross's C API bound at run time with Sable.Interop's `DynamicLibrary`), `SpirvCrossError`, `GlslDialect`, `CombinedSampler`, `TranspiledShader`, `BindingSlot`, `DescriptorName`; `TranspiledUnits`, the loop of both backends, and `ShaderWords`, what a refusal calls a thing. No module before it names it |
| `Raven.Cli` | `ExitCode`, `CompileRequest`, `CompileDriver` (console-free: it writes to two `TextWriter`s), `RavenCommand` (the `raven compile` command line on Sable.CommandLine's `ArgumentParser`) |

Why some things are where they are:

- `Symbols/`, `Binding/` and `Compilation` are one module, `Raven.Binding`, because they refer to
  each other in a circle: a source symbol binds its type through a binder, a binder reads the
  compilation's namespaces and permutation values, and the compilation makes the symbols.
- The library artifact is split over three modules. `Symbols/Metadata/` reads `CompiledLibrary`,
  and Raven.IR imports Raven.Binding, so the model, its reader and its writer are in Raven.Binding.
  There `LibraryIr` cannot name Raven.IR's enums, so it holds their cases' names, which the JSON
  carries. The codec that maps them to the IR is in Raven.Lowering, which links with it, and
  `LibraryBuilder` is after both, in Raven.Artifacts.
- `CallGraph` is in `Raven.IR` rather than with the backends: `IrCapabilities` and lowering's stage
  checks walk it.

The executable is `src/bin/raven.sb` (`module Main`); a package's library leaves `src/bin/` out. Its
`main` runs `RavenCommand.run` on the process's arguments, environment and standard streams and
exits with the status.

## Design

### Syntax

- **The tree is Sable.Syntax's**, green and red. The parser builds green nodes throughout; a view
  (`XSyntax.cast(node)`) is a struct over a `SyntaxNode`. A list slot is always a list
  (`GreenNode.list([])` when empty).
- **Diagnostics are in a bag, not in the tree**: the parser reports where it stands, often on a
  token not yet built, and `MemberReuse` judges a member by the old parse's diagnostics around it.
  `RavenSyntaxTree.diagnostics` has them. At most one syntax error is reported at a token (#167).
- **Offsets are UTF-8 bytes**; a `LinePosition`'s column counts UTF-16 units, as an editor's does. A
  character outside the Basic Multilingual Plane is one scalar to the lexer, and never part of a name.
- **A reparse gives the tree a whole parse would**, and reuse only saves work. A reused member, and
  those inside it, keep the reach their first parse had (#163). `SourceText.changes(since:)` of a
  text read again is one change, of what lies between the common start and the common end.
- `(a) - b`, `(a) + b`, `(a)++` and `(a)[0]` with a plain name in the parentheses are not casts (#162).
- The lexer makes no values: the binder reads a literal's text (`LiteralParser`). A `\u` escape that
  names a lone surrogate, or has too few digits, stays as written.

### Binding

- **Symbols and bound nodes are class hierarchies.** A symbol's `Equatable` and `Hashable` are its
  `equals(_:)` and `hashInto(_:)`: structural for arrays, tuples, buffers, textures and constructed
  types, identity for the rest. A bound node is equal only to itself.
- **A known value is a `ConstantValue`.** `ConstantEvaluator` folds as the targets compute:
  integers wrap, a real converted to an integer is truncated (#128) and one out of its range is the
  nearest value of it, and a division by zero folds to nothing. A real is written with the shortest digits that read back
  the same (`1`, `0.5`, `4.294967E+09`, `1E-05`, `-0`), and that text is in listings and artifacts.
- **Locations come from the compilation**: a node does not know its tree, so
  `Compilation.location(of:)` finds the tree by the node's root.
- **The symbol graph has cycles**, which reference counting does not free, and none can be weak, as
  a caller may keep a symbol alone and reach the rest from it. A host that compiles again and again
  calls `Compilation.release()`, after which nothing is left (`CompilationReleaseTests`). The
  compiler still warns of them (S3460).
- `PermutationValues` and `ComposeBindings` are made by `parse` and `create`, which throw a `SettingError` for what is
  malformed or has no name.

### IR and lowering

- **The IR is values, not a class hierarchy**: `IrType`, `IrInstruction`, `IrStatement` and
  `IrAccess` are unions. What has identity is a final class, equal only to itself: `IrStructType`,
  `IrVariable`, `IrFunction`, `IrStream`, `IrBlock`, `IrModule`, `IrShader`, `IrEntryPoint`,
  `IrBinding`.
- **A `switch` on integer constants is one** in the IR (`IrSwitchStatement`), in GLSL and in SPIR-V
  (#130). On labels that are not all constants it is a chain of tests.
- An instruction's result id is taken before the instruction is built, so the ids of a dump are stable.
- The entry points are `Lowerer.lower(compilation, bag)` and `lowerWithLinks`, and on the
  compilation `compilation.lower(bag)` and `compilation.lowerAndVerify()`.

### Backends

- A backend is a `TargetBackend`: `name`, `fileExtension`, `generate(irModule, bag)`.
  `TargetBackends.create("glsl")` makes one by name, ignoring case, and `register` adds one.
- **SPIRV-Cross is opened as the program runs**, looked for as `SpirvCrossTranspiler.candidates()`
  says: the file `RAVEN_SPIRV_CROSS` names, then `libspirv-cross-c-shared` (and `.0`) and
  `libspirv-cross` through the system loader, then in `/opt/homebrew/lib` and `/usr/local/lib`.
  Without it each `essl` or `metal` unit is refused with the loader's reason.
- `EsslBackend` makes its SPIR-V with a `SpirvBackend` of its own, not the table's: ESSL 3.00 has no
  `findLSB`, `findMSB` or `bitCount`, so there `SpirvOptions.expandsBitIntrinsics` spells them out.
- **`metal` is SPIRV-Cross's MSL and two things done to its text** (`MetalLayout`). Padding is put
  between the members of a set's struct, so that each is at eight times its id: SPIRV-Cross's own
  needs the types of the resources, which its C API has no way to say. And the dispatch base is
  divided by the workgroup size: SPIRV-Cross adds `[[grid_origin]]` as groups, and the host gives
  threads. Text that is not as expected is an error (RVN4002), not passed on.
- **A backend emits the entry point that `BoundParameters.resolved` makes**: a function that takes a
  storage image, or an array of a binding nothing writes to, is copied for each one it is called with, and the
  copy names it (#589). At most `maxArrayCopies` are made for arrays; past them the array is passed. The
  reflection reads the IR as it was lowered, so a parameter that is not read stays, and with it the binding.
- **`wgsl` is made from the IR**, not through SPIRV-Cross, which has no WGSL. WGSL lays a buffer out by its types, with no
  std140 and with atomics as types, so `HostShape` says when a type needs a second declaration for a buffer, and values are
  converted where they are read and written. An expression of constants is worked out by WGSL's compiler, which refuses one that
  overflows, so its constants are named first (`settled`).
- Generated text ends its lines with `\n` on every host.

### Artifacts and the command line

- The JSON of `.rvnfx`, `.rvnlib` and `.reflect.json` is written by hand over `ArtifactJson`:
  properties in declaration order under names in PascalCase, everything but plain ASCII escaped.
  Read back, a missing optional property takes its default, a missing required one is refused, an
  unknown one is ignored, and an enum is read by name, ignoring case, or by number.
- What cannot be read or written is an `ArtifactError`.
- The library encoder stops with `fatalError` on a statement it cannot export; `LibraryBuilder`
  refuses those bodies first, so it is not reached.
- `RavenCommand.run` takes the environment and whether the error stream is a terminal, so the
  color rule is tested without one. A bad command line is ArgumentParser's error and status 2.

## Tests and snapshots

Tests are in `tests/<Module>/`, a module per file. They run from the package's root and read their
data by paths from it. `tests/fixtures/` has shaders with their expected tree, IR, GLSL and SPIR-V;
`tests/cases/` small inputs, most of them broken on purpose; `Library/` is a shader library kept as
a test input. Together they are the corpus.

`tests/snapshots/` is what the compiler made of the corpus when it was last blessed. A test
compares; `sable test --bless` writes instead. [AGENTS.md](AGENTS.md) has the filter that writes
them all, and when to.

| Where | What | Test |
|---|---|---|
| `<file>.tree` | the tree and the syntax diagnostics of every file | `SnapshotTests` |
| `mutants/` | the hashes of the same for two files with each line taken out (`drop`), and cut after each line (`cut`) | `MutantTests` |
| `ir/` | `<file>.ir`, for each file outside the library that binds alone: `IrPrinter`'s dump, then the diagnostics | `IrSnapshotTests` |
| `codegen/` | `<file>.glsl`, `.spirv` and `.wgsl`: each unit after `== <name> <stage>` (for SPIR-V with the SHA-256 of its bytes), then the diagnostics | `CodeGenSnapshotTests` |
| `essl/` | the same of the `essl` target; blessing units needs SPIRV-Cross | `EsslSnapshotTests` |
| `artifacts/` | `<file>.effects` and `<file>.library`: the hashes of the `.rvnfx` and `.rvnlib` bytes, and their JSON; a library of three packages in full (`Exported.*`); and `tests/artifacts/Consumer.rvn` linked against it (`Consumer.*`) | `ReflectionSnapshotTests`, `LibrarySnapshotTests` |

The library is compiled as one compilation in each variant of `tests/library-variants.txt`: the
first variant's output is kept in full (`Library.*`), and a hash of every variant's
(`Library.hashes`).

The form of a tree, one line each, children two spaces in:

```
CompilationUnit                     a node: its kind
  List                              a list of two or more; a list of one is its item, an empty one nothing
    ~EndOfLineTrivia "\n"           a token's leading trivia, then the token
    ImportKeyword "import"          a token: kind and text, or `Kind missing`
!RVN1001 Error 117+0 "Syntax error: expected an identifier, found end of line"
```

Diagnostics come last, with UTF-8 offsets. `.gitattributes` keeps `.rvn`, `.tree` and `.mutants`
files byte for byte, as a corpus file with `\r\n` is a test of `\r\n`.

`tools/library-build/build-library.py <raven> <out>` compiles the whole of `Library/` with a `raven`
executable, a job for each package and shader, and `--compare <a> <b>` compares two builds file by
file; `time-library.py <raven-a> <raven-b>` times two executables. Neither is a test.

## Sable gaps

A gap that Raven works around is marked `// GAP: <name>` where it is, and described here. One is open:

- `token-stream-split` (#280): Sable.Syntax's `TokenStream.split` inserts the second half of a token
  into its array, which moves every token after it, so n nested type arguments closed by a `>>` take n
  times the file. There is no way round it here that is not a stream of our own; it could keep the
  half beside the array until it is taken. `RavenParser.expectCloseAngle` is the one use.

Not gaps:

- `T[]` has no `insert(_:at:)` or `remove(at:)` by design: a grow-only array grows, and
  `Sable.Collections.List` inserts and removes at an index.
- `===` is not defined between `T?` and `T` (S3009); the tests unwrap first (`x! === y`).

Raven is pinned to Sable 0.30.0 (`sable-toolchain`), whose `Mutex` gives out only what is safe to share
(S3207): the members of the built-in types and SPIRV-Cross's functions are vouched for with `unsafe`,
and a factory given to `TargetBackends.register` is `@Sendable`.

## Not verified

- WASI: never run. There is no library to open there, so every `essl` and `metal` unit would be refused.
- SPIRV-Cross from a system install: the tests have run with version 2.23.0 of Silk.NET's build.
- The color of diagnostics on a real terminal: `colorIsUsedOnlyWhereItIsWelcome` checks the rule in process.
- Coverage of the backends has not been measured.
