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
| 2 | Symbols and binding | **ported** |
| 3 | IR and lowering | **ported** |
| 4 | SPIR-V and GLSL code generation | **ported** |
| 5 | Reflection and artefacts (`.rvnfx`, `.rvnlib`), references and linking | **ported** |
| 6 | Command line (`raven`) and transpiler (the `essl` target) | **ported** |

Every phase is checked against the C# compiler on the shader library (`Library/`, 115 files) and
on the fixtures and test cases: the trees and diagnostics, the IR, the GLSL, SPIR-V and GLSL ES,
the reflection and the `.rvnfx` and `.rvnlib` bytes, which `tests/snapshots/` holds as the C#
compiler wrote them; and the whole library built by both command lines is the same, file for file.
[PORTING.md](PORTING.md) has the layout, the conventions, the state of each C# file, the timing,
and what Sable still lacks.

```sh
sable test                              # every test
sable test SnapshotTests                # the parser against the C# parser's trees
tools/snapshots/make-snapshots.sh       # write the C# snapshots again (needs dotnet and Vixen)
tools/library-build/build-library.py target/release/raven out   # build Library/ with the CLI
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
| `-t`, `--target <name>` | the backend: `glsl` (the default), `spirv`, or `essl` (GLSL ES 3.00 through SPIRV-Cross's C library, found at run time: `RAVEN_SPIRV_CROSS` names the file, else `libspirv-cross-c-shared` through the system loader) |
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

### Compute

A compute entry point declares its workgroup size on the stage attribute, so the size cannot be
separated from the stage it sizes:

```typescript
shader Threshold {
    var scale: float

    [ComputeShader(8, 8, 1)]
    func Main([Semantic("SV_DispatchThreadID")] id: uint3, [Semantic("SV_GroupIndex")] slot: uint) {
        val weight = float(id.x) * scale + float(id.y)
        // ...
    }
}
```

One to three dimensions; the ones not written are 1, so `[ComputeShader(64)]` means `(64, 1, 1)`.
The size is required rather than defaulted — a shader written for 64 invocations and dispatched as
if it were 1 reads out of bounds, and nothing downstream could tell a guessed size from a chosen
one.

A compute stage has no pipeline interface: nothing feeds a parameter from a vertex buffer and no
framebuffer takes a result. So it returns nothing, and every parameter must carry a dispatch
built-in:

| `[Semantic(…)]` | Type | GLSL | SPIR-V |
|---|---|---|---|
| `SV_DispatchThreadID` | `uint3` | `gl_GlobalInvocationID` | `GlobalInvocationId` |
| `SV_GroupID` | `uint3` | `gl_WorkGroupID` | `WorkgroupId` |
| `SV_GroupThreadID` | `uint3` | `gl_LocalInvocationID` | `LocalInvocationId` |
| `SV_GroupIndex` | `uint` | `gl_LocalInvocationIndex` | `LocalInvocationIndex` |

They are unsigned in both targets, so a signed declaration is refused rather than silently
converted. A `stream` is refused too — it is a location in the pipeline's interface, and a compute
dispatch has no pipeline.

A compute shader persists through a `RWBuffer<T>` or a storage image, coordinates with the other
invocations through the atomics below, and stages through the workgroup-shared memory below that.

### Workgroup-shared memory

`groupshared` declares storage one workgroup shares: one copy per group rather than one per
invocation, which is the whole difference between it and a local.

```typescript
shader Reduce {
    const val GroupSize: int = 64

    groupshared var tile: float[GroupSize]

    var input: Buffer<float>
    var output: RWBuffer<float>

    [ComputeShader(64)]
    func Main([Semantic("SV_DispatchThreadID")] id: uint3, [Semantic("SV_GroupIndex")] local: uint) {
        tile[int(local)] = input[int(id.x)]

        // Everybody has arrived, and everything they wrote is visible. Both halves, because the code
        // after a barrier is without exception code that reads what the others wrote.
        barrier()

        if (local == 0u) {
            var sum = 0f

            for (i in 0 .. GroupSize - 1) {
                sum = sum + tile[i]
            }

            output[int(id.x)] = sum
        }
    }
}
```

It is **not a binding**: no descriptor, no `(set, binding)`, nothing the host writes, and nothing in
the reflection. So declaring one never renumbers the resources around it.

`barrier()` is an execution barrier *and* a memory barrier over shared storage, which is what GLSL's
is in a compute stage. `memoryBarrierShared()` is the memory half alone, for where the arrival is
already established.

Five things a declaration cannot be, each reported where it is written: outside a shader (`RVN2131`),
also a `const`, a `[Permutation]` key, a `compose` slot or a `stream` (`RVN2132`), a descriptor
(`RVN2133`), initialized (`RVN2134` — workgroup storage starts undefined, so write it and then
`barrier()`), or read-only (`RVN2135` — nothing else can ever write it). And only a compute stage may
reach the storage or a barrier (`RVN3012`), decided by which stages call the code rather than by where
it is written.

### Atomics

An atomic is an indivisible read-modify-write of one integer in memory, and it answers with the value
that was there:

```typescript
shader Compact {
    var alive: Buffer<uint>
    var indices: RWBuffer<uint>
    var counter: RWBuffer<uint>
    var count: int

    [ComputeShader(64)]
    func Main([Semantic("SV_DispatchThreadID")] id: uint3) {
        val index = int(id.x)

        if (index >= count || alive[index] == 0u) {
            return
        }

        // The value that comes back is the slot. Every surviving invocation gets a different one,
        // and together they are exactly 0..n — which is stream compaction, and is the reason
        // atomics exist at all.
        val slot = atomicAdd(counter[0], 1u)
        indices[int(slot)] = uint(index)
    }
}
```

`atomicAdd`, `atomicMin`, `atomicMax`, `atomicAnd`, `atomicOr`, `atomicXor`, `atomicExchange` and
`atomicCompareExchange`, on `int`, `uint`, `int64` and `uint64`. Named as GLSL names them, because
that is what both a reader and the nearer target already say.

**The first argument is storage, not a value**, and that is the one unusual thing about them. Nothing
in a signature can say so: `inout` is the language's only by-reference direction and it is defined as
copy-in/copy-out, which is exactly what an atomic must not be — a copy has nothing indivisible about
it. So it is a rule about the *call*, checked after overload resolution (`RVN2130`) and honoured by
lowering, which takes the argument's place rather than loading it. `atomicAdd(count + 1u, 1u)` is
refused rather than quietly turned into an ordinary add.

They are free functions rather than members of `RWBuffer` so the target can be any place inside one —
`counts[i]`, but also `cells[i].population`, which a member taking an index could not reach.

**And it has to be memory more than one invocation reaches.** A local is a place and is refused: GLSL
admits only "shader block storage or shared variables", and an atomic on storage one invocation owns
has nothing to be indivisible against anyway. So the root is a writable resource — the dispatch's — or
a `groupshared` variable — the workgroup's. A read-modify-write **is** a write, so an atomic on a
read-only `Buffer<T>` is the same `RVN2119` a store would give, with the same one-character fix in its
message.

**Scalar integers only.** GLSL 4.5 core has no atomic on a float and none on a vector at all, so a
wider set would be a signature one backend could not emit. Both operands and the result are the
place's type, which is also what tells SPIR-V apart from GLSL here: `atomicMin` is one name for both
signednesses and `OpAtomicSMin`/`OpAtomicUMin` are two, so the split lives in the backend that needs
it.

**Both widths, and 64 bits is why the width is worth writing down.** `int64` and `uint64` are scalar
types spelled by name, and they exist for one job: a word wide enough to hold a depth above an id and
be `atomicMax`'d as a unit, which is what a single-pass software rasterizer resolves visibility with.

```typescript
val packed = (uint64(depth) << 32) | uint64(clusterId)
val previous = atomicMax(visibility[pixel], packed)
```

Nothing widens into 64 bits on its own — `uint64(x)` is written out, because a silent widening would
make both the 32-bit and the 64-bit overload of every atomic applicable to the same call, and
tie-breaking would decide the width of an operation whose width is the point. A *literal* still
widens, since it has no type of its own to be surprised by.

They are optional hardware everywhere — `VK_KHR_shader_atomic_int64` on Vulkan, SM6.6 on D3D12, absent
from WebGPU — so a shader using them reports **two** capabilities rather than one: `Int64` for the type
and `Int64Atomics` for the operation, because a device may offer the first without the second. There
are no 64-bit vectors, and a 64-bit value cannot cross a stage boundary: an interface slot is four
32-bit components wide, so a wide one would consume two locations and stop matching the numbers the
stream plan assigned.

Both targets get **device scope and relaxed semantics** — the same two constants glslang emits for the
same GLSL. Device because a storage buffer is visible to the whole dispatch, and a workgroup-scoped
atomic on one is correct for every dispatch small enough to be a single workgroup and wrong for every
one that is not.

### Streams

A `stream` is a value one pipeline stage writes and the next reads, declared once on the shader
instead of threaded through every signature between its producer and the pipeline:

```typescript
shader Lit {
    stream var normalWS: float3
    stream var uv: float2

    var world: mat4

    func WriteNormal(normal: float3) {
        normalWS = (world * float4(normal, 0f)).xyz
    }

    [VertexShader]
    func Vertex(position: float3, normal: float3, texcoord: float2): float4 {
        WriteNormal(normal)
        uv = texcoord
        return world * float4(position, 1f)
    }

    [FragmentShader]
    func Fragment(): float4 {
        val n = normalize(normalWS)
        return float4(n * 0.5f + 0.5f, uv.x)
    }
}
```

Nothing declares a direction. The vertex stage writes both streams, so both are its outputs; the
fragment stage reads both, so both are its inputs — worked out from what each stage's code does, which is why
`WriteNormal` can contribute one without any signature between it and the pipeline mentioning it.

A stream's location is its position in the shader's declaration list, so the writing stage and the
reading stage agree on it without either knowing about the other. The consequence is that a stage's own
parameters are located *after* the streams: adding a stream renumbers the vertex attributes, which the
reflection reports.

A stream is not a binding — no descriptor, nothing the host writes — and it does not cross a `.rvnlib`
boundary, because its location belongs to the shader that declares it.

## License

Apache-2.0: see [LICENSE](LICENSE). Copyright (c) Rikarin.
