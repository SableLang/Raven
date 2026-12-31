# Raven

Raven is a shading language, and a compiler that takes it to every graphics API you ship on. Write a
shader once in a `.rvn` file, and compile it to GLSL, SPIR-V, WGSL, GLSL ES or Metal.

- **One source for every target.** A shader means the same on each, and what a target does not have is
  reported at its line in your source.
- **Made for reuse.** Shaders have methods, structs, protocols and inheritance, slots that another shader
  fills, and keys that make variants.
- **Less to keep in step.** A value goes from the vertex stage to the fragment stage by being written and read:
  there are no `in` and `out` blocks to match, and no binding numbers to count.
- **Reflection included.** Raven writes the bindings, offsets, formats and vertex inputs of a shader as JSON,
  so your renderer can bind it without parsing anything.
- **A command and a library.** Compile in your build, or in your program with the
  [Sable](https://github.com/Rikarin/Sable) API.

## A first shader

```typescript
package Game.Shaders

shader Lambert {
    // What the application sets.
    var world: mat4
    var viewProjection: mat4
    var lightDirection: float3
    var albedo: Texture2D
    var albedoSampler: Sampler

    // What the vertex stage gives the fragment stage.
    stream var normal: float3
    stream var uv: float2

    func Diffuse(n: float3): float => max(dot(n, normalize(-lightDirection)), 0.1f)

    [VertexShader]
    [Semantic("SV_Position")]
    func Vertex(position: float3, normalOS: float3, texCoord: float2): float4 {
        normal = (world * float4(normalOS, 0f)).xyz
        uv = texCoord
        return viewProjection * world * float4(position, 1f)
    }

    [FragmentShader]
    [Semantic("SV_Target")]
    func Fragment(): float4 {
        val color = albedo.Sample(albedoSampler, uv)
        return float4(color.rgb * Diffuse(normalize(normal)), color.a)
    }
}
```

If you know HLSL, GLSL or TypeScript, most of it reads as you expect. The
[language reference](docs/language.md) has the rest.

## Get started

**1. Install the [Sable toolchain](https://github.com/Rikarin/Sable).** Raven is written in Sable and built from
source; there are no ready-made binaries yet.

**2. Install Raven:**

```sh
git clone https://github.com/SableLang/Raven
cd Raven
sable install --path .
```

This puts `raven` in `~/.sable/bin`. If your shell does not find it, add that folder to your `PATH`.

**3. Compile the shader above,** saved as `Lambert.rvn`:

```sh
raven compile Lambert.rvn out
```

You get a file for each stage, `out/Lambert.vert.glsl` and `out/Lambert.frag.glsl`. For another target, name it,
and ask for the reflection beside it:

```sh
raven compile Lambert.rvn out/vulkan --target spirv --emit-reflection
```

That writes `Lambert.vert.spv`, `Lambert.frag.spv` and `Lambert.reflect.json`.

Every option is in the [command line reference](docs/command-line.md).

## Targets

| `--target` | Output | For |
|---|---|---|
| `glsl` (the default) | GLSL 4.50, 4.60 with ray queries | Vulkan toolchains, and reading what a shader became |
| `spirv` | SPIR-V | Vulkan |
| `wgsl` | WGSL | WebGPU, in a browser or outside one |
| `essl`, `essl310`, `essl320` | GLSL ES 3.00, 3.10, 3.20 | OpenGL ES and WebGL 2 |
| `metal` | Metal Shading Language 3.2 | macOS 15 and later |

The `essl` and `metal` targets need the SPIRV-Cross library installed; the others need nothing else. What each target
can and cannot do, and where a host finds its bindings, is in [Targets](docs/targets.md).

## Use Raven in a Sable project

**As a build tool.** Name it in the project's `package.sb`:

```swift
tools: [.package(.git("raven", "https://github.com/SableLang/Raven", branch: "master"), executables: ["sable-raven"])],
```

Then everybody who builds the project has the same version, which the lock file holds:

```sh
sable raven compile shader.rvn out
```

**As a library,** to compile shaders while your program runs:

```sable
let tree = RavenSyntaxTree.parse("package A\n\nshader S {\n    [FragmentShader]\n    func Fragment(): float4 => float4(1)\n}\n", path: "S.rvn")
let compilation = Compilation.create("Example", [tree])
let (lowered, diagnostics) = compilation.lowerAndVerify()
let bag = DiagnosticBag()
let units = TargetBackends.create("glsl")!.generate(lowered, bag)
// units[0].code is the fragment shader's GLSL
```

[Using the compiler from Sable](docs/api.md) says which module has what.

## Documentation

| | |
|---|---|
| [Language reference](docs/language.md) | types, stages, textures, compute, attributes, built-in functions |
| [Command line](docs/command-line.md) | every option, the files that are written, the exit codes |
| [Targets](docs/targets.md) | WGSL, GLSL ES and Metal: what differs, and where resources are bound |
| [Libraries](docs/libraries.md) | compile shared code once into a `.rvnlib` |
| [Compiler API](docs/api.md) | Raven's modules, for a Sable program |
| [Diagnostics](docs/diagnostics.md) | every `RVN` code, and what it means |

[`Library/`](Library) has larger shaders to read: lighting models, post effects, terrain, water and particles.

## Status

Raven is at version 0.1.0. The language and the file formats can still change between versions, and a compiled
`.rvnfx` or `.rvnlib` is read only by a Raven of the same format version: `raven --version` prints both.

Found a bug, or something unclear? [Open an issue](https://github.com/SableLang/Raven/issues), with the
shader and the command. To work on Raven itself, start with [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Apache-2.0: see [LICENSE](LICENSE). Copyright (c) Rikarin.
