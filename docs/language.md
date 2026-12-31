# The Raven language

Raven takes after HLSL and TypeScript: a shader is a type with fields, methods and entry points. This page has all
of it. For a first look, start with the [README](../README.md).

**Basics:** [A file](#a-file) · [Line breaks](#line-breaks) · [Numbers](#numbers) ·
[Matrices](#matrices) · [Structs and methods](#structs-and-methods) ·
[Initializers and accessors](#initializers-and-accessors) · [Operators](#operators) · [Tuples](#tuples) ·
[Enums](#enums) · [Arrays](#arrays) · [Ranges](#ranges) ·
[Comparisons and casts](#comparisons-and-casts)

**Stages:** [What a stage takes and gives](#what-a-stage-takes-and-gives) · [Streams](#streams) ·
[Compute](#compute) · [Workgroup-shared memory](#workgroup-shared-memory) · [Atomics](#atomics)

**Resources:** [Bindings](#bindings) · [Textures](#textures) · [Storage images](#storage-images) ·
[Buffers as parameters](#buffers-as-parameters) · [Reflection](#reflection)

**Reuse:** [Generics](#generics) · [Importing the members of a type](#importing-the-members-of-a-type) ·
[Inheritance](#inheritance) · [Variants](#variants)

**Look up:** [Functions](#functions) · [Bits](#bits) · [Attributes](#attributes) · [Limits](#limits) ·
[What the language leaves out](#what-the-language-leaves-out)

An `RVN` code in the text is the diagnostic that reports the rule; [Diagnostics](diagnostics.md) lists them all.

## A file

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

    // A property. It can only be read, as the application sets what is behind it.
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

A file has a `package` line, its imports, and then types only: `shader`, `struct`, `protocol` and `enum`. There are
no free functions and no constants outside a type (`RVN2054`). Write a helper as a `static func` of a struct
without fields, which costs nothing.

- `val` is a value that does not change, `var` one that does, and `const val` a constant. There is no field that
  all values of a type share, so `static` is only for functions, properties and constants (`RVN2207`).
- A shader's own `var` is a [binding](#bindings): the application sets it, and the shader only reads it (`RVN2119`).
  What a shader writes is a local, a `stream` or an `RWBuffer`.
- `=>` gives a method or a property of one expression its body.

[`Library/Example1.rvn`](../Library/Example1.rvn) goes through the types, the statements and the expressions, and
[`Library/Example2.rvn`](../Library/Example2.rvn) is a compute shader.

An `import` that names no package of the sources and libraries given is a warning, `RVN2175`. A type name that two
imported packages have is `RVN2174` where it is used: write it with its package.

## Line breaks

A newline ends a statement, so there are no semicolons. Inside the parentheses of a signature, a call or an
attribute you can break the line after the `(`, after each `,`, and before the `)`:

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

A newline in the middle of a parameter or an argument is an error.

A binary expression cannot be broken over lines, in parentheses either: `(\n a\n + b\n)` is `RVN1001`, and so is a
line that ends in an operator. A line that starts with one is a statement of its own, which `RVN2141` refuses:

```typescript
delta.position = delta.position
    + float3(…) * weight          // not a continuation: a second statement
```

Name the operand in a `val`, or use `+=`.

- The last entry of a signature, a call, an attribute, an `enum` or a collection `[a, b]` may have a comma after it.
- An attribute stands on the line of what it is for or on a line above it, before a statement too.
- The body of an `if`, an `else`, a `for`, a `while` or a `repeat` is a `{ … }` or a single statement, and may stand
  on the next line. So may the `{` of a `switch`, but not that of a declaration. An `else` may start a line.
- A `}` ends what is before it, so a body may be on one line: `{ return }`, `struct P { var x: float }`.
- Each member of a type, and each type of a file, ends its line, one with a body too: two are never on one line.

## Numbers

| Form | Type |
|---|---|
| `12`, `1_000` | an `int`, or the first of `uint`, `int64` and `uint64` that holds it |
| `0x1F`, `0b101` | hexadecimal and binary, the same |
| `7u`, `0x1Fu` | a `uint` |
| `1.5f`, `2f`, `1e3f` | a `float` |
| `1.5`, `1e-3`, `1.5d`, `2d` | a `double` |

A `_` may stand between two digits of any of them, and `X`, `B`, `E`, `U`, `F` and `D` are as good.

- A constant beside an operand that is none takes that one's type where it fits: `u + 1` is a `uint`, `f * 0.5` a
  `float` and `0 .. n` a range of `n`'s type. A real one beside an integer is a `float`. Alone, `0.5` is a `double`, and
  so is `0.5d` anywhere.
- A digit follows the point of a real literal: `1.0f` or `1f`, not `1.f`.
- A leading zero says nothing: `010` is 10, and not the octal 8 of HLSL and GLSL, which `RVN1005` warns of.
- A decimal number with a minus before it is an `int`, or an `int64` where it has to be: `-3000000000` is never a `uint`.
- An integer literal too large for `int` is a `uint`, one too large for that an `int64` or a `uint64`, and one that
  fits none is `RVN2147`. So is a real one its type cannot hold, and any constant that the type it is given to
  cannot: `val x: int = 3000000000`.
- A literal written as bits is a pattern of them, so `val x: int = 0xFFFFFFFF` is -1, and one of 64 bits an `int64`. A conversion that is written
  wraps: `int(3000000000)`. A real constant out of the range of the integer it is converted to is the nearest one:
  `int(1e10f)` is 2147483647 and `uint(-5f)` is 0. Of a real that is no constant that is up to the target.
- Arithmetic on integers wraps, signed or not and on every target. Two divisions have no value to count on, by `/`
  or by `%`: one by 0, and one of the smallest `int` or `int64` by -1.
- `int64` and `uint64` are for [64-bit atomics](#64-bit-atomics). Nothing but a constant becomes one unless you write
  `uint64(x)`.
- `%` keeps the sign of the dividend, for integers and floats, on every target.

## Matrices

- `matRxC` has R rows and C columns, as HLSL's `floatRxC` has and unlike GLSL's `matCxR`: `mat2x3` is
  GLSL's `mat3x2`. `mat3x3` is `mat3`, by its other name.
- An index gives a **column**, as in GLSL and unlike HLSL: `m[0]` of a `mat2x3` is a `float2`, and there are
  three. A constructor takes its elements column by column too: `mat2x3(1f, 2f, 3f, 4f, 5f, 6f)[0]` is
  `(1, 2)`.
- `m * v` takes a vector with a lane for each column and gives one for each row; `v * m` is the other way
  round. A transform of a position is `m * v`.
- A matrix made from one scalar has it in **every** element: `mat4(2f)` is not twice the identity.
- In a buffer a matrix is its columns, one after the other. Each takes 8 bytes for two rows and 16 for three
  or four; in a uniform block it always takes 16. The reflection has the number as `MatrixStride`.

## Structs and methods

- A struct field has no initializer (`RVN2150`): `P()` is zeroed, or as its `init` makes it, which
  starts with every field 0. A struct
  is built from its base's fields and then its own.
- Structs are compared by an `==` or `!=` they declare; there is none by default.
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
- The default of a parameter is a constant.
- A struct without fields is a place for static functions and constants. A shader with a value of one, as a
  uniform, a field, an element or a local, is `RVN3026`.
- The label of a `case` need not be a constant: the labels are compared in order, those beside `default`
  too, and worked out only up to the one that fits. Two that are the same constant are `RVN2164`.

## Initializers and accessors

A struct's `init` makes a value of it, and there may be several. A property has a `get`, and may have a `set`, a
`willSet` that runs before it and a `didSet` that runs after it. In a `set` and a `willSet` the new value is `value`:

```typescript
struct Light {
    var power: float
    var changes: int

    init(watts: float) {
        power = watts / 100f
    }

    var Watts: float {
        get => power * 100f
        set => power = value / 100f
        didSet => changes++
    }
}

shader UsesLight {
    [FragmentShader]
    func Fragment(): float4 {
        var light = Light(60f)
        light.Watts = 75f
        return float4(light.power, float(light.changes), 0f, 1f)
    }
}
```

A body of one expression is written after `=>`, and any other in braces.

## Operators

A struct declares what an operator does with it. The result's type comes first:

```typescript
struct Ray {
    var origin: float3
    var direction: float3

    Ray operator +(a: Ray, offset: float3) => Ray(a.origin + offset, a.direction)
    bool operator ==(a: Ray, b: Ray) => all(a.origin == b.origin) && all(a.direction == b.direction)
}

shader UsesRay {
    [FragmentShader]
    func Fragment(uv: float2): float4 {
        val ray = Ray(float3(0f), float3(uv, 1f)) + float3(0f, 1f, 0f)
        return float4(ray.origin, 1f)
    }
}
```

These can be declared: `+`, `-`, `*`, `/`, `%`, `<<`, `>>`, `>>>`, `&`, `|`, `^`, `==`, `!=`, `<`, `<=`, `>` and `>=` of
two operands, and `+`, `-`, `!`, `~`, `++` and `--` of one. `a += b` is `a = a + b`.

## Tuples

Several values together, without a struct declared for them. Each has a name, or is `Item1`, `Item2` and so on:

```typescript
shader UsesTuples {
    static func Split(value: float): (whole: float, rest: float) => (floor(value), frac(value))

    [FragmentShader]
    func Fragment(uv: float2): float4 {
        val parts = Split(uv.x * 8f)
        val pair: (int, float) = (1, 2f)
        return float4(parts.whole, parts.rest, float(pair.Item1), pair.Item2)
    }
}
```

## Enums

An enum's members are numbered from 0, or from the value one is given. The values are `int`s, which `: int` after the name
may say. A cast goes to the number and back:

```typescript
enum Quality : int {
    Low = 1,
    Medium,
    High = 8
}

shader UsesQuality {
    [Permutation] val Taps: int = 8

    [FragmentShader]
    func Fragment(): float4 => (Quality)(Taps) == Quality.High ? float4(1f) : float4(0f)
}
```

## Arrays

An array is written in brackets. `..other` puts all the elements of another array in it:

```typescript
shader UsesArrays {
    [FragmentShader]
    func Fragment(): float4 {
        val inner = [0.25f, 0.5f]
        val all = [0f, ..inner, 1f]
        return float4(all[0], all[1], all[2], all[3])
    }
}
```

## Generics

A struct, a protocol, a shader or a method can have parameters that are types. `where` says what a type has to be, one
protocol or several, and stands after the bases of a type and after the result of a method. What is called on a value
of the type has to be in one of those:

```typescript
protocol Shape {
    func Area(): float
}

struct Disk : Shape {
    var radius: float
    func Area(): float => 3.14159f * radius * radius
}

struct Pair<T> where T : Shape {
    var first: T
    var second: T
    func Area(): float => first.Area() + second.Area()
}

shader UsesShapes {
    static func Larger<T>(a: T, b: T): T where T : Shape => a.Area() > b.Area() ? a : b

    [FragmentShader]
    func Fragment(uv: float2): float4 {
        val disks = Pair<Disk>(Disk(uv.x), Disk(uv.y))
        return float4(disks.Area(), Larger<Disk>(disks.first, disks.second).radius, 0f, 1f)
    }
}
```

The types of a call are always written, as in `Larger<Disk>(a, b)` (`RVN2191`). Each type that is used gets
code of its own. `default(T)` is a zeroed value of one.

A shader's parameter can also be a value, a `bool`, an `int` or a `uint`. `-D TapCount=8` sets it, and there is no
default (`RVN2082`). It is a constant, so the size of an array can be one:

```typescript
shader Blur<val TapCount: int> {
    var weights: float[TapCount]

    [FragmentShader]
    func Fragment(): float4 => float4(weights[TapCount - 1])
}
```

## Importing the members of a type

`import static` brings the static functions and constants of a type into the file, to be used without its name:

```typescript
package Game.Lighting

import static Game.Core.Falloff

shader UsesFalloff {
    [FragmentShader]
    func Fragment(uv: float2): float4 => float4(Smooth(uv.x) * Strength)
}
```

## Ranges

`for (i in a .. b)` takes `i` through each number from `a` to `b`, the end too. `a ..< b` leaves out the end, which is
what a count wants: `0u ..< count` has no turn for a `count` of 0, where `0u .. count - 1u` has all of them, as the
subtraction wraps. A range whose end is below its start has no turn, and one that ends at the largest value of its type
ends there.

`for (x in a)` takes `x` through the elements of an array, the first to the last. Each is read when its turn comes, so a
write to `a[2]` in the body is seen by the turn that has not been there yet. An array that is no variable, such as the
result of a call, is worked out once, before the first turn.

## Comparisons and casts

`<` after a name opens type arguments when a `>` closes a list of types and nothing that begins an
operand follows it: `f(a < b, c > d)` is two comparisons. A `(` after the `>` makes a generic call, so
`a < b, c > (d)` calls `a<b, c>`; write `(c > (d))` for the comparison.

`(a) - b` with a plain name in the parentheses is a difference, and `(int) -b` is a cast: only a
predefined type is known to be one there. For a type of your own, write `(T)(-b)`.

The constructor of a vector converts each argument, as a cast does: `int3(f)`, `int3(x, y, z)` of three `float`s,
`uint3(-1)` and `float3(a > b)`. A matrix takes only what converts without being asked.

## What a stage takes and gives

A parameter of a vertex stage is a vertex attribute, and one of a fragment stage a value from the stage
before. Each is a scalar or a vector of 32-bit components, or an enum, which is an `int`: a struct is not taken apart, so give its parts
as parameters, or as streams between the stages. A vertex stage writes only its position and its streams,
so a fragment stage of the same shader takes the rest from streams too (`RVN3022`). A `[Semantic]` that starts with `SV_` names what the
pipeline supplies or takes instead, and one that the stage has not is an error (`RVN2180`):

| Stage | `[Semantic(…)]` | Type | |
|---|---|---|---|
| vertex, parameter | `SV_VertexID`, `SV_InstanceID` | `int` | |
| vertex, result | `SV_Position` | `float4` | what a `float4` without a semantic is too |
| fragment, parameter | `SV_Position` | `float4` | the pixel, counted from the upper left corner, its depth and 1/w; in GLSL ES [from the lower left](targets.md#gles) |
| fragment, parameter | `SV_IsFrontFace` | `bool` | |
| fragment, parameter | `SV_PrimitiveID`, `SV_SampleIndex`, `SV_Coverage` | `int` | in GLSL ES from 3.20 |
| fragment, result | `SV_Target0` to `SV_Target7` | a scalar or vector | `SV_Target` is the first; a field counted past the last is `RVN2212` |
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

## Streams

A `stream` carries a value from one stage to the next. Declare it once on the shader, write it in the vertex stage and
read it in the fragment stage:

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

You do not say which way it goes: Raven finds out from what each stage's code does, in the functions it calls too, as
`WriteNormal` shows.

- A stream is a scalar or a vector of 32-bit components, or an enum, which crosses as an `int`.
- **Locations.** A stream's location is its place among the shader's streams. A fragment stage's own parameters come
  after them. A vertex stage's parameters are its attributes, which start at 0 whatever streams there are, and a stream
  that the vertex stage reads is an attribute after those. The reflection has them all.
- A stage that reads a stream before it has written it, on some path, reads what the stage before wrote.
- What a fragment stage writes to a stream stays inside the stage.
- A stream is not a binding, and it is not part of a [library](libraries.md).

## Compute

A compute entry point has its workgroup size on the attribute:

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

One to three dimensions; those not written are 1, so `[ComputeShader(64)]` is `(64, 1, 1)`. The size has to be
there.

It returns nothing, takes no `stream`, and each of its parameters is one of these:

| `[Semantic(…)]` | Type | What it is |
|---|---|---|
| `SV_DispatchThreadID` | `uint3` | the invocation, in the whole dispatch |
| `SV_GroupID` | `uint3` | the workgroup |
| `SV_GroupThreadID` | `uint3` | the invocation, in its workgroup |
| `SV_GroupIndex` | `uint` | the same as one number |

They are unsigned, and a signed parameter is refused. The results go to an `RWBuffer<T>` or a
[storage image](#storage-images).

## Workgroup-shared memory

A `groupshared` variable is shared by the invocations of one workgroup:

```typescript
shader Reduce {
    const val GroupSize: int = 64

    groupshared var tile: float[GroupSize]

    var input: Buffer<float>
    var output: RWBuffer<float>

    [ComputeShader(64)]
    func Main([Semantic("SV_DispatchThreadID")] id: uint3, [Semantic("SV_GroupIndex")] local: uint) {
        tile[local] = input[id.x]

        // Wait until every invocation of the group has written its part.
        barrier()

        if (local == 0u) {
            var sum = 0f

            for (i in 0 .. GroupSize - 1) {
                sum = sum + tile[i]
            }

            output[id.x] = sum
        }
    }
}
```

`barrier()` waits for the whole workgroup and makes what it wrote visible. `memoryBarrierShared()` only orders the
writes, without waiting.

- Its content is undefined at the start: write it, then `barrier()`. It cannot have an initial value (`RVN2134`).
- It is not a binding, and the reflection does not have it.
- It has to be in a shader (`RVN2131`), and cannot also be a `const`, a `[Permutation]` key, a `compose` slot or a
  `stream` (`RVN2132`), a resource (`RVN2133`) or read-only (`RVN2135`).
- Only a compute stage may use it or a barrier, in the functions it calls too (`RVN3012`).

## Atomics

An atomic changes one integer in memory as a single step, and gives the value that was there before:

```typescript
shader Compact {
    var alive: Buffer<uint>
    var indices: RWBuffer<uint>
    var counter: RWBuffer<uint>
    var count: uint

    [ComputeShader(64)]
    func Main([Semantic("SV_DispatchThreadID")] id: uint3) {
        val index = id.x

        if (index >= count || alive[index] == 0u) {
            return
        }

        // Every invocation that comes here gets a different slot, and together they are 0 to n.
        val slot = atomicAdd(counter[0], 1u)
        indices[int(slot)] = uint(index)
    }
}
```

There are `atomicAdd`, `atomicMin`, `atomicMax`, `atomicAnd`, `atomicOr`, `atomicXor`, `atomicExchange` and
`atomicCompareExchange`, of an `int`, a `uint`, an `int64` or a `uint64`. There are none of a `float` or a vector.

- **The first argument is a place in memory** that other invocations reach: an element of an `RWBuffer`, a field of one
  (`cells[i].population`), or a `groupshared` variable. A local or an expression is `RVN2130`, and a read-only
  `Buffer` is `RVN2119`.
- **An atomic orders nothing else.** It holds for the whole dispatch, but what an invocation wrote to other memory
  needs a barrier to be seen.

### 64-bit atomics

One word can hold a depth above an id, so that `atomicMax` keeps the nearest of them:

```typescript
val packed = (uint64(depth) << 32) | uint64(clusterId)
val previous = atomicMax(visibility[pixel], packed)
```

Not every device has them. A shader that uses them reports the capability `Int64` for the type and `Int64Atomics` for
the operation, as a device may have the first alone. There are no 64-bit vectors, and a 64-bit value cannot go from
stage to stage.

## Bindings

A `var` of a shader that is not a `stream` or `groupshared` is a binding, which the application sets: a value such as a
`float4`, a `mat4` or a struct, a texture, a sampler, a `Buffer<T>`, or an `RWBuffer<T>`, which the shader can write.
Raven numbers them, and the [reflection](#reflection) says where each is.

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

An attribute puts a binding in the descriptor set for how often it changes: `[PerFrame]`, `[PerView]`,
`[PerMaterial]` (where one without any is too), `[PerDraw]` and `[Bindless]` are sets 0 to 4. The values of a set
that are not resources are one uniform block. [Attributes](#attributes) has the others.

- The initial value of a binding is a constant scalar or vector (`RVN2154`): it is the host that writes it, from
  the reflection's `DefaultValue`.
- A struct or an array is copied whole between a buffer and a local. On `spirv`, `essl` and `metal` that is
  refused with RVN4001 for more than 16384 values: read the parts that are needed.
- An array, or a struct that holds one, is passed by value but not copied where nothing can tell: a function that
  only reads its parameter reads a uniform, a push constant or a read-only `Buffer` where it is. It is written once for
  each that it is called with (`Term_cascades`). What the function writes to, and what comes from a `RWBuffer`, is
  copied for the call.

## Textures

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
cubes.

The index of an array of textures may be an `int` or a `uint`, as any index may. One that may differ between the pixels of a draw, such as a
varying, is marked as non-uniform, which asks a device for `shaderSampledImageArrayNonUniformIndexing` (the
capability `NonUniformIndexing`), and `essl` refuses it. A uniform and the counter of a loop are the same for all.
They ask, as every index but a constant does, for `shaderSampledImageArrayDynamicIndexing` (the capability
`DynamicIndexing`). A constant asks for nothing.

A cube array is the capability `TextureCubeArray`, and GLSL ES has it only from 3.20: before, it is `RVN4001`.

## Ray queries

An `AccelerationStructure` is what the host built of the scene, bound as a texture is. A stage of any kind asks it
what a ray hits first:

```typescript
val hit = scene.Trace(origin, nearest, direction, farthest)   // float3, float, float3, float
```

The result is a `float4`:

| | a hit | a miss |
|---|---|---|
| `x` | the distance, in lengths of `direction` | `farthest` |
| `y` | the index of the primitive | -1 |
| `z` | the instance's own number, which the host gives it | -1 |
| `w` | 1 | 0 |

All geometry is taken as opaque, and none is masked out. The targets `glsl`, `spirv` and `metal` have it, where a SPIR-V
module of version 1.4 comes of it, and the others refuse it with `RVN4001`.

## Storage images

An `RWTexture2D` or `RWTexture3D` is an image that a shader reads with `Load(at)` and writes with `Store(at, value)`.
It needs a `[Format("…")]`.

The formats are GLSL's 39: of floats `rgba32f`, `rgba16f`, `rg32f`, `rg16f`, `r11f_g11f_b10f`, `r32f`,
`r16f`, `rgba16`, `rgb10_a2`, `rgba8`, `rg16`, `rg8`, `r16`, `r8`, `rgba16_snorm`, `rgba8_snorm`,
`rg16_snorm`, `rg8_snorm`, `r16_snorm` and `r8_snorm`; and `rgba32`, `rgba16`, `rgba8`, `rg32`, `rg16`,
`rg8`, `r32`, `r16` and `r8` with `i` for `int` and with `ui` for `uint`, and `rgb10_a2ui`. The
component type of the image is the format's, and it has four lanes whatever the format has:
`RWTexture2D<float4>` for `r32f`.

## Buffers as parameters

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

## Reflection

`--emit-reflection` writes what an application needs to bind a shader: its descriptor sets and bindings, the vertex
inputs, the push constants and the workgroup size. It is in a `.rvnfx` too.

- **Members of a block** have their `Offset`, and `Dimensions` for the arrays around them, the outermost first: the
  `Length` and the `Stride` of each. In `lights[].bones[].m` there are two, and `m` of bone `j` of light `i` is `i`
  times the first stride and `j` times the second past the offset. In `Parameters`, what is in a storage buffer or
  a record of `[MaterialIndex]` has the elements as its first dimension, whose `Length` is 0: the host decides it.
- **Textures and storage images** have the `Dimension` of their view: `Texture2D`, `Texture3D`, `Cube`,
  `Texture2DArray` or `CubeArray`.
- **A texture** has its `SampleType`: `Float`, `Int` or `UInt`. A depth texture has none.
- **A storage image** has its `Format`, such as `rgba16f`, and its `Access`: `ReadOnly`, `WriteOnly` or `ReadWrite`. The
  access is what the stages do to the image, all of them together: one that is only stored into is `WriteOnly`. An
  image that no stage uses is `ReadWrite`.

## Inheritance

A struct has at most one struct as its base, a shader at most one shader, and either any number of protocols
(`RVN2183`). A type has what its base has, and `override` replaces a method or a property: a call in the base's own
code reaches the replacement too, as does one through a `compose` slot. `base.F()` runs the base's version, and what
that calls is again the type's own. In a struct `base` is the value itself, so it reads and writes the same fields.
`override` has to replace something (`RVN2186`) of the same type (`RVN2187`), and replacing without the word is the
warning `RVN2188`. A field cannot be declared again, nor a name of the base be another kind of member (`RVN2001`), and what a protocol asks for has to be there
(`RVN2185`). For a struct a protocol's `var` has to be one that can be
written, and a `val` asks only for the value. A protocol has no code of its own: a body, an `init` or an operator in one is `RVN2208`. A struct can derive from an instantiation, `struct D : Box<float2>`; a shader cannot derive from a generic one.

A shader also has its base's stages. One it declares itself takes the place of the base's, and a shader with a compute
stage takes no vertex or fragment stage, nor the other way round. An `override` of a stage without the stage's attribute
is run with the semantics, the `[Interpolation]` and the `[Invariant]` of the base's: what it says that the base does not
is `RVN2211`.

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

## Variants

One shader can be compiled in several forms, without a preprocessor.

A **permutation key** is a `val` of type `bool`, `int` or `uint` with a default. `-D` sets it, and the code it turns
off is not in the output:

```typescript
shader Lit {
    [Permutation] val UseTint: bool = false

    var tint: float4

    [FragmentShader]
    func Fragment(uv: float2): float4 {
        val color = float4(uv, 0f, 1f)
        if (UseTint) {
            return color * tint
        }

        return color
    }
}
```

```sh
raven compile Lit.rvn out -D UseTint=true
```

A **`compose` slot** is a place for another shader that implements a protocol. The slot can have a default, and `-C`
fills it with another shader. What that shader binds becomes part of this one:

```typescript
protocol ILight {
    func Amount(normal: float3): float
}

shader NoLight : ILight {
    func Amount(normal: float3): float => 1f
}

shader SunLight : ILight {
    [PerFrame] var sunDirection: float3

    func Amount(normal: float3): float => saturate(dot(normal, -sunDirection))
}

shader Surface {
    compose val light: ILight = NoLight

    [FragmentShader]
    func Fragment(normal: float3): float4 => float4(float3(light.Amount(normalize(normal))), 1f)
}
```

```sh
raven compile Surface.rvn out --shader Surface -C light=SunLight
```

A slot without a default has to be filled (`RVN2073`).

## Functions

Beside those of the sections above and below, these are built in. `T` is a `float` or a vector of 2 to 4,
each lane on its own; `I` is an `int`, a `uint` or a vector of them, an `int64` or a `uint64`. A name is HLSL's where the two languages
differ.

| Function | What it gives |
|---|---|
| `abs`, `sign`, `min`, `max`, `clamp(x, min, max)` | of a `T` or an `I`; integers of two types, as in `min(i, u)`, are refused (`RVN2031`) |
| `floor`, `ceil`, `round`, `trunc`, `frac` | the usual parts of a `T`; `round` takes a half to the even number, and `frac(x)` is `x - floor(x)` |
| `saturate(x)` | `clamp(x, 0, 1)` |
| `sqrt`, `rsqrt`, `exp`, `exp2`, `log`, `log2`, `pow(a, b)` | `rsqrt(x)` is `1 / sqrt(x)`; `pow` of a negative number is undefined |
| `log10`, `fma(a, b, c)`, `mad(a, b, c)`, `ldexp(x, n)` | `fma` is `a * b + c` rounded once, and GLSL ES has it from 3.20; `mad` is the plain sum; `ldexp` is `x * 2^n` for an `int` `n`, from GLSL ES 3.10 |
| `modf(x)`, `frexp(x)` | two values: `modf(x).whole` is `trunc(x)` and `.fraction` the rest; `frexp(x).fraction`, from 0.5 up to 1, times 2 to the power of `.exponent`, an `int`, is `x`. Both are 0 for a 0, and undefined for what is not finite |
| `isnan`, `isinf`, `isfinite` | a `bool` for each lane |
| `sinh`, `cosh`, `tanh`, `asinh`, `acosh`, `atanh`, `sin`, `cos`, `tan`, `asin`, `acos`, `atan`, `atan2(y, x)`, `radians`, `degrees` | angles are in radians |
| `mod(a, b)` | of a `T` or an `I`: `a - b * floor(a / b)`, with the sign of `b`; `%` has the sign of `a`. Of integers it is an integer, worked out as one, and undefined for a `b` of 0 |
| `lerp(a, b, t)` or `mix`, `step(edge, x)`, `smoothstep(edge0, edge1, x)` | `t` is a `T` as `a` and `b` are; `smoothstep` wants `edge0` below `edge1` |
| `length`, `distance`, `dot`, `normalize`, `cross`, `reflect(incident, normal)`, `refract(incident, normal, eta)`, `faceforward(normal, incident, reference)` | `cross` takes `float3`s; `normalize` of a zero vector is undefined; `dot` takes integers too and gives one, which wraps |
| `float(b)`, `int3(b)`, `bool(x)`, `bool3(x)` | a truth as 1 or 0, and whether a number is not 0, lane by lane; never without being asked for |
| `mat3(m)`, `(mat2x3)m` | the upper left part of a larger matrix; there is no conversion to a larger one |
| `mul(a, b)`, `transpose(m)` | a matrix with a matrix, a vector or a `float`, as `*` |
| `determinant(m)`, `inverse(m)`, `outerProduct(column, row)` | the first two of a square matrix; `inverse` of one whose determinant is 0 is undefined |
| `all(b)`, `any(b)` | of a vector of `bool` or of numbers, where what is not 0 is true |
| `select(c, a, b)` | `a` where the `bool` lane of `c` is true and `b` where it is not, of numbers or of `bool`s; both are worked out |
| `reversebits(x)`, `bitfieldExtract(x, offset, count)`, `bitfieldInsert(x, insert, offset, count)` | of an `int`, a `uint` or a vector of them; a field that ends past bit 32 is undefined; GLSL ES has the last two from 3.10 |
| `f32tof16`, `f16tof32` | a 16-bit float in the low half of a `uint`, lane by lane |
| `packHalf2x16`, `packUnorm2x16`, `packSnorm2x16`, `packUnorm4x8`, `packSnorm4x8`, `unpackHalf2x16`, `unpackUnorm2x16`, `unpackSnorm2x16`, `unpackUnorm4x8`, `unpackSnorm4x8` | a `float2` or `float4` in a `uint`, its first lane lowest, and back; GLSL ES has those of `4x8` from 3.10 |
| `asfloat`, `asint`, `asuint` | the same bits as another type, lane by lane |
| `ddx`, `ddy`, `fwidth` | the change across a pixel, in a fragment stage; `fwidth(x)` is `abs(ddx(x)) + abs(ddy(x))` |
| `ddx_fine`, `ddx_coarse`, `ddy_fine`, `ddy_coarse` | the same, of the two pixels themselves or of the four; the capability `DerivativeControl`, which GLSL ES has not |
| `barrier()`, `memoryBarrierShared()`, `memoryBarrierBuffer()`, `memoryBarrierImage()` | in a compute stage: the first waits for the workgroup, the others order (and in `wgsl` wait as well) writes to `groupshared` variables, storage buffers and storage images |

Of a `double` and its vectors there are `abs`, `sign`, `min`, `max`, `clamp`, `floor`, `ceil`, `round`, `trunc`, `frac`,
`saturate`, `sqrt`, `rsqrt`, `fma`, `mad`, `isnan`, `isinf`, `isfinite`, `mod`, `lerp`, `mix`, `step`, `smoothstep`,
`length`, `distance`, `dot`, `normalize`, `all`, `any` and `select`. A constant alone is a `float` to a function:
`sqrt(0.5)` is one.

A `const`, the length of an array and the default of a parameter can use these of constants: `abs`, `sign`, `min`,
`max`, `clamp`, `mod`, `floor`, `ceil`, `round`, `trunc`, `frac`, `saturate`, `step`, `lerp`, `mix`, `mad`, `sqrt`,
`radians`, `degrees`, `select`, `all`, `any`, `dot` of integers, `countbits`, `firstbitlow`, `firstbithigh`,
`asfloat`, `asint` and `asuint`. The others, as `pow`, `exp` and `sin`, are rounded by each target in its own way.

## Bits

`firstbitlow(x)` and `firstbithigh(x)` are the places of the lowest and the highest set bit, counted from
0, and `countbits(x)` is how many are set. Each takes an `int`, a `uint` or a vector of them and gives an
`int` for each lane. Where there is no such bit the first two give -1. For a negative `int`,
`firstbithigh` is the highest bit that is **clear**, as in HLSL and GLSL.

## Attributes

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
| `[MaterialIndex]`, `[MaterialIndex("Key")]` | a `uint` a shader reads | makes set 2's uniform values one record of a buffer, indexed by it; with a key, in the variants where that `bool` permutation key is `true`, by `-D` or by its default |
| `[Format("…")]` | an `RWTexture2D` or `RWTexture3D`, a parameter too | its texel format, which it must have |
| `[Permutation]` | a shader's `val` | makes it a key that `-D` sets, a variant for each value |
| `[NoContraction]` | a method | keeps the multiplications and additions written in its body apart, so that two shaders that compute one value agree. It does not reach into the functions that it calls, nor into `lerp`, `smoothstep`, `length` and the other built-in ones: write `a + (b - a) * t` where it matters |
| `[Invariant]` | a vertex stage | has two shaders that compute its position by the same expressions from the same inputs give the same bits, on one device and target: for a depth pass and what is drawn over it |
| `[Unroll]` | a `for`, a `while` or a `repeat` | asks the driver for a copy of the body for each turn |
| `[Loop]` | a `for`, a `while` or a `repeat` | asks the driver for no such copies |
| `[Branch]` | an `if` or a `switch` | asks the driver to run only the side that is taken |
| `[Flatten]` | an `if` or a `switch` | asks the driver to run both sides and keep one's values |

The last four are hints: a driver may do otherwise, and no value depends on it. `metal` and `wgsl` drop them.
One on another statement, or beside its opposite, is `RVN2201`.

An attribute that stands where nothing reads it, that is given more than it takes or that is written
twice is a warning. A second stage on a method and a `[Semantic]` without a name are errors.

An attribute of another name is ignored, with the warning `RVN2138`. The name may end in `Attribute`:
`[PermutationAttribute]` is `[Permutation]`. It has no package before it: `[App.Permutation]` is none of these.

## Reserved words

These are words of the language and no names, after a dot too, and so are the names of the scalars, the vectors and the
matrices:

`base`, `break`, `case`, `compose`, `const`, `continue`, `default`, `didSet`, `discard`, `else`, `enum`, `false`,
`for`, `func`, `get`, `groupshared`, `if`, `import`, `in`, `init`, `inout`, `operator`, `override`, `package`,
`protocol`, `readonly`, `repeat`, `return`, `self`, `set`, `shader`, `static`, `stream`, `struct`, `switch`, `true`,
`val`, `var`, `where`, `while`, `willSet`.

## Limits

- Calls that nest more than 400 deep are `RVN3025`.
- A struct has at most 400 structs in it, each in the one before (`RVN3028`).
- A program has at most 4096 instantiations of its generics. One comes from within at most 16 others of
  the same generic, each named in the one before, and is written in at most 4096 bytes (`RVN3023`).
- A type has at most 400 types above it, each the base of the one before (`RVN2206`).
- `ddx` and `ddy` need a fragment stage, however they are reached (`RVN3014`).
- Nesting deeper than the parser reads is `RVN1003`, and the rest of the file is skipped. Each `else if`
  nests in the one before it, so a chain of more than about 250 is `RVN1004`: write a `switch`.
  A library holds about 160 (`RVN5021`).
- No name is taken by a target, with one exception: for `essl`, a texture, a storage image or a storage
  buffer may not be called as a built-in function of GLSL is, `mix` or `average` for one (`RVN2142`), as a
  host finds it by that name. One that no stage of the variant uses may. A function or a type of such a name is written with a `_` after it.

## What the language leaves out

A GPU has no way to represent these, so the language does not have them:

- **lambdas** and function pointers
- **nullable types (`T?`), `null`, `??`, `??=` and postfix `!`**
- **anonymous objects** and dynamic dispatch
- **`char`, `object`, and `string` as a type.** A string is only written in an attribute, as in
  `[Semantic("SV_Target")]`, and there is no string interpolation. Its escapes are `\n`, `\r`, `\t`, `\0`, `\a`,
  `\b`, `\f`, `\v`, `\"`, `\\` and `\u` with four hexadecimal digits
- **exceptions, `goto` and labels, `lock`, `yield`, `unsafe` and `stackalloc`**
