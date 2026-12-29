# Raven
### Universal Shader Compiler

Raven is a shading language and its compiler, written in [Sable](https://github.com/Rikarin/Sable).
One `.rvn` source compiles to GLSL, SPIR-V, WGSL, GLSL ES and Metal Shading Language, with reflection a renderer can bind from,
and a shader library is compiled once into a `.rvnlib` that other shaders link against.

- The language takes after TypeScript, C#, Kotlin and the Stride shading language: shaders,
  structs, protocols and enums, with inheritance, `compose` slots and `[Permutation]` keys.
- The compiler is a library too: a lossless syntax tree (every byte of the file is in a token or
  its trivia) with incremental reparsing, a semantic model over it, and diagnostics with stable
  `RVN` codes, which [docs/diagnostics.md](docs/diagnostics.md) lists.
- It depends on nothing but the Sable toolchain. Only the GLSL ES and Metal targets need another
  library, SPIRV-Cross, which is opened when one of them is used.

## Building

With the [Sable toolchain](https://github.com/Rikarin/Sable) installed (the version in
`sable-toolchain`):

```sh
sable build --release       # target/release/raven
sable test                  # the tests
```

`sable build` without `--release` makes `target/dev/raven`, unoptimized and with debug information.

## As a Sable command

A Sable project can run Raven as `sable raven`, at a version its lock file holds. Name it in the
project's `package.sb`:

```swift
tools: [.package(.git("raven", "https://github.com/SableLang/Raven", branch: "master"), executables: ["sable-raven"])],
```

```sh
sable raven compile shader.rvn out
```

Sable builds it the first time it is run. The arguments and exit codes are those of `raven`, below.

## The command line

```sh
raven compile --target glsl tests/fixtures/lambert.rvn out
# out/Lambert.vert.glsl, out/Lambert.frag.glsl

raven compile -t spirv tests/fixtures/lambert.rvn out \
    --emit-listing --emit-reflection --emit-effect -v
# out/Lambert.vert.spv and .spvasm, the same for .frag, Lambert.rvnfx, Lambert.reflect.json

raven compile Library/Core/Math.rvn libs/Math.rvnlib --emit-library
# a library, which another compilation takes with --reference libs/Math.rvnlib
```

`raven compile <input> <output> [options]`: the input is a `.rvn` file. The output is a file when
it has an extension (and then the shader must make exactly one unit) and a directory otherwise,
created if it is missing.

| Option | |
|---|---|
| `-t`, `--target <name>` | the backend: `glsl` (the default), `spirv`, `wgsl`, `essl`, `essl310`, `essl320`, or `metal` |
| `-D`, `--define <Name[=Value]>` | a `[Permutation]` key's value; a bare name means `true`, and `Shader.Name` is for the shader that declares it alone. A name that nothing has is a warning, as it is for `-C` |
| `-C`, `--compose <slot=Shader>` | fill a `compose` slot; `Lit.diffuse=Lambert` names the shader too |
| `-r`, `--reference <file.rvnlib>` | bind against a compiled library, linking in only what is reached |
| `-s`, `--source <file.rvn>` | another source file of the same compilation |
| `--shader <Name>` | write only this shader (the compilation is still every input, and each shader in it is lowered, as what is wrong in one is reported); `Package.Name` where two have one name |
| `--emit-library` | write a `.rvnlib` of the inputs instead of generating for a target; of the options below, only `--emit-ir` goes with it |
| `--emit-ir` | also write the IR dump |
| `--emit-listing` | for SPIR-V, also write the readable listing (`.spvasm`) |
| `--emit-reflection` | also write each shader's reflection as JSON (`.reflect.json`) |
| `--emit-effect` | also write each shader's compiled effect (`.rvnfx`), what a runtime loads |
| `--capabilities` | print the target features each shader that is written requires |
| `-v`, `--verbose` | name every file as it is written |
| `--deny-warnings` | fail when there is a warning, with status 1, and write nothing |
| `--no-color` | never color the diagnostics (they are colored only on a terminal, and not with `NO_COLOR` set or `TERM=dumb`) |
| `-h`, `--help` | the help |

`-D`, `-C`, `-r`, `-s` and `--shader` may be given more than once (`-D A -D B=2`), and each takes
every value up to the next option (`-D A B=2`), so give them after the input and the output:
`raven compile lit.rvn out -D A B=2`. `raven --version` prints the version, and those of the
formats it writes. The exit code is 0 when everything was written, 1 when the
shader has errors, and 2 when the command line, an input, a reference or the output path is wrong, or
SPIRV-Cross is missing where a target needs it.

The `essl` targets (GLSL ES 3.00, 3.10 and 3.20) and the `metal` target go through SPIRV-Cross's C library, loaded
when one is used: `RAVEN_SPIRV_CROSS` names the file, and where that is not set
`libspirv-cross-c-shared` is looked up by the system loader, then in `/opt/homebrew/lib` and
`/usr/local/lib`. The other targets need nothing installed.

The names of the files do not say the target: `glsl` and `essl` both write `<Shader>.<stage>.glsl`, and an
effect is `<Shader>.rvnfx` for every one. Give each target an output directory of its own.

### WGSL

`--target wgsl` writes WGSL, WebGPU's language and the only one a browser takes, one `.wgsl` per entry point.
The function is called `main`.

- **Where things are.** A descriptor set is the `@group` of its number, and bindings, locations and the offsets in
  a buffer are those of the reflection, as for `spirv`: a host that binds one binds the other.
- **Clip space** is as in the other targets: y up, depth from 0 to 1.
- **A barrier** has to be where every invocation of a workgroup comes, and a browser refuses one after a branch or
  a `return` that it cannot tell they all take alike. `memoryBarrierShared()` waits for the workgroup too, as WGSL
  has no barrier that only orders. Raven does not check either.
- **A derivative** in such a place, and `Sample` is one, is undefined as in the other targets. The module says
  `diagnostic(off, derivative_uniformity)`, or a browser would refuse it.
- **`discard`** makes the pixel a helper, which goes on with no effect, where the other targets stop it.
- **`[NoContraction]`** has no word in WGSL (`RVN4003`).
- **What a device must have.** The formats of a storage image that WebGPU has not in its core, such as `rg16f`, need
  the feature `texture-formats-tier1`, and a stage may use only as many buffers as the device allows, which may be
  8. Raven does not check either.
- **Refused** with RVN4001: push constants (a uniform does the same), `double`, 64-bit integers, ray queries, arrays of
  textures and of samplers, `SV_PrimitiveID`, and a storage image that one stage both reads and writes, unless it is
  `r32f`, `r32i` or `r32ui`.

### GLSL ES

`--target essl` writes GLSL ES 3.00, `essl310` 3.10 and `essl320` 3.20.

A host finds what it binds by name, after the link. The reflection of such a compilation (`--emit-reflection`,
and the one in a `.rvnfx`) has them under `Names`, each with what it is of:

- **A texture and its sampler** are one uniform, called as the texture. A texture read through two samplers is
  two uniforms, `albedo_linear` and `albedo_point`, in every stage of the shader. `Sampler` is empty for a
  texture that is only fetched from.
- **Uniform blocks and storage buffers** are found by the block's name: `LitPerFrameUniforms`, `particlesBlock`.
  From 3.10 on they have a binding point in the text, `Slot`: ES has no sets, so the blocks of a shader are
  counted from 0 through all its sets, and so are its storage buffers, and its storage images.
- **Push constants** are a uniform of a struct, `litPushConstants`, to be set field by field.
- **`SV_InstanceID`** begins at the draw's first instance. The host sets `uniform int SPIRV_Cross_BaseInstance` to
  it.
- **A name can change** on the way: `größe` is `gr_e`, `a__b` is `a_b`, `sample` is `_sample`.

- **`noperspective`** is in no version. The output requires `GL_NV_shader_noperspective_interpolation`, which
  not every device has; the compiler says so (`RVN4003`).
- **Refused** with RVN4001: `double`, 64-bit integers, ray queries, bindless textures and arrays of samplers,
  which GLSL ES has not, and compute, storage buffers, storage images, arrays of textures and cube arrays, which
  3.00 has not (cube arrays need 3.20). A storage image has one of the thirteen formats ES knows, and is only
  read or only written in a stage unless it is `r32f`, `r32i` or `r32ui`. Of an array of arrays, 3.00 can read and write an element, and copy no row.

### Metal

`--target metal` writes Metal Shading Language source, one `.metal` per entry point. It needs MSL 3.2
(macOS 15) and a GPU with argument buffers of tier 2. The function is called `main0`, as MSL allows no
`main`. The resources are where
[Platform's graphics-metal](https://github.com/SableLang/Platform) binds them:

| What | Where |
|---|---|
| descriptor set `n` | `[[buffer(n)]]`, an argument buffer |
| push constants, 4,096 bytes at most | `[[buffer(8)]]` |
| vertex input at location `l` | `[[attribute(l)]]`; the host's vertex descriptor says which buffer |
| binding `b` of a set (0 to 119), not an array or an array of one | id `b` |
| element `e` of binding `b`, an array of up to 128 or an unbounded one | id `128 × (b + 1) + e` |
| a pointer to the sizes in bytes of the set's storage buffers (`uint`s, by id) | id 120 |

A descriptor is eight bytes at eight times its id: a buffer's address, or the resource id of a
texture, a sampler or an acceleration structure. `[[buffer(10)]]` is declared where a shader asks for
a buffer's `Length`, and is never read.

- **Workgroup size.** Metal takes it with the dispatch and not from the shader, so a host reads it
  from the reflection: `workgroupSize`, or `WorkgroupSize` in the `.reflect.json` and the `.rvnfx`.
- **A dispatch from a base** gives it as `[[grid_origin]]`, in threads.
- **Clip space** is as in the other targets: y up, depth from 0 to 1.
- **An unbounded array** has room for 128 elements where another array of the same set comes after it, as
  element 128 would be the first of that one. The compiler says so (`RVN4003`). Declare it last, or in a set
  of its own, for more.
- **Refused** with RVN4001: `double` and 64-bit atomics, which Metal has not, and a
  shader with more bindings, elements or push constants than there is room for.

## Using the compiler as a library

Each stage is a module under `src/`: `Raven.Syntax` and `Raven.Parsing` (the tree and the parser),
`Raven.Binding` (the `Compilation`, its symbols and semantic model), `Raven.Lowering` and `Raven.IR`,
the backends in `Raven.CodeGen.Glsl`, `Raven.CodeGen.Spirv` and `Raven.CodeGen.Wgsl` (picked by name through
`Raven.CodeGen.Targets`), `Raven.Reflection` and `Raven.Artifacts` (`.rvnfx`, `.rvnlib`), and
`Raven.Transpile` (`essl`, `metal`). `Raven.Diagnostics` has Raven's diagnostic descriptors; the texts,
diagnostics and their formatting (`SourceText`, `Diagnostic`, `DiagnosticBag`,
`DiagnosticFormatter`) are Sable.Syntax's.

```sable
let tree = RavenSyntaxTree.parse("package A\n\nshader S {\n    [FragmentShader]\n    func Fragment(): float4 => float4(1)\n}\n", path: "S.rvn")
let compilation = Compilation.create("Example", [tree])
let (lowered, diagnostics) = compilation.lowerAndVerify()
let bag = DiagnosticBag()
let units = TargetBackends.create("glsl")!.generate(lowered, bag)
// units[0].code is the fragment shader's GLSL
```

## The language

```typescript
package Game.Shaders

shader Lambert {
    const val Ambient = 0.1

    var world: mat4
    var lightDirection: float3
    var baseColor: float4 = float4(1, 1, 1, 1)

    var albedo: Texture2D
    var albedoSampler: Sampler

    // What the vertex stage gives the fragment stage.
    stream var normal: float3
    stream var uv: float2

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
    func Vertex(position: float3, normalOS: float3, texCoord: float2): float4 {
        normal = (world * float4(normalOS, 0)).xyz
        uv = texCoord
        return world * float4(position, 1)
    }

    [FragmentShader]
    [Semantic("SV_Target")]
    func Fragment(): float4 {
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
        var traveled = 0f

        for (step in 0 .. maxSteps - 1) {
            traveled = min(traveled + threshold, maxDistance)
        }

        return origin + normalize(direction) * traveled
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

The last entry of a signature, a call, an `enum` or a collection `[a, b]` may have a comma after
it, so that each can be on a line that looks like the others.

The body of an `if`, an `else`, a `for`, a `while` or a `repeat` is a `{ … }` or a single
statement, and may stand on the next line: nothing can end between the `)` and it. The `{` of a
`switch` may too; that of a declaration stays on the line of its name. An `else` may
start a line, as no statement does.

A `}` ends what is before it, so a body may be on one line: `{ return }`,
`struct P { var x: float }`.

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

### Comparisons and casts

`<` after a name opens type arguments when a `>` closes a list of types and nothing that begins an
operand follows it: `f(a < b, c > d)` is two comparisons. A `(` after the `>` makes a generic call, so
`a < b, c > (d)` calls `a<b, c>`; write `(c > (d))` for the comparison.

`(a) - b` with a plain name in the parentheses is a difference, and `(int) -b` is a cast: only a
predefined type is known to be one there. For a type of your own, write `(T)(-b)`.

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
it. So it is a rule about the *call*, checked after overload resolution (`RVN2130`) and honored by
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
tie-breaking would decide the width of an operation whose width is the point. A *constant* still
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
reading stage agree on it without either knowing about the other. A fragment stage's own parameters are located
*after* the streams. A vertex stage's are its attributes, whose locations are apart from the streams': they
start at 0, whatever streams the shader has, and a stream that the vertex stage reads is an attribute after
them. The reflection reports them.

A stage that reads a stream on a path that has not written it reads what the stage before wrote, so
the stream is an input of the stage too. What a fragment stage writes to one stays inside the stage.
A stream is a scalar or vector of 32-bit components.

A stream is not a binding — no descriptor, nothing the host writes — and it does not cross a `.rvnlib`
boundary, because its location belongs to the shader that declares it.

### What a stage takes and gives

A parameter of a vertex stage is a vertex attribute, and one of a fragment stage a value from the stage
before. Each is a scalar or a vector of 32-bit components: a struct is not taken apart, so give its parts
as parameters, or as streams between the stages. A vertex stage writes only its position and its streams,
so a fragment stage of the same shader takes the rest from streams too (`RVN3022`). A `[Semantic]` that starts with `SV_` names what the
pipeline supplies or takes instead, and one that the stage has not is an error (`RVN2180`):

| Stage | `[Semantic(…)]` | Type | |
|---|---|---|---|
| vertex, parameter | `SV_VertexID`, `SV_InstanceID` | `int` | |
| vertex, result | `SV_Position` | `float4` | what a `float4` without a semantic is too |
| fragment, parameter | `SV_Position` | `float4` | the pixel, its depth and 1/w |
| fragment, parameter | `SV_IsFrontFace` | `bool` | |
| fragment, parameter | `SV_PrimitiveID`, `SV_SampleIndex`, `SV_Coverage` | `int` | in GLSL ES from 3.20 |
| fragment, result | `SV_Target0` to `SV_Target7` | a scalar or vector | `SV_Target` is the first |
| fragment, result | `SV_Depth` | `float` | in place of the depth of the triangle |
| fragment, result | `SV_Coverage` | `int` | the samples that are written, a bit each; in GLSL ES from 3.20 |

A fragment stage gives one value, or a struct with one in each field. A field without a semantic is the
render target after the one before it, and two at one target are `RVN2181`.

```typescript
struct Targets {
    var color: float4
    [Semantic("SV_Target2")] var normal: float4
    [Semantic("SV_Depth")] var depth: float
}
```

### Textures

`Texture2D`, `Texture3D`, `TextureCube`, `Texture2DArray` and `TextureCubeArray` are sampled through a
`Sampler`; `DepthTexture2D`, `DepthTexture2DArray` and `DepthTextureCube` are compared through a
`ComparisonSampler`.

| Method | Of | What it gives |
|---|---|---|
| `Sample(s, at)`, `SampleBias(s, at, bias)` | textures | a `float4` at the level that the pixels beside it imply, or `bias` levels from it; in a fragment stage |
| `SampleLevel(s, at, level)`, `SampleGrad(s, at, ddx, ddy)` | textures | the same at a level, or by gradients; in any stage |
| `Gather(s, at)` | textures but `Texture3D` | the first component of the four texels that a sample would mix; GLSL ES has it from 3.10 |
| `SampleCompare(c, at, depth)`, `SampleCompareLevelZero(c, at, depth)` | depth textures | how much of it passes the comparison; the second is for any stage |
| `GatherCompare(c, at, depth)` | depth textures | the four comparisons; GLSL ES has it from 3.10 |
| `Load(texel)` | all but the cubes | one texel, whose level is the last lane; a `float` of a depth texture, which GLSL ES has not |
| `GetDimensions()`, `GetDimensions(level)` | all | the size of the first level, or of that one |
| `GetLevelCount()` | all | how many levels there are; GLSL ES has it not |

`Texture2D<int4>` and the like have `Load`, `GetDimensions` and `GetLevelCount`. What a target has not is `RVN4001`
there. There are no offsets and no multisampled textures.

The layer of an array is the last lane of the coordinate, a whole number in a `float`, and a gradient has
none:

```typescript
val color = layers.Sample(linear, float3(uv, layer))          // Texture2DArray
val texel = layers.Load(int4(x, y, layer, level))
val light = probes.Sample(linear, float4(direction, probe))   // TextureCubeArray
val lit = shadows.SampleCompare(compare, float3(uv, cascade), depth)
```

`GetDimensions(level)` of an array is an `int3` whose last lane is how many layers there are, or how many
cubes. The index of an array of textures may be any integer. One that may differ between the pixels of a draw, such as a
varying, is marked as non-uniform, which asks a device for `shaderSampledImageArrayNonUniformIndexing` (the
capability `NonUniformIndexing`), and `essl` refuses it. A constant, a uniform and the counter of a loop are the
same for all, so a loop that looks for the index asks for nothing. A cube array is the capability `TextureCubeArray`, and GLSL ES has it only from 3.20: before, it is
`RVN4001`.

The reflection gives each texture and storage image the `Dimension` of its view (`Texture2D`,
`Texture3D`, `Cube`, `Texture2DArray` or `CubeArray`), which a bind group layout needs. The rest of what a
layout states of them is there too: a texture's `SampleType` (`Float`, `Int` or `UInt`; a `DepthTexture` has
none), and a storage image's `Format` (`rgba16f`) and `Access` (`ReadOnly`, `WriteOnly` or `ReadWrite`). The
access is what the stages do to the image, all of them together, and not what its type allows: one that is only
stored into is `WriteOnly`. An image that no stage uses is `ReadWrite`.

### Bits

`firstbitlow(x)` and `firstbithigh(x)` are the places of the lowest and the highest set bit, counted from
0, and `countbits(x)` is how many are set. Each takes an `int`, a `uint` or a vector of them and gives an
`int` for each lane. Where there is no such bit the first two give -1. For a negative `int`,
`firstbithigh` is the highest bit that is **clear**, as in HLSL and GLSL.

### Ranges

`for (i in a .. b)` takes `i` through each number from `a` to `b`, the end too. `a ..< b` leaves out the end, which is
what a count wants: `0u ..< count` has no turn for a `count` of 0, where `0u .. count - 1u` has all of them, as the
subtraction wraps. A range whose end is below its start has no turn, and one that ends at the largest value of its type
ends there.

### Functions

Beside those of the sections above and below, these are built in. `T` is a `float` or a vector of 2 to 4,
each lane on its own; `I` is an `int`, a `uint` or a vector of them, an `int64` or a `uint64`. A name is HLSL's where the two languages
differ.

| Function | What it gives |
|---|---|
| `abs`, `sign`, `min`, `max`, `clamp(x, min, max)` | of a `T` or an `I`; integers of two types, as in `min(i, u)`, are refused (`RVN2031`) |
| `floor`, `ceil`, `round`, `trunc`, `frac` | the usual parts of a `T`; `round` takes a half to the even number, and `frac(x)` is `x - floor(x)` |
| `saturate(x)` | `clamp(x, 0, 1)` |
| `sqrt`, `rsqrt`, `exp`, `exp2`, `log`, `log2`, `pow(a, b)` | `rsqrt(x)` is `1 / sqrt(x)`; `pow` of a negative number is undefined |
| `log10`, `fma(a, b, c)`, `mad(a, b, c)`, `ldexp(x, n)` | `fma` is `a * b + c` rounded once, and GLSL ES has it from 3.20; `mad` is the plain sum; `ldexp` is `x * 2^n` for an `int` `n` |
| `isnan`, `isinf`, `isfinite` | a `bool` for each lane |
| `sinh`, `cosh`, `tanh`, `sin`, `cos`, `tan`, `asin`, `acos`, `atan`, `atan2(y, x)`, `radians`, `degrees` | angles are in radians |
| `mod(a, b)` | of a `T` or an `I`: `a - b * floor(a / b)`, with the sign of `b`; `%` has the sign of `a`. Of integers it is an integer, worked out as one, and undefined for a `b` of 0 |
| `lerp(a, b, t)` or `mix`, `step(edge, x)`, `smoothstep(edge0, edge1, x)` | `t` is a `T` as `a` and `b` are; `smoothstep` wants `edge0` below `edge1` |
| `length`, `distance`, `dot`, `normalize`, `cross`, `reflect(incident, normal)`, `refract(incident, normal, eta)`, `faceforward(normal, incident, reference)` | `cross` takes `float3`s; `normalize` of a zero vector is undefined; `dot` takes integers too and gives one, which wraps |
| `float(b)`, `int3(b)`, `bool(x)`, `bool3(x)` | a truth as 1 or 0, and whether a number is not 0, lane by lane; never without being asked for |
| `mat3(m)`, `(mat2x3)m` | the upper left part of a larger matrix; there is no conversion to a larger one |
| `mul(a, b)`, `transpose(m)` | a matrix with a matrix, a vector or a `float`, as `*` |
| `determinant(m)`, `inverse(m)`, `outerProduct(column, row)` | the first two of a square matrix; `inverse` of one whose determinant is 0 is undefined |
| `all(b)`, `any(b)` | of a vector of `bool` or of numbers, where what is not 0 is true |
| `select(c, a, b)` | `a` where the `bool` lane of `c` is true and `b` where it is not; both are worked out |
| `reversebits(x)`, `bitfieldExtract(x, offset, count)`, `bitfieldInsert(x, insert, offset, count)` | of an `int`, a `uint` or a vector of them; a field that ends past bit 32 is undefined |
| `f32tof16`, `f16tof32` | a 16-bit float in the low half of a `uint`, lane by lane |
| `packHalf2x16`, `packUnorm2x16`, `packSnorm2x16`, `packUnorm4x8`, `packSnorm4x8`, `unpackHalf2x16`, `unpackUnorm2x16`, `unpackSnorm2x16`, `unpackUnorm4x8`, `unpackSnorm4x8` | a `float2` or `float4` in a `uint`, its first lane lowest, and back |
| `asfloat`, `asint`, `asuint` | the same bits as another type, lane by lane |
| `ddx`, `ddy`, `fwidth` | the change across a pixel, in a fragment stage; `fwidth(x)` is `abs(ddx(x)) + abs(ddy(x))` |
| `ddx_fine`, `ddx_coarse`, `ddy_fine`, `ddy_coarse` | the same, of the two pixels themselves or of the four; the capability `DerivativeControl`, which GLSL ES has not |
| `barrier()`, `memoryBarrierShared()`, `memoryBarrierBuffer()`, `memoryBarrierImage()` | in a compute stage: the first waits for the workgroup, the others order writes to `groupshared` variables, storage buffers and storage images |

Of a `double` and its vectors there are the first two rows, `sqrt`, `rsqrt`, `mod`, `lerp`, `mix`, `step`, `smoothstep`,
`length`, `distance`, `dot`, `normalize`, `fma`, `mad` and the tests. A constant alone is a `float` to a function:
`sqrt(0.5)` is one.

### Inheritance

A struct has at most one struct as its base, a shader at most one shader, and either any number of protocols
(`RVN2183`). A type has what its base has, and `override` replaces a method or a property: a call in the base's own
code reaches the replacement too, as does one through a `compose` slot. `base.F()` runs the base's version, and what
that calls is again the type's own. In a struct `base` is the value itself, so it reads and writes the same fields.
`override` has to replace something (`RVN2186`) of the same type (`RVN2187`), and replacing without the word is the
warning `RVN2188`. A field cannot be declared again (`RVN2001`), and what a protocol asks for has to be there
(`RVN2185`). A struct can derive from an instantiation, `struct D : Box<float2>`; a shader cannot derive from a generic one.

A shader also has its base's stages. One it declares itself takes the place of the base's, and a shader with a compute
stage takes no vertex or fragment stage, nor the other way round.

```typescript
package A

shader Fullscreen {
    stream var uv: float2

    [VertexShader]
    [Semantic("SV_Position")]
    func Vertex([Semantic("SV_VertexID")] id: int): float4 {
        uv = float2(float((id << 1) & 2), float(id & 2))
        return float4(uv * 2f - 1f, 0f, 1f)
    }

    func Color(): float4 => float4(uv, 0f, 1f)

    [FragmentShader]
    func Fragment(): float4 => Color()
}

// Has both stages, and its own color.
shader Checker : Fullscreen {
    override func Color(): float4 => base.Color() * frac(uv.x * 8f)
}
```

### Buffers as parameters

A function can take a `Buffer<T>` or an `RWBuffer<T>`, and is compiled once for each binding it is given, as neither
GLSL nor SPIR-V can pass one. A buffer is no value otherwise: a local, a result, a property and a type argument cannot
be one (`RVN2184`).

```typescript
shader Totals {
    var weights: Buffer<float>
    var costs: Buffer<float>
    var totals: RWBuffer<float>

    static func Sum(values: Buffer<float>): float {
        var sum = 0f
        for (i in 0 .. values.Length - 1) {
            sum += values[i]
        }

        return sum
    }

    [ComputeShader(1)]
    func Main() {
        totals[0] = Sum(weights)
        totals[1] = Sum(costs)
    }
}
```

### Attributes

| Attribute | Where | What it does |
|---|---|---|
| `[VertexShader]` | a shader's method | makes it the vertex stage's entry point |
| `[FragmentShader]` | a shader's method | makes it the fragment stage's |
| `[ComputeShader(x, y, z)]` | a shader's method | the same, with the [workgroup's size](#compute) |
| `[GeometryShader]` | a shader's method | refused on every target (`RVN2194`): there is no way yet to say what it takes and to emit a vertex |
| `[Semantic("SV_…")]` | an entry point's parameter, the method for its result, or a field of the struct a fragment stage returns | binds it to the pipeline: see [What a stage takes and gives](#what-a-stage-takes-and-gives), and [Compute](#compute) |
| `[Interpolation("…")]` | a stream, or a fragment stage's parameter | `smooth` (without it), `flat`, `noperspective` or `centroid`; integers are `flat` |
| `[PerFrame]` | a binding | puts it in descriptor set 0 |
| `[PerView]` | a binding | set 1 |
| `[PerMaterial]` | a binding | set 2, where one without any of these is too |
| `[PerDraw]` | a binding | set 3 |
| `[Bindless]` | a binding | set 4 |
| `[PushConstant]` | a uniform value | puts it in the push constants, of which Vulkan promises 128 bytes |
| `[Shared]` | a binding | is one resource with every other `[Shared]` one of its name in the shader and what it is composed of |
| `[DynamicOffset]` | a uniform value or a buffer | tells the host, through the reflection, that its set is bound at an offset for each draw |
| `[MaterialIndex]`, `[MaterialIndex("Key")]` | a `uint` a shader reads | makes set 2's uniform values one record of a buffer, indexed by it; with a key, in the variants where that `bool` permutation key is `true` |
| `[Format("…")]` | an `RWTexture2D` or `RWTexture3D`, a parameter too | its texel format, which it must have |
| `[Permutation]` | a shader's `val` | makes it a key that `-D` sets, a variant for each value |
| `[NoContraction]` | a method | keeps its multiplications and additions apart, so that two shaders that compute one value agree |
| `[Invariant]` | a vertex stage | has two shaders that compute its position by the same expressions from the same inputs give the same bits, on one device and target: for a depth pass and what is drawn over it |
| `[Unroll]` | a `for`, a `while` or a `repeat` | asks the driver for a copy of the body for each turn |
| `[Loop]` | a `for`, a `while` or a `repeat` | asks the driver for no such copies |
| `[Branch]` | an `if` or a `switch` | asks the driver to run only the side that is taken |
| `[Flatten]` | an `if` or a `switch` | asks the driver to run both sides and keep one's values |

The last four are hints: a driver may do otherwise, and no value depends on it. `metal` drops them.
One on another statement, or beside its opposite, is `RVN2201`.

An attribute that stands where nothing reads it, that is given more than it takes or that is written
twice is a warning. A second stage on a method and a `[Semantic]` without a name are errors.

```typescript
shader Blur {
    [PerFrame] var time: float
    [PushConstant] var strength: float

    [PerView] var source: Texture2D
    [Format("rgba16f")] var target: RWTexture2D<float4>

    [ComputeShader(8, 8)]
    func Main([Semantic("SV_DispatchThreadID")] id: uint3) {
        val at = int2(id.xy)
        target.Store(at, source.Load(int3(at, 0)) * strength * time)
    }
}
```

The formats are GLSL's 39: of floats `rgba32f`, `rgba16f`, `rg32f`, `rg16f`, `r11f_g11f_b10f`, `r32f`,
`r16f`, `rgba16`, `rgb10_a2`, `rgba8`, `rg16`, `rg8`, `r16`, `r8`, `rgba16_snorm`, `rgba8_snorm`,
`rg16_snorm`, `rg8_snorm`, `r16_snorm` and `r8_snorm`; and `rgba32`, `rgba16`, `rgba8`, `rg32`, `rg16`,
`rg8`, `r32`, `r16` and `r8` with `i` for `int` and with `ui` for `uint`, and `rgb10_a2ui`. The
component type of the image is the format's, and it has four lanes whatever the format has:
`RWTexture2D<float4>` for `r32f`.

An attribute of another name is ignored, with the warning `RVN2138`.

### Values, receivers and accessors

- `matRxC` has R rows and C columns, as HLSL's `floatRxC` has and unlike GLSL's `matCxR`: `mat2x3` is
  GLSL's `mat3x2`. `mat3` is `mat3x3`.
- An index gives a **column**, as in GLSL and unlike HLSL: `m[0]` of a `mat2x3` is a `float2`, and there are
  three. A constructor takes its elements column by column too: `mat2x3(1f, 2f, 3f, 4f, 5f, 6f)[0]` is
  `(1, 2)`.
- `m * v` takes a vector with a lane for each column and gives one for each row; `v * m` is the other way
  round. A transform of a position is `m * v`.
- In a buffer a matrix is its columns, one after the other. Each takes 8 bytes for two rows and 16 for three
  or four; in a uniform block it always takes 16. The reflection has the number as `MatrixStride`.
- The reflection has each member of a block with its `Offset`, and with `Dimensions` for the arrays around it,
  the outermost first: the `Length` and the `Stride` of each. In `lights[].bones[].m` there are two, and `m` of
  bone `j` of light `i` is `i` times the first stride and `j` times the second past the offset.
- A matrix made from one scalar has it in **every** element: `mat4(2f)` is not twice the identity.
- `%` keeps the sign of the dividend, for integers and floats, on every target.
- A struct or an array is copied whole between a buffer and a local. On `spirv`, `essl` and `metal` that is
  refused with RVN4001 for more than 16384 values: read the parts that are needed.
- An array, or a struct that holds one, is passed by value but not copied where nothing can tell: a function that
  only reads its parameter reads a uniform, a push constant or a read-only `Buffer` where it is. It is written once for
  each that it is called with (`Term_cascades`). What the function writes to, and what comes from a `RWBuffer`, is
  copied for the call.
- A method or a setter of a struct that writes a field changes the value it is called on. A receiver
  nothing can write to, a uniform or the result of a call for one, is `RVN3015`. `Rng(seed).Next()`, where the
  result is used and only the changed value is lost, is the warning `RVN3024`.
- A `static func` and an operator have no `self`: neither reads a field, a uniform for one, or calls a method that is
  not static (`RVN2189`).
- A call evaluates its receiver before its arguments, and those from left to right as they are written, named or not.
- An `inout` argument is copied in and copied back, and so is a receiver that the call changes: the receiver
  first, then the arguments from left to right. Of two that are the same storage, or part of one another, the
  later one stays.
- An assignment to a property runs its `willSet`, `set` and `didSet`, in that order. A `return` that
  would skip one of them is `RVN2153`.
- A struct field has no initializer (`RVN2150`): `P()` is zeroed, or as its `init` makes it, which
  starts with every field 0. A struct
  is built from its base's fields and then its own.
- Structs are compared by an `==` or `!=` they declare; there is none by default.
- A constant beside an operand that is none takes that one's type where it fits: `u + 1` is a `uint`, `f * 0.5` a
  `float` and `0 .. n` a range of `n`'s type. A real one beside an integer is a `float`. Alone, `0.5` is a `double`, and
  so is `0.5d` anywhere.
- A digit follows the point of a real literal: `1.0f` or `1f`, not `1.f`.
- The default of a parameter is a constant.
- The initial value of a binding is a constant scalar or vector (`RVN2154`): it is the host that writes it, from
  the reflection's `DefaultValue`.
- A struct without fields is a place for static functions and constants. A shader with a value of one, as a
  uniform, a field, an element or a local, is `RVN3026`.
- Calls that nest more than 400 deep are `RVN3025`.
- `ddx` and `ddy` need a fragment stage, however they are reached (`RVN3014`).
- Nesting deeper than the parser reads is `RVN1003`, and the rest of the file is skipped. Each `else if`
  nests in the one before it, so a chain of more than about 250 is `RVN1004`: write a `switch`.
  A library holds about 160 (`RVN5021`).
- An `import` that names no package of the sources and libraries given is a warning, `RVN2175`. A type name that two
  imported packages have is `RVN2174` where it is used: write it with its package.
- The label of a `case` need not be a constant: the labels are compared in order. Two that are the same constant are
  `RVN2164`.
- No name is taken by a target, with one exception: for `essl`, a texture, a storage image or a storage
  buffer may not be called as a built-in function of GLSL is, `mix` or `average` for one (`RVN2142`), as a
  host finds it by that name. A function or a type of such a name is written with a `_` after it.

## Libraries

`--emit-library` writes the functions, structs and shaders of its inputs to one `.rvnlib`, checked and
lowered, for any target. A compilation that names it with `--reference` links in what it reaches, without
the source.

A function in a library stands alone: it gets what it works on through its parameters. One that cannot is an
**error, and no library is written**:

| | |
|---|---|
| `RVN5001` | it reads a binding of its shader |
| `RVN5007` | it reads or writes a stream |
| `RVN5008` | it uses `groupshared` storage |
| `RVN5009` | it has a buffer as a parameter |

So a package of effects, whose functions read their shader's uniforms, is compiled from source with
`--source`; one of functions over values, such as `Library/Core`, can be a library.

- A type can derive from a library's. The library's code is compiled, though: where it calls a method that the
  derived type overrides, it is still the library's that runs, and reaching such a call is `RVN5020`.
- A generic is in a library as its declaration, with code only for the types the library's own code uses it
  with, which `RVN5014` says. A call for another type is `RVN5015`, so a library of generics is for `--source`.
- An entry point is left out, which `RVN5002` says. The rest of its shader is not.
- A `[Permutation]` key that a function reads has its value **when the library is built**; `RVN5006` warns of
  it, and a shader that inherits the key and is given another value is `RVN5018`. A key that no function of the
  library reads varies the shader that inherits it, as from source.
- A `compose` slot of a library's shader is filled **when the library is built** too, which `RVN5017` says; a
  `--compose` that names it with another shader is `RVN5018`.
- A library has the hash of each library it was built against, and is refused beside another version of one
  (`RVN5016`).
- A shader that has bindings, streams or `groupshared` variables cannot be inherited from a library, as it
  carries none (`RVN5010`).

## What the language leaves out

A GPU has no way to represent these, so the language does not have them:

- **lambdas**: no function pointers, no closures
- **nullable types (`T?`), `null`, `??`, `??=`, postfix `!`**: there are no null references
- **anonymous objects**: no boxing, no dynamic dispatch
- **`char` and character literals**, and **`object`**
- **`string` as a type.** String *literals* still exist, because attribute arguments such as
  `[Semantic("SV_Target")]` are compile-time metadata. Using one as a value is an error.
- **String interpolation**, which follows from the line above: an interpolation is an expression
  whose value is a `string`. `$` is `RVN1002` and the lexer carries it as trivia.
- **exceptions, `goto` and labels, `lock`, `yield`, `unsafe` and `stackalloc`**

`int64` and `uint64` exist for 64-bit atomics (see [Atomics](#atomics)); nothing widens into them
on its own. An integer literal too large for `int` is a `uint`, one too large for that an `int64` or a
`uint64`, and one that fits none is `RVN2147`, as is a real one its type cannot hold, and any constant that
the type it is given to cannot: `val x: int = 3000000000`. A literal written as bits is a pattern of them, so
`val x: int = 0xFFFFFFFF` is -1, and a conversion that is written wraps: `int(3000000000)`.

Arithmetic on integers wraps, signed or not and on every target: a sum, a difference, a product or a negation is
the low bits of the true one.

## License

Apache-2.0: see [LICENSE](LICENSE). Copyright (c) Rikarin.
