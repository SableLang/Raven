# Porting Raven from C# to Sable

The compiler is Vixen's `Raven/Vixen.Raven` (C#, on `Core/Vixen.Core.Syntax`), ported to Sable in
phases. This file is where each phase says what it did and how, for the next: the layout, the
conventions, the state of every C# file, and what Sable lacks. Each phase extends it.

| Phase | Scope | State |
|---|---|---|
| 1 | Text, diagnostics, syntax description, lexer, parser, incremental reparse | done |
| 2 | Symbols and binding (`Symbols/`, `Binding/`, `SemanticModel`, `SymbolInfo`) | not yet |
| 3 | IR and lowering (`IR/`, `Lowering/`) | not yet |
| 4 | SPIR-V and GLSL code generation (`CodeGen/`) | not yet |
| 5 | Reflection and artefacts (`Reflection/`, `Artefacts/`) | not yet |
| 6 | Command line and transpiler (`Vixen.Raven.Cli`, `Vixen.Raven.Transpile`) | not yet |

The C# source is the Vixen checkout at commit `7d70c4fc` (2026-11-16); the snapshots in
`tests/snapshots/` were written from it.

## Layout

A Sable package holds several modules: every `.sb` file under `src/` is the library, and a file's
`module` line, not its place, says which module it is in. Here each module is a directory of
`src/` of the same name, as Sable's own `lib/` does. Modules form a DAG (a cycle is an error), so
a module imports only those before it:

```
Raven.Text  ←  Raven.Diagnostics  ←  Raven.Syntax  ←  Raven.Parsing  ←  (phase 2 on)
```

| Module | What | C# |
|---|---|---|
| `Raven.Text` | `SourceText` (with its edit history), `LinePosition`, `LinePositionSpan` | `Core.Syntax/Text` |
| `Raven.Diagnostics` | `Diagnostic`, `DiagnosticBag`, `DiagnosticDescriptor`, `DiagnosticSeverity`, `Location`, `DiagnosticFormatter`; Raven's descriptors (`SyntaxDiagnostics`, and later `SemanticDiagnostics`, `LoweringDiagnostics`, `LibraryDiagnostics`, `BackendDiagnostics`) | `Core.Syntax/Diagnostics`, `Vixen.Raven/Diagnostics` |
| `Raven.Syntax` | The `@syntax` description of Raven's tree (`Raven.sb`, from `Syntax.xml`), which writes `RavenKind`, a view per node kind and category, and `RavenVisitor`; `SyntaxFacts`; `SyntaxFactory` | `Vixen.Raven/Syntax` |
| `Raven.Parsing` | `RavenTokenKind`, `LexedToken`, `RavenLexer`, `RavenParser`, `MemberReuse` (with `ReuseContext`), `RavenSyntaxTree`, `ParseOptions` | `Vixen.Raven/Parsing`, `Syntax/SyntaxTree.cs`, `Core.Syntax/Parsing` |

The plan for the later phases, one module per C# folder unless a cycle says otherwise (C#'s
namespaces may refer to each other in a circle; Sable's modules may not, and two that do are one
module):

| Module | C# |
|---|---|
| `Raven.Symbols` | `Symbols/` (likely one module with `Binding/` if they refer to each other: check first) |
| `Raven.Binding` | `Binding/`, `SemanticModel.cs`, `SymbolInfo.cs` |
| `Raven.IR` | `IR/` |
| `Raven.Lowering` | `Lowering/` |
| `Raven.CodeGen`, `Raven.CodeGen.Glsl`, `Raven.CodeGen.Spirv` | `CodeGen/`, `CodeGen/Glsl/`, `CodeGen/Spirv/` |
| `Raven.Reflection` | `Reflection/` |
| `Raven.Artefacts` | `Artefacts/` |
| `Raven` | `Compilation.cs`, `ComposeBindings.cs`, `PermutationValues.cs`, `RavenReference.cs`: the front door |
| executable target | `Vixen.Raven.Cli`, `Vixen.Raven.Transpile` (an `.executable` in `package.sb`) |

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

Tests are in `tests/<Module>/`, a module per file (`module ParserTests`); `tests/Raven.Parsing/
TestSupport.sb` (`module RavenTestSupport`) is what they share. They run from the package's root
and read their data by paths from it.

## Building and testing

```sh
SABLE=/path/to/sable          # the driver; no build of Sable is needed
nice $SABLE test              # every test (600 now)
nice $SABLE test --doc        # and the doc examples
SABLE_GENERICS=unspecialised nice $SABLE test
SABLE_CHECK_SHARED=1 nice $SABLE test
nice $SABLE test --coverage   # lines and branches of src/
nice $SABLE fmt src tests     # format; --check to check
tools/snapshots/make-snapshots.sh   # write tests/snapshots/ again from the C# compiler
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

## Departures from C#

Deliberate, and each tested:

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

Kept although odd, to be the same:

- After a member is reused, the member loop records its reach again as the parser's own
  high-water mark, overwriting the reach `TryReuseMember` had lent it (C#'s `RecordReach` is called
  twice). `RavenParser.parseMemberOfList` does the same.

## The files

### Vixen.Raven

| C# file | Sable | State |
|---|---|---|
| `Diagnostics/SyntaxDiagnostics.cs` | `src/Raven.Diagnostics/SyntaxDiagnostics.sb` | ported |
| `Diagnostics/SemanticDiagnostics.cs` | `src/Raven.Diagnostics/` | not yet (phase 2) |
| `Diagnostics/LoweringDiagnostics.cs` | `src/Raven.Diagnostics/` | not yet (phase 3) |
| `Diagnostics/BackendDiagnostics.cs` | `src/Raven.Diagnostics/` | not yet (phase 4) |
| `Diagnostics/LibraryDiagnostics.cs` | `src/Raven.Diagnostics/` | not yet (phase 5) |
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
| `Compilation.cs`, `ComposeBindings.cs`, `PermutationValues.cs`, `RavenReference.cs` | `Raven` | not yet (phase 2 and on) |
| `SemanticModel.cs`, `SymbolInfo.cs` | `Raven.Binding` | not yet (phase 2) |
| `Symbols/*.cs`, `Symbols/Metadata/*.cs`, `Symbols/Source/*.cs` (47 files) | `Raven.Symbols` | not yet (phase 2) |
| `Binding/*.cs` (21 files, `LiteralParser.cs` among them: a token's value) | `Raven.Binding` | not yet (phase 2) |
| `IR/*.cs` (11 files) | `Raven.IR` | not yet (phase 3) |
| `Lowering/*.cs` (9 files) | `Raven.Lowering` | not yet (phase 3) |
| `CodeGen/CallGraph.cs`, `ITargetBackend.cs`, `ImageAccess.cs` | `Raven.CodeGen` | not yet (phase 4) |
| `CodeGen/Glsl/*.cs` (6 files) | `Raven.CodeGen.Glsl` | not yet (phase 4) |
| `CodeGen/Spirv/*.cs` (11 files) | `Raven.CodeGen.Spirv` | not yet (phase 4) |
| `Reflection/*.cs` (6 files) | `Raven.Reflection` | not yet (phase 5) |
| `Artefacts/*.cs` (7 files) | `Raven.Artefacts` | not yet (phase 5) |
| `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt` | — | dropped: Sable's access levels are the API |

The files of the later phases, one by one, for whoever takes them: `Artefacts/` CompiledEffect,
CompiledEffectFormat, CompiledLibrary, CompiledLibraryFormat, LibraryBuilder, LibraryIr,
LibraryIrCodec; `Binding/` Binder (and .Conversions, .Expressions, .Invocations, .Operators,
.Remainders, .Statements, .Types), Binders, Binders.ImportBinder, BindingContext, BoundBody,
BoundExpressions, BoundKind, BoundNode, BoundStatements, ConstantEvaluator, FlowAnalysis,
LiteralParser, OperatorKind, RecursionCheck; `CodeGen/` CallGraph, ITargetBackend, ImageAccess,
`Glsl/` GlslBackend, GlslBuiltIns, GlslEmitter, GlslIntrinsics, GlslOptions, GlslTypes, `Spirv/`
SpirvBackend, SpirvEmitter (and .Instructions), SpirvEnums, SpirvInstruction, SpirvIntrinsics,
SpirvModule, SpirvNames, SpirvOp, SpirvOptions, SpirvTypes; `IR/` IrCapabilities, IrFunction,
IrInstruction, IrIntrinsic, IrModule, IrOp, IrPrinter, IrShader, IrType, IrValue, IrVerifier;
`Lowering/` ImportPruner, Lowerer (and .Expressions, .Inheritance, .Linking, .Statements, .Types),
LoweringResult, Monomorphiser; `Reflection/` BindingPlan, RavenReflection, ReflectionBuilder,
ShaderLayout, StageInterface, StreamPlan; `Symbols/` ArrayTypeSymbol, BufferTypeSymbol,
BuiltInNamedTypeSymbol, BuiltInTypes, CacheKeyTypes, ConstructedNamedTypeSymbol, Conversion,
Conversions, ErrorTypeSymbol, FieldSymbol, ImageFormats, InterpolationMode, Intrinsics,
LocalSymbol, MethodSymbol, NamedTypeSymbol, NamespaceSymbol, ParameterSymbol, PrimitiveTypeSymbol,
PropertySymbol, SampledTextureTypeSymbol, SequenceTypeSymbol, ShaderStage, SpecialType,
StageBuiltIns, StorageImageTypeSymbol, SubstitutedSymbols, Symbol, SymbolKind, TupleTypeSymbol,
TypeKind, TypeMap, TypeParameterSymbol, TypeSymbol, `Metadata/` MetadataLoader, MetadataMembers,
MetadataNamedTypeSymbol, `Source/` ConstraintResolution, DeclarationFacts, SourceFieldSymbol,
SourceMethodSymbol, SourceNamedTypeSymbol, SourceParameterSymbol, SourcePropertySymbol,
SourceValueParameterSymbol, SuppliedValue, TypeDeclarationInfo.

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
| The parts of `ElseIfTests`, `RemovedConstructsTests`, `LineBreakTests`, `RecoveryTests`, `RoundTripTests`, `DiagnosticFormatterTests` that bind, lower or emit | — | not yet (their phases) |
| Every other file of `Vixen.Raven.Tests` | — | not yet (they bind, lower, emit or reflect) |

The C# tests use `Vixen.Fuzz`'s raven target, which is not ported; its findings are rows of the
tests above.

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
  makes no values; the binder parses a literal's text (`Binding/LiteralParser.cs`, phase 2).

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

### `array-insert`

`T[>..]` has no `insert(_:at:)` or `remove(at:)` (`Sable.Collections.List` has both).

```sable
fn f() {
    var xs: Int[>..] = [1, 3]
    xs.insert(2, at: 1)
    _ = xs.remove(at: 0)
}
```

```
error[S2002]: 'Int[>..]' has no member named 'insert'
error[S2002]: 'Int[>..]' has no member named 'remove'
```

Used: `src/Raven.Parsing/RavenParser.sb`, `splitCurrentToken` (an empty range replaced:
`tokens.replaceSubrange(at..<at, with: [...])`; undo with `tokens.insert(..., at: at)`), and
`tests/Raven.Parsing/MutantTests.sb`, `everyMutantRecoversAsTheCSharpParserDoes` (the lines either
side joined; undo with `remove(at:)`). Neither is wrong, so this may be a spelling to document
rather than a gap.

## Not done, not verified

- Phase 1 has no executable: the command line is phase 6.
- The tests were run on macOS only (default, `SABLE_GENERICS=unspecialised`, `SABLE_CHECK_SHARED=1`,
  and `--doc`); not on Linux, Windows or WASI, and not with `SABLE_TEST_NATIVE`.
- No benchmark of the parser against the C# one yet.
- Coverage of `src/` (`sable test --coverage`): every hand-written file is above 85% of lines but
  `RavenSyntaxTree.sb` (85%); branches are lower in `MemberReuse.sb` (77%) and `SyntaxFacts.sb`
  (one `match` over every kind); the code `@syntax` writes is about half run.
