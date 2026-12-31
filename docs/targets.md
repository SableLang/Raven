# Targets

What a shader means is the same on every target. This page has what differs around it: where a host finds the
resources, what a device must have, and what is refused. A refusal is the error `RVN4001`, at its place in the
source.

- [GLSL and SPIR-V](#glsl-and-spir-v)
- [WGSL](#wgsl)
- [GLSL ES](#glsl-es)
- [Metal](#metal)

On every target, clip space has y up and depth from 0 to 1.

## GLSL and SPIR-V

`--target glsl` writes GLSL 4.50 for Vulkan, or 4.60 for a stage that traces rays, and `--target spirv` writes SPIR-V. The two bind alike: a resource is at
the descriptor set and the binding that the reflection gives. `--capabilities` prints the device features that a
shader asks for.

The GLSL requires these extensions, each only in a stage that needs it:

| Extension | For |
|---|---|
| `GL_EXT_samplerless_texture_functions` | `Load`, `GetDimensions` and `GetLevelCount` of a texture |
| `GL_EXT_ray_query` | an `AccelerationStructure` |
| `GL_EXT_control_flow_attributes` | `[Unroll]`, `[Loop]`, `[Branch]` and `[Flatten]` |
| `GL_EXT_nonuniform_qualifier` | an array of textures or samplers that is indexed by what is no constant |
| `GL_EXT_shader_explicit_arithmetic_types_int64` | `long` and `ulong` |
| `GL_EXT_shader_atomic_int64` | atomic operations on them |

- **`[NoContraction]`** is `precise` in GLSL and the decoration `NoContraction` in SPIR-V.

- **Refused** with RVN4001 by `spirv`, and so by `essl` and `metal`, which are made from it, as the specification has
  a limit there:
  - a function of more than 255 parameters
  - a struct, or the uniform values of one set together, of more than 16,383 members
  - structs nested more than 255 deep
  - an array literal, or another value made at once, of more than about 65,500 elements
  - a copy of more than 16,384 values in or out of a buffer, which would be as many instructions

## WGSL

`--target wgsl` writes WGSL, WebGPU's language and the only one a browser takes, one `.wgsl` per entry point.
The function is called `main`.

- **Where things are.** A descriptor set is the `@group` of its number, and bindings, locations and the offsets in
  a buffer are those of the reflection, as for `spirv`: a host that binds one binds the other.
- **A barrier** has to be where every invocation of a workgroup comes, and a browser refuses one after a branch or
  a `return` that it cannot tell they all take alike. `memoryBarrierShared()`, `memoryBarrierBuffer()` and
  `memoryBarrierImage()` wait for the workgroup too, as WGSL has no barrier that only orders, so this is true of
  them as well. Raven does not check either.
- **A derivative** in such a place, and `Sample` is one, is undefined as in the other targets. The module says
  `diagnostic(off, derivative_uniformity)`, or a browser would refuse it.
- **`discard`** makes the pixel a helper, which goes on with no effect, where the other targets stop it. In a stage
  that has a loop, it leaves the stage, as the loop might have no end for the pixel.
- **`[NoContraction]`** has no word in WGSL (`RVN4003`).
- **What a device must have.** The formats of a storage image that WebGPU has not in its core, such as `rg16f`, need
  the feature `texture-formats-tier1`, and a stage may use only as many buffers as the device allows, which may be
  8. A workgroup may have 256 invocations in all, and be 256 wide in x and in y and 64 in z, unless the host asks
  for more when it requests the device. Raven checks none of these.
- **Refused** with RVN4001: push constants (a uniform does the same), `double`, 64-bit integers, ray queries, arrays of
  textures and of samplers, `SV_PrimitiveID`, a buffer or a storage image that a vertex stage writes to, and a storage image that one stage both reads and writes, unless it is
  `r32f`, `r32i` or `r32ui`.

## GLSL ES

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
- <a id="gles-depth"></a>**The depth of `gl_Position`** is from 0 to `w`, as on every target, where OpenGL ES and WebGL 2 clip from
  `-w` to `w`. The host changes it, or half of the depth buffer is unused and nothing is clipped at the near
  plane. Either it calls `glClipControlEXT(GL_LOWER_LEFT_EXT, GL_ZERO_TO_ONE_EXT)`, where there is
  `EXT_clip_control`, or it wraps the `main` of the vertex stage before it compiles the text:

  ```glsl
  #define main shaderMain
  // the file from here on, after its #version and its #extension lines
  #undef main
  void main() {
      shaderMain();
      gl_Position.z = 2.0 * gl_Position.z - gl_Position.w;
  }
  ```

- <a id="gles"></a>**`SV_Position` of a fragment stage** counts y from the bottom of the render target, as `gl_FragCoord`
  does there, where the other targets count from the top. A shader that needs the other takes the height from a
  uniform: `height - position.y`.
- **A name can change** on the way: `größe` is `gr_e`, `a__b` is `a_b`, `sample` is `_sample`. Of two that would be
  written alike in a program, one gets a number.

- **`noperspective`** is in no version. The output requires `GL_NV_shader_noperspective_interpolation`, which
  not every device has; the compiler says so (`RVN4003`).
- **Refused** with RVN4001: `double`, 64-bit integers, ray queries, bindless textures and arrays of samplers,
  which GLSL ES has not, and compute, storage buffers, storage images, arrays of textures and cube arrays, which
  3.00 has not (arrays of textures and cube arrays need 3.20). A function that a version has not is
  refused too: the [table of functions](language.md#functions) says from which version it is. A storage image has one of the thirteen formats ES knows, and is only
  read or only written in a stage unless it is `r32f`, `r32i` or `r32ui`. Of an array of arrays, 3.00 can read and write an element, and copy no row.

## Metal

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
- **`ddx_fine`, `ddx_coarse`** and their like are Metal's one derivative. The compiler says so (`RVN4003`).
- **An unbounded array** has room for 128 elements where another array of the same set comes after it, as
  element 128 would be the first of that one. The compiler says so (`RVN4003`). Declare it last, or in a set
  of its own, for more.
- **Refused** with RVN4001: `double` and 64-bit atomics, which Metal has not, and a
  shader with more bindings, elements or push constants than there is room for.
