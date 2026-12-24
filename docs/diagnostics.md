# Diagnostics

Every diagnostic Raven reports, from the descriptors in `src/Raven.Diagnostics/`. A code is never
reused or given another meaning. `{0}` and its like stand for what the message names.

`sable test --bless ReferenceTests` writes this file.

## RVN1001: Syntax error

Error. Syntax.

> Syntax error: {0}

The tokens do not follow the grammar.

## RVN1002: Invalid character

Error. Syntax.

> Invalid character in input: {0}

A character the lexer has no token for.

## RVN1003: Nested too deeply

Error. Syntax.

> This is nested more than {0} deep, which is as far as Raven reads; the rest of the file is skipped

Source nested deeper than the compiler reads. The rest of the file is skipped.

## RVN1004: Chain of 'else if' too long

Error. Syntax.

> This chain of 'else if' is too long: each nests in the one before it, and {0} deep is as far as Raven reads; write a 'switch'. The rest of the file is skipped

An `else if` nests in the one before it, so a chain of them is as deep as it is long. The rest of the file is skipped.

## RVN2001: Duplicate declaration

Error. Declaration.

> '{0}' is already declared in this scope

## RVN2002: Type not found

Error. Declaration.

> The type or namespace name '{0}' could not be found

## RVN2003: Not a type

Error. Declaration.

> '{0}' is not a type

## RVN2004: Wrong number of type arguments

Error. Declaration.

> '{0}' takes {1} type argument(s), but {2} were given

## RVN2005: Circular definition

Error. Declaration.

> The definition of '{0}' is circular

## RVN2006: Cannot infer type

Error. Declaration.

> '{0}' needs either a type annotation or an initializer

## RVN2007: Cyclic base type

Error. Declaration.

> '{0}' cannot inherit from itself, directly or indirectly

## RVN2008: Recursive struct layout

Error. Declaration.

> '{0}' contains itself — {1} — so it has no finite size; a field holds its value in place and Raven has no reference for one to hold instead

A struct whose storage reaches itself — `RVN2008`.

## RVN2010: Undefined name

Error. Binding.

> The name '{0}' does not exist in the current context

## RVN2011: Member not found

Error. Binding.

> '{0}' does not contain a definition for '{1}'

## RVN2013: Type used as a value

Error. Binding.

> '{0}' is a type, which is not valid in this context

## RVN2014: 'self' outside a type

Error. Binding.

> '{0}' is only valid inside a type declaration

## RVN2015: No base type

Error. Binding.

> '{0}' has no base type, so 'base' cannot be used here

## RVN2020: Cannot convert type

Error. Binding.

> Cannot implicitly convert type '{0}' to '{1}'

## RVN2021: No conversion exists

Error. Binding.

> Cannot convert type '{0}' to '{1}'

## RVN2022: Operator not defined

Error. Binding.

> Operator '{0}' cannot be applied to operands of type '{1}' and '{2}'

## RVN2023: Operator not defined

Error. Binding.

> Operator '{0}' cannot be applied to an operand of type '{1}'

## RVN2024: Condition must be bool

Error. Binding.

> Cannot use a value of type '{0}' as a condition; expected 'bool'

## RVN2025: String literal is not a value

Error. Binding.

> A string literal is metadata only; it is valid in an attribute argument, not as a value

## RVN2030: Not invocable

Error. Binding.

> '{0}' is not a method and cannot be invoked

## RVN2031: No applicable overload

Error. Binding.

> No overload of '{0}' takes the given arguments ({1})

## RVN2032: Ambiguous invocation

Error. Binding.

> The call to '{0}' is ambiguous between {1}

## RVN2033: Wrong number of arguments

Error. Binding.

> '{0}' takes {1} argument(s), but {2} were given

## RVN2034: No matching constructor

Error. Binding.

> '{0}' has no constructor taking the given arguments

## RVN2040: Not assignable

Error. Binding.

> '{0}' cannot be assigned to; it is read-only

## RVN2041: Not assignable

Error. Binding.

> The left-hand side of an assignment must be a variable, field or property

## RVN2042: Unexpected return value

Error. Binding.

> '{0}' returns no value, so 'return' cannot take an expression

## RVN2043: Missing return value

Error. Binding.

> '{0}' returns '{1}', so 'return' requires an expression

## RVN2044: Cannot index

Error. Binding.

> Cannot apply indexing to a value of type '{0}'

## RVN2045: Not iterable

Error. Binding.

> Cannot iterate over a value of type '{0}'

## RVN2050: Duplicate entry point

Error. Shader.

> Shader '{0}' declares more than one '{1}' entry point

## RVN2051: Generic entry point

Error. Shader.

> Entry point '{0}' cannot be generic

## RVN2052: Stage attribute outside a shader

Error. Shader.

> '{0}' is only valid on a method declared in a shader

## RVN2053: Resource outside a shader

Error. Shader.

> A resource of type '{0}' can only be declared as a shader field

## RVN2054: Declaration outside a type

Error. Declaration.

> '{0}' is declared at package level; a {1} belongs to a shader, struct, protocol or enum

A member written straight into a file rather than into a shader, struct, protocol or enum.

## RVN2060: Permutation outside a shader

Error. Shader.

> '{0}' is marked [Permutation] but is not a shader field; only a shader declares permutation keys

## RVN2061: Mutable permutation

Error. Shader.

> Permutation key '{0}' must be declared 'val' or 'const' — it is fixed when the shader is compiled

## RVN2062: Unsupported permutation type

Error. Shader.

> Permutation key '{0}' has type '{1}'; a permutation key must be bool, int or uint

## RVN2063: Permutation without a default

Error. Shader.

> Permutation key '{0}' needs a literal initializer: it is the value used when the key is not supplied

## RVN2064: Permutation value has the wrong type

Error. Shader.

> Permutation key '{0}' was supplied a value of type '{1}' but is declared '{2}'

## RVN2065: Assignment to a permutation key

Error. Shader.

> Permutation key '{0}' cannot be assigned; its value is fixed when the shader is compiled

## RVN2070: compose outside a shader

Error. Shader.

> '{0}' is declared 'compose' but is not a shader field; only a shader composes

## RVN2071: compose slot is not protocol-typed

Error. Shader.

> Compose slot '{0}' has type '{1}'; a slot must be declared against a protocol so any implementation fits

## RVN2072: compose slot's default is not a shader name

Error. Shader.

> Compose slot '{0}' can only be initialized with the name of a shader, which is its default when the compilation binds nothing

## RVN2073: Unfilled compose slot

Error. Shader.

> Compose slot '{0}' of type '{1}' has no implementation bound

## RVN2074: compose binding names an unknown shader

Error. Shader.

> Compose slot '{0}' is bound to '{1}', which is not a type in this compilation

## RVN2075: compose binding is not a shader

Error. Shader.

> Compose slot '{0}' is bound to '{1}', which is a {2}; only a shader can fill a slot

## RVN2076: compose binding does not implement the protocol

Error. Shader.

> Shader '{1}' does not implement '{2}', so it cannot fill compose slot '{0}'

## RVN2077: Assignment to a compose slot

Error. Shader.

> Compose slot '{0}' cannot be assigned; its implementation is chosen when the shader is compiled

## RVN2080: Value parameter outside a shader

Error. Shader.

> '{0}' is a value parameter, which only a shader may declare

## RVN2081: Unsupported value parameter type

Error. Shader.

> Value parameter '{0}' has type '{1}'; a value parameter must be bool, int or uint

## RVN2082: Value parameter without a value

Error. Shader.

> Value parameter '{0}' of '{1}' has no value; supply one as '{1}.{0}=…' or '{0}=…'

## RVN2083: Value parameter has the wrong type

Error. Shader.

> Value parameter '{0}' was supplied a value of type '{1}' but is declared '{2}'

## RVN2084: Assignment to a value parameter

Error. Shader.

> Value parameter '{0}' cannot be assigned; its value is fixed when the shader is compiled

## RVN2090: Conflicting descriptor-set markers

Error. Shader.

> '{0}' is marked both '{1}' and '{2}'; a binding belongs to exactly one descriptor set

## RVN2091: Descriptor-set marker on something that is not a binding

Warning. Shader.

> '{0}' is not a descriptor binding, so '{1}' has no effect

## RVN2092: Constructor on a shader

Error. Shader.

> Shader '{0}' declares 'init', but a shader is never constructed, so it could never run; give the binding a default instead

A shader declared an `init`. Nothing ever constructs a shader — it is the pipeline, not a value — so the body could never run.

## RVN2093: Modifier has no effect

Warning. Declaration.

> The '{0}' modifier has no effect on {1} '{2}'

A modifier that is legal syntax but changes nothing where it stands — `override` on a field, `compose` on a method, anything on an `init`.

## RVN2094: Enum member value is not a constant

Error. Declaration.

> The value of enum member '{0}' must be a compile-time integer constant

An enum member's initializer did not evaluate to a compile-time integer. Reported rather than silently substituting the ordinal, which is what an earlier version did.

## RVN2095: Attributes on a statement have no effect

Warning. Binding.

> Attributes on a statement are not used by the compiler and have no effect

Nothing reads attributes on a statement; the author probably expected a hint like [Unroll] to act.

## RVN2096: Type argument does not satisfy constraint

Error. Binding.

> Type argument '{0}' does not satisfy the constraint '{1}' on type parameter '{2}' of '{3}'

A type argument was checked against its parameter's `where` clause and failed.

## RVN2100: Stream must be a shader field

Error. Shader.

> '{0}' is declared 'stream', which is only meaningful on a shader's field

`stream` on something that is not a shader's field.

## RVN2101: Stream cannot also be a constant or a slot

Error. Shader.

> Stream '{0}' cannot also be {1}: a stream is per-invocation storage threaded between stages

`stream` combined with a modifier that makes the value not per-invocation.

## RVN2102: Stream cannot have an initializer

Error. Shader.

> Stream '{0}' cannot have an initializer: its value comes from the stage that writes it

A stream with an initializer.

## RVN2103: Stream type is not supported

Error. Shader.

> Stream '{0}' has type '{1}'; a stream must be a non-boolean scalar or vector of 32-bit components, which is what a stage interface can carry

A stream of a type no stage interface can carry.

## RVN2104: Compute entry point needs a workgroup size

Error. Shader.

> Compute entry point '{0}' needs a workgroup size: write it as [ComputeShader(x, y, z)], where the dimensions not given are 1

A compute entry point with no workgroup size.

## RVN2105: Workgroup size is not valid

Error. Shader.

> The workgroup size on '{0}' must be one to three positive integer constants, given positionally — a literal, or anything that folds to one

A workgroup size that could not be read.

## RVN2106: Workgroup size has no effect on this stage

Warning. Shader.

> '{0}' is a {1} entry point, which has no workgroups, so the size has no effect

A workgroup size on a stage that has no workgroups.

## RVN2107: Compute stage has no pipeline interface

Error. Shader.

> {0} on compute entry point '{1}': a compute stage has no {2}

A compute entry point returning a value, or taking a parameter that is not a dispatch built-in.

## RVN2108: Unknown compute semantic

Error. Shader.

> '{0}' is not a dispatch built-in; a compute parameter must be one of {1}

A `[Semantic("…")]` that names no dispatch built-in on a compute parameter.

## RVN2109: Dispatch built-in has the wrong type

Error. Shader.

> '{0}' is a {1} in both targets, but '{2}' is declared '{3}'

A dispatch built-in declared with a type it cannot have.

## RVN2110: inout argument must be assignable storage

Error. Binding.

> The argument for the inout parameter '{0}' must be assignable storage, because the parameter's value is written back to it when the call returns

An `inout` argument that is not storage the callee's value can be written back to.

## RVN2111: inout argument type must match exactly

Error. Binding.

> The argument for the inout parameter '{0}' has type '{1}' but the parameter is '{2}'; an inout argument must match exactly, because a conversion on the way in cannot be undone on the way out

An `inout` argument whose type needs a conversion.

## RVN2112: Entry point parameter cannot be inout

Error. Shader.

> Parameter '{0}' of entry point '{1}' cannot be inout: an entry point is called by the pipeline, which has nowhere to copy the value back to

`inout` on an entry point's parameter.

## RVN2113: inout parameter cannot have a default

Error. Declaration.

> The inout parameter '{0}' cannot have a default value: an omitted argument has no storage to copy back to

An `inout` parameter with a default value.

## RVN2114: Operator parameter cannot be inout

Error. Declaration.

> Parameter '{0}' of operator '{1}' cannot be inout: an operator is invoked as an expression, which has no syntax for passing an argument by reference

`inout` on an operator's parameter.

## RVN2115: Array size must be a constant

Error. Declaration.

> The size of an array must be a compile-time constant, and '{0}' is not

An array size that is not a compile-time constant.

## RVN2116: Array size must be positive

Error. Declaration.

> An array size must be an integer greater than zero; '{0}' is {1}

An array size that folds to something other than a positive integer.

## RVN2117: Index is outside the array

Error. Binding.

> Index {0} is outside '{1}', which has {2} element(s)

A constant index outside a sized array's bounds.

## RVN2118: Buffer element has no memory layout

Error. Declaration.

> '{0}' cannot be the element type of a '{1}': a buffer's elements are host-written memory, and this type has no layout the host could write

A storage buffer whose element type has no memory layout.

## RVN2119: Binding is read-only

Error. Binding.

> '{0}' cannot be assigned to: {1}

A write to a binding the host uploads rather than the shader produces.

## RVN2120: Push constant is not a value

Error. Declaration.

> '{0}' cannot be a push constant: a push constant is bytes the host writes into the command buffer, and '{1}' is a descriptor rather than a value

A `[PushConstant]` on something that is not bytes the host can push.

## RVN2121: Descriptor-set marker on a push constant

Warning. Binding.

> '[{1}]' on '{0}' has no effect: a push constant is not in a descriptor set

A descriptor-set marker on a field that is a push constant.

## RVN2122: Storage image element is not a texel

Error. Declaration.

> '{0}' cannot be the element type of a '{1}': a storage image is read and written four components at a time, so the element must be 'float4', 'int4' or 'uint4'

A storage image whose element is not a four-lane texel.

## RVN2123: Storage image has no format

Error. Declaration.

> '{0}' needs a '[Format("…")]': a storage image's texel format is part of its declaration in both targets. One of: {1}

A storage image with no `[Format("…")]`.

## RVN2124: Storage image format does not match its element

Error. Declaration.

> '{0}' is declared '[Format("{1}")]', which {2}

A `[Format]` naming something that is not a format, or not this image's.

## RVN2125: Format on a declaration with no texel format

Warning. Binding.

> '[Format]' on '{0}' has no effect: only a storage image has a texel format

A `[Format]` on something that is not a storage image.

## RVN2126: Array type has no length

Error. Declaration.

> '{0}' has no length, and an array's length is part of its type on both targets. Give it one — '{1}[4]' — or declare it '{2}<{1}>', which is an array whose count the host decides

An array type with no length.

## RVN2127: Local is read before it is assigned

Error. Declaration.

> '{0}' is read here on a path that has not assigned it. An unassigned local holds whatever the target left in the register, so this reads a different value on every driver

A local read on a path that never assigned it.

## RVN2128: Statement is unreachable

Warning. Declaration.

> This statement cannot be reached: the path to it ends in {0}

A statement no path reaches.

## RVN2129: Not all paths return a value

Error. Declaration.

> '{0}' can reach its end without returning, and its result would be whatever the target left behind

A value-returning function whose end is reachable.

## RVN2130: Atomic target is not shared memory

Error. Binding.

> The first argument of '{0}' cannot be operated on atomically: {1}

An atomic on something no atomic can operate on.

## RVN2131: Group-shared storage must be a shader member

Error. Shader.

> '{0}' is 'groupshared' but is not declared on a shader: workgroup storage belongs to a dispatch, which only a shader has

`groupshared` outside a shader.

## RVN2132: Group-shared storage conflicts with another modifier

Error. Shader.

> '{0}' cannot be both 'groupshared' and {1}: the two say different things about where the value lives

`groupshared` combined with something that decides where the value lives.

## RVN2133: Group-shared type is not supported

Error. Shader.

> '{0}' is 'groupshared' at type '{1}': workgroup storage holds values, and a resource is a descriptor the host binds

A `groupshared` declaration of a type that cannot be workgroup storage.

## RVN2134: Group-shared storage cannot have an initializer

Error. Shader.

> '{0}' is 'groupshared' and cannot have an initializer: workgroup storage starts undefined, so write it and then 'barrier()'

A `groupshared` declaration with an initializer.

## RVN2135: Group-shared storage cannot be read-only

Error. Shader.

> '{0}' is 'groupshared' and read-only: nothing else can write workgroup storage, so every read of it would be undefined — declare it 'var'

A `groupshared` declaration that is also `val` or `readonly`.

## RVN2136: Sampled texture element is not an integer texel

Error. Declaration.

> '{0}' cannot be the element type of a '{1}': the angle-bracket form is for integer-sampled textures and a fetch returns four lanes, so the element must be 'int4' or 'uint4' — a float-sampled texture is the plain 'Texture2D'

A `Texture2D&lt;T&gt;` whose element is not an integer texel.

## RVN2137: Binding cannot contain a boolean

Error. Shader.

> '{0}' is a binding of type '{1}', and a boolean has no representation a host can write: SPIR-V allows 'bool' only in storage classes that are not externally visible. Mark it '[Permutation]' if it is constant for a draw, or declare it 'uint'

A binding whose type contains a `bool`.

## RVN2138: Attribute is not recognised

Warning. Declaration.

> '{0}' is not an attribute Raven reads, so it is ignored. One of: {1}

An attribute whose name is not one the compiler reads.

## RVN2139: Recursive call

Error. Binding.

> '{0}' is reached from its own body — {1} — and Raven has no recursion: a shader has no call stack, and SPIR-V requires an entry point's call graph to have no cycles

A call graph that comes back to where it started — `RVN2139`.

## RVN2140: Empty collection literal

Error. Binding.

> '[]' has no elements to take an element type from, and Raven does not infer one from context; write the elements, or an array declaration with a size

A `[]` with nothing in it to take an element type from — `RVN2140`.

## RVN2141: Expression statement has no effect

Error. Binding.

> This expression's value is discarded and evaluating it does nothing; only an assignment, a call or an increment can stand alone as a statement. A newline ends a statement, so an operator continued onto its own line starts a new one rather than extending the line above

An expression standing alone as a statement that cannot do anything — `RVN2141`.

## RVN2142: Name is a GLSL built-in function

Error. Declaration.

> '{0}' is the name of a GLSL built-in function, so this declaration is a redefinition in GLSL ES — where a global may not share a name with a built-in, unlike desktop GLSL. Rename it; a local or a struct member of this name would be fine

A global declaration named after a GLSL built-in function — `RVN2142`.

## RVN2143: Unrecognised interpolation

Error. Declaration.

> '{0}' is not an interpolation; expected one of {1}. Writing nothing means smooth, which is what a varying does when it is not told otherwise

An `[Interpolation]` whose word is not one of the four — `RVN2143`.

## RVN2144: Interpolation not available for this type

Error. Declaration.

> '{0}' is of integer type '{1}', which has no interpolation to take — every fragment reads the provoking vertex's value. Write [Interpolation("flat")] or nothing at all

An interpolation on an integer varying that is not `flat` — `RVN2144`.

## RVN2145: Interpolation has no effect here

Warning. Declaration.

> [Interpolation] on '{0}' has no effect: {1}. Only a stream field and a graphics entry point's own parameters are interpolated

An `[Interpolation]` on a declaration that is not a varying — `RVN2145`.

## RVN2146: Signed remainder of a negative number

Warning. Binding.

> '%' on '{0}' is undefined in Vulkan when the dividend is negative, and this dividend is written to be: some drivers answer the unsigned remainder. Use Math.Wrap(value, period) for a modulus that is defined everywhere

A signed `%` whose dividend is written to be negative — `RVN2146`.

## RVN2147: Literal is too large

Error. Binding.

> '{0}' does not fit in {1}

A number no type its spelling allows can hold — `RVN2147`.

## RVN2148: Wrong number of indices

Error. Binding.

> '{0}' takes {1} index(es), and {2} were given

An element access with more indices, or fewer, than the value has dimensions — `RVN2148`.

## RVN2149: Parameter default must be a constant

Error. Declaration.

> The default of '{0}' is not a compile-time constant, and a default is written into every call that leaves the argument out

A parameter default that does not fold — `RVN2149`.

## RVN2150: Struct field cannot have an initializer

Error. Declaration.

> '{0}' is a field of the struct '{1}' and cannot have an initializer: a struct value starts zeroed, or as its 'init' makes it. Assign the field in an 'init'

An initializer on a field of a struct — `RVN2150`.

## RVN2151: Enum member does not fit

Error. Declaration.

> The value of '{0}' does not fit: an enum is stored as an 'int', which holds -2147483648 to 2147483647

An enum member, written or implied, outside what an int holds — `RVN2151`.

## RVN2152: Compose binding is ambiguous

Error. Declaration.

> Compose slot '{0}' is bound to '{1}', which is the name of more than one type: {2}. Write the name with its package

A compose binding whose name fits more than one type — `RVN2152`.

## RVN2153: Return would skip an accessor

Error. Declaration.

> An assignment to '{0}' runs 'willSet', 'set' and 'didSet' as one body, and this 'return' would skip the ones after it

A `return` in a `willSet` or `set` that another accessor follows — `RVN2153`.

## RVN3001: Type is not representable on the target

Error. Lowering.

> Type '{0}' cannot be lowered: it has no representation on the target

The binder accepted the type, but it has no GPU representation.

## RVN3002: Construct is not supported in lowering

Error. Lowering.

> {0} cannot be lowered yet

## RVN3003: Target is not addressable

Error. Lowering.

> The target of this assignment has no storage the target can address

## RVN3004: Member has no body

Error. Lowering.

> '{0}' has no body, so there is nothing to lower

## RVN3005: Stream is written by a stage nothing reads it from

Warning. Lowering.

> Stream '{0}' is written by '{1}', but a fragment stage's outputs are render targets rather than interstage values, so nothing downstream reads it

A stream a fragment stage writes: nothing after it reads one.

## RVN3006: Stream used by a compute stage

Error. Lowering.

> Stream '{0}' is used by compute entry point '{1}', but a compute stage has no interstage interface for it to live in

A stream a compute stage uses: it has no interstage interface.

## RVN3007: Push constants exceed the guaranteed size

Warning. Lowering.

> Shader '{0}' pushes {1} bytes, and a Vulkan implementation is only required to offer 128; move the values that change least often into a uniform binding

More push-constant bytes than every Vulkan implementation offers.

## RVN3008: Discard outside a fragment stage

Error. Lowering.

> 'discard' is reachable from {0} entry point '{1}', and only a fragment stage has a fragment to throw away

A `discard` a stage other than a fragment one reaches.

## RVN3010: Malformed IR

Error. IR.

> {0}

IR that is not well formed, which the verifier found.

## RVN3011: Shared bindings disagree

Error. Lowering.

> '{0}' is declared [Shared] more than once in '{1}' and the declarations do not match: {2}. A shared binding is one resource recognised by its name, so every declaration of it has to be the same kind in the same set

Two `[Shared]` declarations of one name that are not one resource.

## RVN3012: Workgroup storage outside a compute stage

Error. Lowering.

> {0} is reachable from {1} entry point '{2}', and only a compute dispatch has workgroups

Workgroup storage (a `groupshared` variable or a barrier) a stage other than a compute one reaches.

## RVN3013: Implicit level of detail outside a fragment stage

Warning. Lowering.

> 'Sample' is reachable from {0} entry point '{1}', which has no derivatives to imply a level of detail — the backend substitutes level 0. Say 'SampleLevel' to state the level you meant

A `Sample`, whose level of detail the derivatives imply, a stage with no derivatives reaches.

## RVN3014: Derivative outside a fragment stage

Error. Lowering.

> 'ddx' or 'ddy' is reachable from {0} entry point '{1}', and only a fragment stage has neighbouring fragments to take a difference across

`ddx` or `ddy` in a stage with no quads to take a difference across.

## RVN3015: Receiver cannot be changed

Error. Lowering.

> This member changes the value it is called on, and '{0}' cannot be assigned to

A member that changes its receiver, called on what cannot change.

## RVN4001: Not expressible in the target language

Error. CodeGen.

> {0} cannot be expressed in {1}

The IR is valid, but this target has no way to express it: an unsized array in a uniform, say.

## RVN4002: Not implemented by this backend

Error. CodeGen.

> {0} is not implemented by the {1} backend yet

A construct the backend has not implemented yet.

## RVN4003: Dropped by the target

Info. CodeGen.

> {0}

Something the target silently drops; worth saying out loud.

## RVN5001: Exported function reads a shader binding

Error. Library.

> '{0}' reads the shader binding '{1}', so it cannot be exported to a library: a binding belongs to the shader that declares it and is not linked into a consumer

A body being exported reads a shader-level binding, which a consumer cannot supply. Reported in the library, where it can be fixed: a binding's `(set, binding)` is assigned per effect, so the function linked into another shader would name storage that shader never declared.

## RVN5002: Entry point is not exported

Info. Library.

> The {1} entry point '{0}' is not exported: a library supplies types and functions, and a pipeline stage is generated per effect

A shader's entry point is not part of what a library exports: said rather than silent, as an author who wrote `[FragmentShader]` in a library file believes something about what shipping it does.

## RVN5003: Referenced type is hidden by a source declaration

Warning. Link.

> '{0}' from library '{1}' is hidden by the declaration of the same name in this compilation

A referenced type has the qualified name of one declared in source. Source wins, but silently preferring one of two same-named types is how a shader binds against the definition its author was not reading.

## RVN5004: Referenced type could not be resolved

Error. Link.

> Library '{0}' refers to the type '{1}', which none of the supplied references declares

A library names a type none of the references declares: a command-line mistake, whose symptom would otherwise be a member that cannot be found on a type whose source nobody has.

## RVN5005: Duplicate library reference

Warning. Link.

> The library '{0}' is referenced more than once; the first reference is used

Two references declare the same library name.

## RVN5006: Permutation key is baked into the library

Warning. Library.

> The permutation key '{0}' was read while building this library, so the value it had is baked into the exported bodies and a consumer cannot vary it

A permutation key was read while building the library, so its value is baked into the exported bodies; the symptom otherwise is a consumer's define that appears to be ignored.

## RVN5007: Exported function uses a stream

Error. Library.

> '{0}' uses the stream '{1}', so it cannot be exported to a library: a stream's location belongs to the shader that declares it, and matching streams across libraries by name is not implemented

A body being exported touches a `stream`, whose location is the consuming shader's stream list: linking it would mean matching two shaders' streams by name.

## RVN5008: Exported function uses group-shared storage

Error. Library.

> '{0}' uses the group-shared variable '{1}', so it cannot be exported to a library: workgroup storage belongs to the dispatch that declares it

A body being exported touches `groupshared` storage, which belongs to the consuming dispatch's workgroups.

## RVN5009: Exported function needs a buffer as a parameter

Error. Library.

> '{0}' takes the length of its parameter '{1}', or operates on it atomically, so it cannot be exported to a library: neither target passes a buffer to a function

An exported function that needs a parameter to be a buffer — `RVN5009`.

## RVN5010: Inherited binding is not in the library

Error. Library.

> '{0}' inherits the binding '{1}' from '{2}', which is in a library, and a library carries no bindings. Compile the library's source with this shader ('--source'), or declare the binding here

A shader derived from a library's shader that declares bindings — `RVN5010`.
