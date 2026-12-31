# Using the compiler from Sable

A Sable program can compile shaders as it runs. Add Raven to the project's `package.sb`:

```swift
dependencies: [.git("raven", "https://github.com/SableLang/Raven", branch: "master")],
```

```sable
import Raven.Binding
import Raven.CodeGen.Targets
import Raven.Lowering
import Raven.Parsing
import Sable.Syntax

let tree = RavenSyntaxTree.parse("package A\n\nshader S {\n    [FragmentShader]\n    func Fragment(): float4 => float4(1)\n}\n", path: "S.rvn")
let compilation = Compilation.create("Example", [tree])
let (lowered, diagnostics) = compilation.lowerAndVerify()
let bag = DiagnosticBag()
let units = TargetBackends.create("glsl")!.generate(lowered, bag)
// units[0].code is the fragment shader's GLSL
```

`diagnostics` has what is wrong with the shader, and `bag` what the target refuses. Check both before you use
the output.

| Module | What it has |
|---|---|
| `Raven.Parsing` | `RavenSyntaxTree`: parses a file into a tree that keeps every byte of it, and parses again only what an edit changed |
| `Raven.Binding` | `Compilation`, its symbols and its semantic model: for tools and editors, too; reads and writes `.rvnlib` files, and `RavenReference`, to compile against one |
| `Raven.Lowering` | takes a compilation to what the targets read |
| `Raven.CodeGen.Targets` | `TargetBackends`: the targets by name |
| `Raven.Transpile` | the `essl` and `metal` targets, which need [SPIRV-Cross](command-line.md#spirv-cross) |
| `Raven.Reflection` | `RavenReflection`: the bindings, offsets and inputs of a shader |
| `Raven.Artifacts` | reads and writes `.rvnfx` files and the JSON of a reflection; `LibraryBuilder`, which makes a library of a compilation |
| `Raven.Json` | `ArtifactError`, what is thrown for a file that cannot be read or written |
| `Raven.Diagnostics` | the descriptor of each `RVN` code |

An editor asks the semantic model with what is under the cursor:

```sable
let model = compilation.getSemanticModel(tree)
if let token = tree.root.token(at: offset) {
    // What the name refers to, or what it declares.
    let symbol = model.getSymbolInfo(token).symbol ?? model.getDeclaredSymbol(token)
}

// Everything that can be written there, nearest first.
let names = model.lookupSymbols(at: offset).map({ $0.name })
```

The texts and the diagnostics themselves (`SourceText`, `Diagnostic`, `DiagnosticBag`, `DiagnosticFormatter`) are
those of `Sable.Syntax`.
