# Raven
### Universal Shader Compiler

Raven is the shading language of the Vixen engine, and this is its compiler written in
[Sable](https://github.com/SableLang/Sable): a port of Vixen's C# compiler (`Raven/Vixen.Raven`),
built from Sable's standard library alone.

## Status

The port goes in phases. Each keeps the C# compiler's behaviour — the same tokens, trees,
diagnostics (codes and messages) and recovery — and is tested against it.

| Phase | What | State |
|---|---|---|
| 1 | Text, diagnostics, syntax tree, lexer, parser, incremental reparse | **ported** |
| 2 | Symbols and binding | not yet |
| 3 | IR and lowering | not yet |
| 4 | SPIR-V and GLSL code generation | not yet |
| 5 | Reflection and artefacts | not yet |
| 6 | Command line and transpiler | not yet |

The parser's trees and diagnostics match the C# parser's on every file of the shader library
(`Library/`, 115 shaders) and on the fixtures and test cases, which `tests/snapshots/` holds as the
C# compiler wrote them. [PORTING.md](PORTING.md) has the layout, the conventions, the state of each
C# file, and what Sable still lacks.

```sh
sable test                              # every test
sable test SnapshotTests                # the parser against the C# parser's trees
tools/snapshots/make-snapshots.sh       # write the C# trees again (needs dotnet and Vixen)
```

## The command line

The compiler's command line is the executable `raven` (`src/bin/raven.sb`, the package's
executable target; the library is every module under `src/`, and `Raven.Cli` is the command).

```sh
sable build                             # target/dev/raven, unoptimised, with debug information
sable build --release                   # target/release/raven, optimised
sable test                              # every test; the CLI's are tests/Raven.Cli/
sable test --filter 'file:*Raven.Cli*'  # only those
```

`sable test` does not build the executable: the one test that runs it as a child process
(`CliTests.theBuiltExecutableRunsTheCommand`) skips, saying so, unless `sable build` has made a
`target/dev/raven` or `target/release/raven` newer than the sources. Every other CLI test runs the
command in process.

```sh
target/release/raven compile --target glsl tests/fixtures/lambert.rvn out
# out/Lambert.vert.glsl, out/Lambert.frag.glsl

target/release/raven compile -t spirv tests/fixtures/lambert.rvn out \
    --emit-listing --emit-reflection --emit-effect -v
# out/Lambert.vert.spv and .spvasm, the same for .frag, Lambert.rvnfx, Lambert.reflect.json

target/release/raven compile Library/Core/Math.rvn libs --emit-library
# libs/Math.rvnlib, which another compilation takes with --reference libs/Math.rvnlib
```

`raven compile <input> <output> [options]`: the input is a `.rvn` file; the output is a file when
it has an extension (and then the shader must make exactly one unit) and a directory otherwise,
created if it is missing.

| Option | |
|---|---|
| `-t`, `--target <name>` | the backend: `glsl` (the default) or `spirv` |
| `-D`, `--define <Name[=Value]>` | a `[Permutation]` key's value; a bare name means `true` |
| `-C`, `--compose <slot=Shader>` | fill a `compose` slot; `Lit.diffuse=Lambert` names the shader too |
| `-r`, `--reference <file.rvnlib>` | bind against a compiled library, linking in only what is reached |
| `-s`, `--source <file.rvn>` | another source file of the same compilation |
| `--shader <Name>` | write only this shader (the compilation is still every input) |
| `--emit-library` | write a `.rvnlib` of the inputs instead of generating for a target |
| `--emit-ir` | also write the IR dump |
| `--emit-listing` | for SPIR-V, also write the readable listing (`.spvasm`) |
| `--emit-reflection` | also write each shader's reflection as JSON (`.reflect.json`) |
| `--emit-effect` | also write each shader's compiled effect (`.rvnfx`) |
| `--capabilities` | print the target features each shader requires |
| `-v`, `--verbose` | name every file as it is written |
| `--no-color` | never colour the diagnostics (they are coloured only on a terminal, and not with `NO_COLOR` set or `TERM=dumb`) |
| `-h`, `--help` | the help |

The options that take a value may be given more than once (`-D A -D B=2`). The exit code is 0 when
everything was written, 1 when the shader has errors, and 2 when the command line, an input, a
reference or the output path is wrong.

## Overview

- The language is inspired by TypeScript, C#, Kotlin and the Stride shading language.
- The compiler's API is shaped like Roslyn's: a lossless syntax tree (green and red nodes, every
  byte of the file in a token or its trivia), a semantic model over it, diagnostics with stable
  codes.
- It targets GLSL and SPIR-V; HLSL and Metal later.
- A shader library is compiled once and distributed; its effects compose.

## Not supported compared to Roslyn

Never had them:

- goto_statement, labeled_statement, lock_statement
- throw_statement, throw_expression, try_statement
- unsafe_statement, yield_statement
- stack_alloc_array_creation_expression
- function pointers, `ref readonly` types, `scoped` types

**Removed, because a GPU has no way to represent them:**

- **lambdas** — no function pointers, no closures
- **nullable types (`T?`), `null`, `??`, `??=`, postfix `!`** — there are no null references
- **anonymous objects** — no boxing, no dynamic dispatch
- **`char` and character literals**
- **`long`** — no 64-bit integers
- **`object`**
- **`string` as a type.** String *literals* still exist, because attribute arguments such as
  `[Semantic("SV_Target")]` are compile-time metadata. Using one as a value is an error.
- **String interpolation**, which follows from the line above: an interpolation is an expression
  whose value is a `string`. `$` is `RVN1002` and the lexer carries it as trivia.

An integer literal too large for `int` takes the `uint` shape rather than widening to a type that
does not exist.

## Language Example

```typescript
package Vixen.Shaders

shader Lambert {
    const val Ambient = 0.1

    var world: mat4
    var lightDirection: float3
    var baseColor: float4 = float4(1, 1, 1, 1)

    var albedo: Texture2D
    var albedoSampler: Sampler

    // Get-only, because a uniform is host state: a shader can derive a value from a binding
    // but never store back into one (RVN2119). A writable value is a local or an RWBuffer.
    var exposure: float {
        get => baseColor.a
    }

    func Diffuse(normal: float3): float {
        val ndotl = dot(normalize(normal), normalize(-lightDirection))
        return max(ndotl, Ambient)
    }

    [VertexShader]
    [Semantic("SV_Position")]
    func Vertex(position: float3): float4 {
        return world * float4(position, 1)
    }

    [FragmentShader]
    [Semantic("SV_Target")]
    func Fragment(normal: float3, uv: float2): float4 {
        val sampled = albedo.Sample(albedoSampler, uv)
        val lit = Diffuse(normal)
        return float4(sampled.rgb * baseColor.rgb * lit, sampled.a)
    }
}

struct Ray {
    var origin: float3
    var direction: float3

    func At(t: float): float3 => origin + direction * t
}
```

The full syntax sample lives in [`Library/Example1.rvn`](Library/Example1.rvn), and a compute
shader in [`Library/Example2.rvn`](Library/Example2.rvn).

A file holds a `package` line, its imports, and **type declarations only** — `shader`, `struct`,
`protocol`, `enum`. There are no free functions and no package-level constants. A helper is a
`static func` on a field-less struct, which is what [`Library/Core/Math.rvn`](Library/Core/Math.rvn)
does: a field-less struct costs nothing — it never reaches the IR, only its functions do. A member
written straight into a file parses, and is `RVN2054` when it is bound.

### Line breaks

A newline ends a statement, so it is a terminator nearly everywhere. Inside the parentheses of a
signature or a call it is layout instead, and a wide one may be broken over lines:

```typescript
shader Fade {
    var world: mat4

    static func March(
        origin: float3,
        direction: float3,
        maxDistance: float,
        maxSteps: int,
        threshold: float
    ): float3 {
        var travelled = 0f

        for (step in 0 .. maxSteps - 1) {
            travelled = min(travelled + threshold, maxDistance)
        }

        return origin + normalize(direction) * travelled
    }

    [VertexShader]
    [Semantic("SV_Position")]
    func Vertex(position: float3, normal: float3): float4 {
        val marched = March(
            position,
            normal,
            4f,
            8,
            0.01f
        )

        return world * float4(marched, 1f)
    }
}
```

**Three positions, not "anywhere inside the parens"**: after the `(`, after each `,`, and before
the `)`. Nothing in the grammar begins with a `,` or a `)`, so a newline in front of one cannot be
the end of anything — which is what makes these three safe and the rest not. A newline in the
middle of a parameter or an argument is still a terminator, and still an error.

The newlines are trivia, so the tree still reproduces the file, and a signature reads the same
however it is laid out.

A binary expression cannot be broken over lines: grouping parentheses are not a call's, so
`(\n a\n + b\n)` is `RVN1001`, and so is trailing the operator. Leading it,

```typescript
delta.position = delta.position
    + float3(…) * weight          // not a continuation: a second statement
```

parses into *two* statements, because a newline ends one; `RVN2141` refuses the second. Name the
operand in a `val`, or use `+=`.

## License

Apache-2.0: see [LICENSE](LICENSE). Copyright (c) Rikarin.
