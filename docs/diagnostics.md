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

## RVN1005: Leading zero

Warning. Syntax.

> '{0}' is read as a decimal number, where HLSL and GLSL read an octal one: leave out the zero, or write a pattern of bits with '0x' or '0b'

A decimal integer that begins with a zero, which C, HLSL and GLSL read as an octal one.

## RVN2001: Duplicate declaration

Error. Declaration.

> '{0}' is already declared in this scope

Two declarations have one name where only one may: two types of a package with the same number of type parameters, two members of a type that are no overloads of each other, or two locals of a block. Rename one.

## RVN2002: Type not found

Error. Declaration.

> The type or namespace name '{0}' could not be found

No type of the name can be seen from here. Check the spelling, and that the file has an `import` of the package that declares it, or the full name.

## RVN2003: Not a type

Error. Declaration.

> '{0}' is not a type

The name is there, and is a variable, a function or a package, where a type is asked for.

## RVN2004: Wrong number of type arguments

Error. Declaration.

> '{0}' takes {1} type argument(s), but {2} were given

A generic type or function is given more or fewer types between `<` and `>` than it declares.

## RVN2005: Circular definition

Error. Declaration.

> The definition of '{0}' is circular

What the declaration is depends on itself: a constant whose value reads it, or a field whose type is inferred from it. Write one of them out.

## RVN2006: Cannot infer type

Error. Declaration.

> '{0}' needs either a type annotation or an initializer

A `var` or `val` with neither `: Type` nor `= value` says nothing about its type.

## RVN2007: Cyclic base type

Error. Declaration.

> '{0}' cannot inherit from itself, directly or indirectly

A type is its own base, or one of its bases has it as a base.

## RVN2008: Recursive struct layout

Error. Declaration.

> '{0}' contains itself — {1} — so it has no finite size; a field holds its value in place and Raven has no reference for one to hold instead

A struct whose storage reaches itself.

## RVN2010: Undefined name

Error. Binding.

> The name '{0}' does not exist in the current context

Nothing of the name is declared where it is used: no local, parameter, member, type or built-in function. Check the spelling, and that the file imports the package.

## RVN2011: Member not found

Error. Binding.

> '{0}' does not contain a definition for '{1}'

The type has no member of the name. A vector has the lanes `xyzw` and `rgba`, and as many of them as its size.

## RVN2013: Type used as a value

Error. Binding.

> '{0}' is a type, which is not valid in this context

A type stands where a value is asked for. `Type(…)` makes a value, and `Type.member` reads a static member.

## RVN2014: 'self' outside a type

Error. Binding.

> '{0}' is only valid inside a type declaration

`self` and `base` are the value whose method runs, and there is none outside of a type or in a static function.

## RVN2015: No base type

Error. Binding.

> '{0}' has no base type, so 'base' cannot be used here

`base` is written in a type that inherits from none.

## RVN2020: Cannot convert type

Error. Binding.

> Cannot implicitly convert type '{0}' to '{1}'

A value is of another type than what it is given to, and the conversion is not made by itself: it could lose something, or there is none. Where there is one, write it: `int(x)`.

## RVN2021: No conversion exists

Error. Binding.

> Cannot convert type '{0}' to '{1}'

There is no conversion between the two types, not even a written one.

## RVN2022: Operator not defined

Error. Binding.

> Operator '{0}' cannot be applied to operands of type '{1}' and '{2}'

No operator of the name takes these two types, built in or declared. Vectors of different sizes are the usual cause, or an `int` beside a `uint`.

## RVN2023: Operator not defined

Error. Binding.

> Operator '{0}' cannot be applied to an operand of type '{1}'

The operator does not take a value of the type, such as `!` a number.

## RVN2024: Condition must be bool

Error. Binding.

> Cannot use a value of type '{0}' as a condition; expected 'bool'

The condition of an `if`, a loop or a `?:` is a `bool`, and a number is not one: write `x != 0`.

## RVN2025: String literal is not a value

Error. Binding.

> A string literal is metadata only; it is valid in an attribute argument, not as a value

There are no strings in a shader. One is only written in an attribute, as in `[Semantic("SV_Target")]`.

## RVN2030: Not invocable

Error. Binding.

> '{0}' is not a method and cannot be invoked

What stands before the `(` is no function, method or type.

## RVN2031: No applicable overload

Error. Binding.

> No overload of '{0}' takes the given arguments ({1})

Functions of the name are there, and none has parameters that take these arguments. The message has their types: one needs a conversion, is missing or is too many.

## RVN2032: Ambiguous invocation

Error. Binding.

> The call to '{0}' is ambiguous between {1}

Two overloads take the arguments equally well. Convert an argument to say which is meant.

## RVN2033: Wrong number of arguments

Error. Binding.

> '{0}' takes {1} argument(s), but {2} were given

The function is given more or fewer arguments than it has parameters.

## RVN2034: No matching constructor

Error. Binding.

> '{0}' has no constructor taking the given arguments ({1})

The type has no `init` that takes these arguments. A struct without one takes its fields in order.

## RVN2040: Not assignable

Error. Binding.

> '{0}' cannot be assigned to; it is read-only

A `val`, a constant, a parameter that is not `inout` or a uniform value does not change. Copy it into a `var`.

## RVN2041: Not assignable

Error. Binding.

> The left-hand side of an assignment must be a variable, field or property

What stands before the `=` is a value and no place that keeps one, such as the result of a call.

## RVN2042: Unexpected return value

Error. Binding.

> '{0}' returns no value, so 'return' cannot take an expression

A function without a result type gives nothing back: leave the value out, or declare the type.

## RVN2043: Missing return value

Error. Binding.

> '{0}' returns '{1}', so 'return' requires an expression

A `return` without a value in a function that declares a result.

## RVN2044: Cannot index

Error. Binding.

> Cannot apply indexing to a value of type '{0}'

Only an array, a buffer, a vector, a matrix and a type with an indexer are indexed.

## RVN2045: Not iterable

Error. Binding.

> Cannot iterate over a value of type '{0}'

A `for` goes over a range, as in `0 ..< n`, or over an array whose length is known.

## RVN2050: Duplicate entry point

Error. Shader.

> Shader '{0}' declares more than one '{1}' entry point

A shader has one method for each stage. Put the other into a shader of its own.

## RVN2051: Generic entry point

Error. Shader.

> Entry point '{0}' cannot be generic

A stage is called by the device, which has no types to give it.

## RVN2052: Stage attribute outside a shader

Error. Shader.

> '{0}' is only valid on a method declared in a shader

The attribute makes a method a stage, and only a shader has stages.

## RVN2053: Resource outside a shader

Error. Shader.

> A resource of type '{0}' can only be declared as a shader field

A texture, a sampler, a buffer or an acceleration structure is bound by the host, to a field of a shader. A function takes one as a parameter.

## RVN2054: Declaration outside a type

Error. Declaration.

> '{0}' is declared at package level; a {1} belongs to a shader, struct, protocol or enum

A member written straight into a file rather than into a shader, struct, protocol or enum.

## RVN2060: Permutation outside a shader

Error. Shader.

> '{0}' is marked [Permutation] but is not a shader field; only a shader declares permutation keys

`[Permutation]` makes a key of a shader's field, and stands on something else.

## RVN2061: Mutable permutation

Error. Shader.

> Permutation key '{0}' must be declared 'val' or 'const' — it is fixed when the shader is compiled

A key has one value in each variant, so nothing can assign to it: declare it `val`.

## RVN2062: Unsupported permutation type

Error. Shader.

> Permutation key '{0}' has type '{1}'; a permutation key must be bool, int or uint

The value of a key comes from the command line or the host, as a `bool`, an `int` or a `uint`.

## RVN2063: Permutation without a default

Error. Shader.

> Permutation key '{0}' needs a literal initializer: it is the value used when the key is not supplied

A key has a default, and it is a literal: `true`, `4`, or a number with a sign. Another constant or an expression is not taken.

## RVN2064: Permutation value has the wrong type

Error. Shader.

> Permutation key '{0}' was supplied '{1}', and takes {2}

The value given with `-D`, or by the host, is not one of the key's type.

## RVN2065: Assignment to a permutation key

Error. Shader.

> Permutation key '{0}' cannot be assigned; its value is fixed when the shader is compiled

The key is read in the shader, and assigned to: it has one value in the whole variant.

## RVN2070: compose outside a shader

Error. Shader.

> '{0}' is declared 'compose' but is not a shader field; only a shader composes

`compose` makes a slot of a shader's field, which another shader fills, and stands on something else.

## RVN2071: compose slot is not protocol-typed

Error. Shader.

> Compose slot '{0}' has type '{1}'; a slot must be declared against a protocol so any implementation fits

What fills a slot is chosen when the shader is compiled, so the slot is of a protocol, which says what each has.

## RVN2072: compose slot's default is not a shader name

Error. Shader.

> Compose slot '{0}' can only be initialized with the name of a shader, which is its default when the compilation binds nothing

The default of a slot is the name of a shader that fits it, as in `compose val light: ILight = Sun`.

## RVN2073: Unfilled compose slot

Error. Shader.

> Compose slot '{0}' of type '{1}' has no implementation bound

Nothing fills the slot. Give it a shader with `-C name=Shader`, or a default in the source: `compose val name: IProtocol = Shader`.

## RVN2074: compose binding names an unknown shader

Error. Shader.

> Compose slot '{0}' is bound to '{1}', which is not a type in this compilation

The shader that `-C`, or the default of the slot, names is not in the files or libraries of this compilation. A name in a package may need the package before it.

## RVN2075: compose binding is not a shader

Error. Shader.

> Compose slot '{0}' is bound to '{1}', which is {2}; only a shader can fill a slot

The slot is given a struct, a protocol or an enum. It takes a shader.

## RVN2076: compose binding does not implement the protocol

Error. Shader.

> Shader '{1}' does not implement '{2}', so it cannot fill compose slot '{0}'

The shader that is given to the slot does not have the slot's protocol among its bases. Write it there: `shader Sun : ILight`.

## RVN2077: Assignment to a compose slot

Error. Shader.

> Compose slot '{0}' cannot be assigned; its implementation is chosen when the shader is compiled

A slot is filled when the shader is compiled, and stays so.

## RVN2080: Value parameter outside a shader

Error. Shader.

> '{0}' is a value parameter, which only a shader may declare

`<val N: int>` is a value that a shader is compiled with. A struct, a protocol and a function take types only.

## RVN2081: Unsupported value parameter type

Error. Shader.

> Value parameter '{0}' has type '{1}'; a value parameter must be bool, int or uint

A value parameter is a `bool`, an `int` or a `uint`.

## RVN2082: Value parameter without a value

Error. Shader.

> Value parameter '{0}' of '{1}' has no value; supply one as '{1}.{0}=…' or '{0}=…'

A shader with value parameters is compiled for one value of each. Give it with `-D Name=value`, or with `-D Shader.Name=value` where two shaders have one of the name.

## RVN2083: Value parameter has the wrong type

Error. Shader.

> Value parameter '{0}' was supplied '{1}', and takes {2}

The value given with `-D`, or by the host, is not one of the parameter's type.

## RVN2084: Assignment to a value parameter

Error. Shader.

> Value parameter '{0}' cannot be assigned; its value is fixed when the shader is compiled

The parameter has one value in the whole variant.

## RVN2090: Conflicting descriptor-set markers

Error. Shader.

> '{0}' is marked both '{1}' and '{2}'; a binding belongs to exactly one descriptor set

`[PerFrame]`, `[PerView]`, `[PerMaterial]`, `[PerDraw]` and their like each name a descriptor set, and a binding is in one.

## RVN2091: Descriptor-set marker on something that is not a binding

Warning. Declaration.

> '{0}' is not a descriptor binding, so '{1}' has no effect

The attribute says in which descriptor set a binding is, and what it is on is none: a constant, a stream or a local value.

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

An enum member's initializer did not evaluate to a compile-time integer.

## RVN2095: Attribute on a statement has no effect

Warning. Binding.

> '{0}' is no hint for a statement and has no effect; one has 'Unroll', 'Loop', 'Branch' and 'Flatten'

An attribute on a statement that is no hint: nothing reads it.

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

> The workgroup size on '{0}' must be one to three positive integer constants, given positionally — a literal, or anything that folds to one — and an 'int' has to hold their product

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

## RVN2109: Built-in has the wrong type

Error. Shader.

> '{0}' is of type '{1}', and '{2}' is declared '{3}'

A parameter or an output with the `[Semantic]` of a built-in value, and not of its type.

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

Warning. Declaration.

> '[{1}]' on '{0}' has no effect: a push constant is not in a descriptor set

A descriptor-set marker on a field that is a push constant.

## RVN2122: Storage image element is not a texel

Error. Declaration.

> '{0}' cannot be the element type of a '{1}': a storage image is read and written four components at a time, so the element must be 'float4', 'int4' or 'uint4'

A storage image whose element is not a four-lane texel.

## RVN2123: Storage image has no format

Error. Declaration.

> '{0}' needs a '[Format("…")]': a storage image's texel format is part of its declaration on every target. One of: {1}

A storage image with no `[Format("…")]`.

## RVN2124: Storage image format does not match its element

Error. Declaration.

> '{0}' is declared '[Format("{1}")]', which {2}

A `[Format]` naming something that is not a format, or not this image's.

## RVN2125: Format on a declaration with no texel format

Warning. Declaration.

> '[Format]' on '{0}' has no effect: only a storage image has a texel format

A `[Format]` on something that is not a storage image.

## RVN2126: Array type has no length

Error. Declaration.

> '{0}' has no length, and an array's length is part of its type on every target. Give it one: '{1}[4]'{2}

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

A `Texture2D<T>` whose element is not an integer texel.

## RVN2137: Binding cannot contain a boolean

Error. Shader.

> '{0}' is a binding of type '{1}', and a boolean has no representation a host can write: SPIR-V allows 'bool' only in storage classes that are not externally visible. Mark it '[Permutation]' if it is constant for a draw, or declare it 'uint'

A binding whose type contains a `bool`.

## RVN2138: Attribute is not recognized

Warning. Declaration.

> '{0}' is not an attribute Raven reads, so it is ignored. One of: {1}

An attribute whose name is not one the compiler reads.

## RVN2139: Recursive call

Error. Binding.

> '{0}' is reached from its own body — {1} — and Raven has no recursion: a shader has no call stack, and SPIR-V requires an entry point's call graph to have no cycles

A call graph that comes back to where it started.

## RVN2140: Empty collection literal

Error. Binding.

> '[]' has no elements to take an element type from, and Raven does not infer one from context; write the elements, or an array declaration with a size

A `[]` with nothing in it to take an element type from.

## RVN2141: Expression cannot stand alone as a statement

Error. Binding.

> Only an assignment, a call or an increment can stand alone as a statement, and the value of this expression goes nowhere; to call one function or another, use an 'if'. A newline ends a statement, so an operator continued onto its own line starts a new one rather than extending the line above

An expression standing alone as a statement that is none of those that may.

## RVN2142: Name is a GLSL built-in function

Error. Declaration.

> The binding '{0}' of shader '{1}' has the name of a GLSL built-in function, which is a redefinition in GLSL ES — where a global may not share a name with a built-in, unlike desktop GLSL. Rename it: a host finds it by its name, so it is not renamed here; a function, a type, a local or a struct member of this name is fine

A binding named after a GLSL built-in function, for a target where that is a redefinition.

## RVN2143: Unrecognized interpolation

Error. Declaration.

> '{0}' is not an interpolation; expected one of {1}. Writing nothing means smooth, which is what a varying does when it is not told otherwise

An `[Interpolation]` whose word is not one of the four.

## RVN2144: Interpolation not available for this type

Error. Declaration.

> '{0}' is of integer type '{1}', which has no interpolation to take — every fragment reads the provoking vertex's value. Write [Interpolation("flat")] or nothing at all

An interpolation on an integer varying that is not `flat`.

## RVN2145: Interpolation has no effect here

Warning. Declaration.

> [Interpolation] on '{0}' has no effect: {1}. Only a stream field and a graphics entry point's own parameters are interpolated

An `[Interpolation]` on a declaration that is not a varying.

## RVN2147: Literal is too large

Error. Binding.

> '{0}' does not fit in {1}

A number no type its spelling allows can hold.

## RVN2148: Wrong number of indices

Error. Binding.

> '{0}' takes {1} index(es), and {2} were given

An element access with more indices, or fewer, than the value has dimensions.

## RVN2149: Parameter default must be a constant

Error. Declaration.

> The default of '{0}' is not a compile-time constant, and a default is written into every call that leaves the argument out

A parameter default that does not fold.

## RVN2150: Struct field cannot have an initializer

Error. Declaration.

> '{0}' is a field of the struct '{1}' and cannot have an initializer: a struct value starts zeroed, or as its 'init' makes it. Assign the field in an 'init'

An initializer on a field of a struct.

## RVN2151: Enum member does not fit

Error. Declaration.

> The value of '{0}' does not fit: an enum is stored as an 'int', which holds -2147483648 to 2147483647

An enum member, written or implied, outside what an int holds.

## RVN2152: Compose binding is ambiguous

Error. Shader.

> Compose slot '{0}' is bound to '{1}', which is the name of more than one type: {2}. Write the name with its package

A compose binding whose name fits more than one type.

## RVN2153: Return would skip an accessor

Error. Declaration.

> An assignment to '{0}' runs 'willSet', 'set' and 'didSet' as one body, and this 'return' would skip the ones after it

A `return` in a `willSet` or `set` that another accessor follows.

## RVN2154: Initial value of a binding must be a constant

Error. Declaration.

> The initial value of '{0}' is not a constant scalar or vector, and only that reaches the host, which fills the binding

The initial value of a binding that does not fold.

## RVN2155: Type cannot cross a stage boundary

Error. Declaration.

> {0} of the {1} stage '{2}' is of type '{3}', which a stage cannot take or give: only a 'float', an 'int', a 'uint' or a vector of one has a location. Pass a struct as a parameter for each part, or as streams from one stage to the next, a wider value as several, and a boolean as an integer

A graphics stage's parameter or result of a type that no location carries.

## RVN2156: Field cannot be the material index

Error. Declaration.

> '{0}' cannot be the material index of '{1}': {2}

A `[MaterialIndex]` that cannot pick a record.

## RVN2157: Collection is too long

Error. Binding.

> A collection with a spread has at most {0} elements, as each is copied by itself, and this one has more. Fill an array in a loop

A collection that a spread makes too long.

## RVN2158: Chain of declarations is too long

Error. Declaration.

> This is reached through {0} declarations, each of which needs the next one for its type or its value, and that is the most there may be. Write one of them with its type and a literal

Declarations that each need the next one, too many of them.

## RVN2159: Initializer of a constant must be a constant

Error. Declaration.

> '{0}' is 'const', and {1}

A `const` without a value that is known here.

## RVN2160: Shift count is out of range

Error. Binding.

> A value of type '{0}' is shifted by 0 to {1} bits, and {2} is outside that: what a target gives for it is undefined

A shift by a constant count that no target gives a result for.

## RVN2161: Default without a type

Error. Binding.

> A 'default' alone has no type; write the type it is the default of, 'default(float3)' for one

A `default` without its type.

## RVN2162: Call returns nothing

Error. Binding.

> '{0}' returns nothing, so it is no value; call it as a statement of its own

A call that returns nothing, used as a value.

## RVN2163: Void is not the type of a value

Error. Binding.

> 'void' says that a function returns nothing; nothing else can be of it

`void` as the type of a value.

## RVN2164: Label comes twice

Error. Binding.

> This 'switch' has '{0}' already, so this section would never be the one that runs

A `switch` with one value, or `default`, twice.

## RVN2165: Type cannot be switched on

Error. Binding.

> A 'switch' is on a number, a bool or an enum, and this is of type '{0}'

A `switch` on what is no scalar and no enum.

## RVN2166: Range outside a for

Error. Binding.

> A range is only what a 'for' goes through: it is no value, and nothing is sliced with one

A range that no `for` goes through.

## RVN2167: Range is not of numbers

Error. Binding.

> A range goes from one number, or member of an enum, to another, and these are of type '{0}'

A range between what is no number and no enum.

## RVN2168: Member belongs to a value

Error. Binding.

> '{0}' is a member of a value of '{1}', not of the type; reach it through a value, or by its name alone inside the type

A member of a value reached through its type's name.

## RVN2169: Name takes no type arguments

Error. Binding.

> '{0}' is no type and no function, so it takes no type arguments

Type arguments on what is no type and no function.

## RVN2170: Jump outside a loop

Error. Binding.

> '{0}' is in no {1}

A `break` or a `continue` with nothing around it to leave.

## RVN2171: Function is not called

Error. Binding.

> '{0}' is a function, and no value until it is called: '{0}(…)'

A function named as a value.

## RVN2172: Tuple element name is taken

Error. Binding.

> '{0}' is what the element at that place is called, so no other can be

`ItemN` as the name of another element than the N-th.

## RVN2173: Shader is no value

Error. Binding.

> '{0}' is a shader here, and only its members are values: '{0}.name'

`self` or `base` of a shader without a member.

## RVN2174: Type name is ambiguous

Error. Binding.

> '{0}' is in more than one imported package: {1}. Write the one that is meant with its package

A type name that more than one imported package has.

## RVN2175: Import names nothing

Warning. Binding.

> No source and no library given here has the {0} '{1}', so this import brings nothing

An `import` that names no package, or no type.

## RVN2176: Name of a built-in type

Error. Declaration.

> '{0}' is a built-in type wherever a type is written, so none can be declared with its name

A declaration that takes the name of a built-in generic type.

## RVN2177: Type parameter of an outer type

Error. Declaration.

> '{0}' is a type parameter of '{1}', which a type nested in it does not have; give the nested type one of its own

A nested type that names a type parameter of the one around it.

## RVN2178: Built-in named twice

Error. Shader.

> '{0}' already has '{1}', and a stage has it once: {2} that one

A stage built-in that two parameters or two outputs name.

## RVN2179: Array of storage images

Error. Declaration.

> '{0}' is an array of '{1}', and only textures come in arrays; declare an image for each

An array of storage images.

## RVN2180: Unknown stage semantic

Error. Shader.

> '{0}' is nothing that a {1} stage {2}; it has {3}

A semantic that the stage does not have.

## RVN2181: Outputs share a render target

Error. Shader.

> '{0}' and '{1}' are both written to render target {2}

Two outputs at one render target.

## RVN2182: Vertex stage without a position

Warning. Shader.

> The vertex stage '{0}' gives no position, so nothing is drawn: return a 'float4', marked 'SV_Position' or with no semantic

A vertex stage that gives no position.

## RVN2183: Not a base

Error. Declaration.

> '{0}' cannot be a base of '{1}': {2}

A base that a type of that kind cannot have.

## RVN2184: Resource used as a value

Error. Shader.

> '{0}' is '{1}', and a resource is no value: only a binding and a parameter can be one{2}

A resource where a value is.

## RVN2185: Protocol not implemented

Error. Declaration.

> '{0}' does not implement '{1}': {2}

A type that lacks what its protocol asks for.

## RVN2186: Nothing to override

Error. Declaration.

> '{0}' is an override, and {1}

An `override` that replaces nothing.

## RVN2187: Override of another type

Error. Declaration.

> '{0}' is '{1}' and replaces '{2}', which is '{3}'

A member that replaces one of another type.

## RVN2188: Replaces without override

Warning. Declaration.

> '{0}' replaces '{1}': write 'override' where that is meant, and another name where it is not

A member that replaces its base's without the word.

## RVN2189: No instance

Error. Binding.

> '{0}' is of an instance, and '{1}' is static

An instance member where there is no instance.

## RVN2190: No such parameter

Error. Binding.

> '{0}' has no parameter '{1}'

An argument for a parameter that is not there.

## RVN2191: Type arguments needed

Error. Binding.

> '{0}' is generic: write its type arguments, as in '{1}'

A generic called without its type arguments.

## RVN2192: Named argument not taken

Error. Binding.

> '{0}' takes its arguments by position, and '{1}' is a name

A named argument where nothing has a name.

## RVN2193: Repeated modifier

Warning. Declaration.

> '{0}' is written more than once on {1} '{2}'

A modifier written again.

## RVN2194: Geometry shaders are not supported

Error. Shader.

> '{0}' cannot be a geometry stage: there is no way yet to say what primitives it takes or to emit a vertex

A geometry stage, which nothing can be written with yet.

## RVN2195: Attribute has no effect here

Warning. Declaration.

> '{0}' has no effect on {1} '{2}': it goes on {3}

An attribute where nothing reads it.

## RVN2196: Attribute needs a name

Error. Declaration.

> '{0}' takes a name in quotes, such as [{0}("{1}")]

An attribute without the name it is for.

## RVN2197: Attribute argument has no effect

Warning. Declaration.

> '{0}' takes {1}: what else it is given has no effect

Arguments that an attribute does not read.

## RVN2198: Repeated attribute

Warning. Declaration.

> '{0}' is already on {1} '{2}', and only the first is read

An attribute written again.

## RVN2199: Method is more than one stage

Error. Shader.

> '{0}' is already marked '{1}': a method is one stage, once

A method marked as two stages.

## RVN2200: Permutation key is not declared

Warning. Shader.

> '{0}' is no 'bool' permutation key of '{1}', so '{2}' is the material index only where a host names it all the same

A material index for a key that there is not.

## RVN2201: Hint is not for this statement

Error. Binding.

> '{0}' {1}

A hint on a statement that it is not for, or beside its opposite.

## RVN2202: Type has no values

Error. Binding.

> '{0}' is not the type of a value: {1}

A protocol or a shader as the type of a value.

## RVN2203: Index is below zero

Error. Binding.

> Index {0} of '{1}' is below zero, where nothing is

A constant index below zero of what has no length.

## RVN2204: Name is ambiguous

Error. Binding.

> '{0}' is in more than one statically imported type: {1}. Write the one that is meant with its type

A field or property of more than one `import static`.

## RVN2205: Array of buffers

Error. Declaration.

> '{0}' is an array of '{1}', and only textures come in arrays; declare a buffer for each

An array of buffers, which no target has.

## RVN2206: Too many bases

Error. Declaration.

> '{0}' has more than {1} types above it, each the base of the one before, and that is the most there may be

Too many types, each of which has the next one as its base.

## RVN2207: Static field is no constant

Error. Declaration.

> '{0}' is 'static' and no constant, and there is no storage that all values share: write 'const val {0}' for a constant, or leave 'static' out

`static` on a field that is no constant.

## RVN2208: Member of a protocol has a body

Error. Declaration.

> '{0}' is {1}, and a protocol only says what a type that has it must have

A member of a protocol that has code.

## RVN2209: compose binding is generic

Error. Shader.

> Shader '{1}' is generic, and nothing makes an instantiation of a shader, so it cannot fill compose slot '{0}'

A generic shader in a compose slot.

## RVN2210: Property has no 'get'

Error. Declaration.

> '{0}' has no 'get', and a property that cannot be read is none: write one, or a method that takes the value

A property that cannot be read.

## RVN2211: Override changes its stage

Error. Shader.

> '{0}' has {1}, which '{2}' has not, and what the stage takes and gives is what it says there: write it there, or give this one the attribute of the stage

An override that gives a stage another semantic than its base.

## RVN2212: Too many render targets

Error. Shader.

> '{0}' would be render target {1}, the one after the output before it, and the last there is is {2}: give it a [Semantic] of its own

An output past the last render target.

## RVN2213: Array of arrays of textures

Error. Declaration.

> '{0}' is an array of arrays of '{1}', and a target binds one array; declare it with one length, and index it with 'row * length + column'

An array of arrays of textures or samplers.

## RVN2214: Condition is an assignment

Warning. Binding.

> This condition assigns to '{0}' and does not compare it: write '==', or a second pair of parentheses if it is meant

An assignment as a condition.

## RVN2215: Argument is given twice

Error. Binding.

> '{0}' has a value already: '{1}' takes one for each name

A second value for one parameter or field: by its name after its place, or by its name twice.

## RVN2216: Argument without a name after one out of its place

Error. Binding.

> An argument without a name cannot follow '{0}', which is out of its place in '{1}': give it its name

An argument by its place, after one by its name that stands elsewhere than its place: no place is left to count from.

## RVN2217: Spread of what is no array

Error. Binding.

> '..' takes the elements of an array, and this is a '{0}'

`..x` in a list, of an `x` that is no array.

## RVN2218: Entry point default is not used

Warning. Shader.

> The default of parameter '{0}' has no effect: the entry point '{1}' is called by the pipeline, which gives a value of its own

A default of a parameter that only the pipeline gives a value.

## RVN2219: Compose slot cannot be constant

Error. Shader.

> Compose slot '{0}' cannot also be 'const': what fills it is a shader, and no value

A slot is filled when the shader is composed, and is no constant.

## RVN3001: Type is not representable on the target

Error. Lowering.

> Type '{0}' cannot be lowered: it has no representation on the target

The binder accepted the type, but it has no GPU representation.

## RVN3002: Construct is not supported in lowering

Error. Lowering.

> {0} cannot be lowered yet

The binder takes this, and Raven cannot make code of it yet. The message says what it is; write it another way.

## RVN3003: Target is not addressable

Error. Lowering.

> The target of this assignment has no storage the target can address

What is assigned to is taken by the binder, and is no place in memory that a target can write to.

## RVN3004: Member has no body

Error. Lowering.

> '{0}' has no body, so there is nothing to lower

A function that is called, or a stage, has no body. Only a protocol declares one without.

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

> '{0}' is declared [Shared] more than once in '{1}' and the declarations do not match: {2}. A shared binding is one resource recognized by its name, so every declaration of it has to be of the same type, with the same access, in the same set

Two `[Shared]` declarations of one name that are not one resource.

## RVN3012: Workgroup storage outside a compute stage

Error. Lowering.

> {0} is reachable from {1} entry point '{2}', and only a compute dispatch has workgroups

Workgroup storage (a `groupshared` variable or a barrier) a stage other than a compute one reaches.

## RVN3013: Implicit level of detail outside a fragment stage

Warning. Lowering.

> '{0}' is reachable from {1} entry point '{2}', which has no derivatives to imply a level of detail — the backend substitutes level 0. Say '{3}' to state the level you meant

A `Sample`, whose level of detail the derivatives imply, a stage with no derivatives reaches.

## RVN3014: Derivative outside a fragment stage

Error. Lowering.

> 'ddx' or 'ddy' is reachable from {0} entry point '{1}', and only a fragment stage has neighboring fragments to take a difference across

`ddx` or `ddy` in a stage with no quads to take a difference across.

## RVN3015: Receiver cannot be changed

Error. Lowering.

> This member changes the value it is called on, and '{0}' cannot be assigned to

A member that changes its receiver, called on what cannot change.

## RVN3016: Binding is too large to lay out

Error. Lowering.

> '{0}' ends more than 4294967295 bytes into {1}, and no target can write an offset past that

A binding that ends past what 32 bits can say.

## RVN3017: Block has too many members

Error. Lowering.

> With '{0}', {1} has more than {2} members, counting those of the structs in it

A block with more members than a host could name.

## RVN3018: More than one material index

Error. Lowering.

> Shader '{0}' has {1} material indexes, with those of what it derives from and composes: {2}. One index picks the record of all of them

Two shaders of a composition that each bring a `[MaterialIndex]`.

## RVN3019: Type has no comparison

Error. Lowering.

> '{1}' is applied here to two values of a type parameter that is '{0}', which has none

A generic function that compares two values of a type with no `==` or `!=`.

## RVN3020: Stream is written in part

Warning. Lowering.

> Stream '{0}' is written by '{1}' but for its {2}, which the next stage then reads as whatever was there

A stream of which a vertex stage writes some lanes only.

## RVN3021: Stream is read and never written

Warning. Lowering.

> Stream '{0}' is read by '{1}', and no stage before it writes it, so there is nothing to read

A stream that a stage reads and that no stage of the shader before it writes.

## RVN3022: Fragment parameter is never written

Warning. Lowering.

> '{0}' comes to the fragment stage '{1}' from the stage before it, and '{2}' gives only its position and streams: declare it as a 'stream' and assign it there

A fragment stage's parameter that the shader's vertex stage does not write.

## RVN3023: Too many instantiations

Error. Lowering.

> '{0}' cannot be instantiated: {1}

A generic whose instantiations have no end, or too many.

## RVN3024: Change is lost

Warning. Lowering.

> This member changes the value it is called on, and '{0}' is a value that nothing reads afterwards

A member that changes a value which is dropped.

## RVN3025: Calls nested too deep

Error. Lowering.

> The calls that begin at '{0}' nest more than {1} deep

Calls that nest deeper than the compiler follows.

## RVN3026: Struct has no fields

Error. Lowering.

> Shader '{0}' has a value of '{1}', a struct without fields, which no target can hold: give it a field, or make what it does static

A value of a struct that has nothing in it.

## RVN3027: Storage images are passed in too many ways

Error. Lowering.

> The stage '{0}' passes storage images to '{1}' and other functions in more than {2} ways, and each is a function of its own on the targets: use the images there by their names

A stage whose functions pass storage images on in too many ways.

## RVN3028: Structs nested too deep

Error. Lowering.

> '{0}' has more than {1} structs in it, each in the one before, and that is the most there may be

Structs that are in one another too deep.

## RVN3029: Length of a table of textures

Error. Lowering.

> '{0}' is a table as long as the host makes it, and no target can say how long that is: pass the count in a uniform

The length of a table of textures.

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

## RVN4004: The target needs a library that is not here

Error. CodeGen.

> The {0} target needs {1}

What the target is generated with is not on this machine: nothing is wrong with the shader.

## RVN5001: Exported function reads a shader binding

Error. Library.

> {0} reads the shader binding '{1}', so it cannot be exported to a library: a binding belongs to the shader that declares it and is not linked into a consumer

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

Two references are the same library.

## RVN5006: Permutation key is baked into the library

Warning. Library.

> The permutation key '{0}' was read while building this library, so the value it had is baked into the exported bodies and a consumer cannot vary it

A permutation key was read while building the library, so its value is baked into the exported bodies; the symptom otherwise is a consumer's define that appears to be ignored.

## RVN5007: Exported function uses a stream

Error. Library.

> {0} uses the stream '{1}', so it cannot be exported to a library: a stream's location belongs to the shader that declares it, and matching streams across libraries by name is not implemented

A body being exported touches a `stream`, whose location is the consuming shader's stream list: linking it would mean matching two shaders' streams by name.

## RVN5008: Exported function uses group-shared storage

Error. Library.

> {0} uses the group-shared variable '{1}', so it cannot be exported to a library: workgroup storage belongs to the dispatch that declares it

A body being exported touches `groupshared` storage, which belongs to the consuming dispatch's workgroups.

## RVN5009: Exported function needs a buffer as a parameter

Error. Library.

> {0} has the buffer '{1}' as a parameter, so it cannot be exported to a library: it is compiled for each buffer that it is given, as no target passes one to a function

An exported function that needs a parameter to be a buffer.

## RVN5010: Inherited binding is not in the library

Error. Link.

> '{0}' inherits the {3} '{1}' from '{2}', which is in a library, and a library carries none. Compile the library's source with this shader ('--source'), or do not derive from '{2}'

A shader derived from a library's shader that declares bindings, streams or group-shared storage.

## RVN5011: Library is damaged

Error. Link.

> The library '{0}' is damaged: {1}

A library whose declarations cannot be so: a type in itself, or its own base. What is wrong is cut, so that the rest can be said.

## RVN5012: Type is declared by two libraries

Error. Link.

> '{0}' is declared by the library '{1}' and otherwise by the library '{2}'; reference one of them

Two libraries declare a type of one name and the two differ: which one a shader means cannot be told, and neither library's code fits the other's type. The same type in both, from a source they share, is one.

## RVN5013: Library's function is missing

Error. Link.

> '{0}' is called by '{2}' of the library '{1}', and is in none of the references; reference the library that has it, as '{1}' was built against it

A library's code calls a function that is in none of the references: the library it was built against is missing, or is another version.

## RVN5014: Generic is not exported

Warning. Library.

> '{0}' is generic: the library has its declaration, and its code only for the types this library uses it with

A generic is lowered per instantiation, and a consumer cannot make one.

## RVN5015: Library has no code for the call

Error. Link.

> '{0}' is declared by the library '{1}', which has no code for it: of a generic there is only what the library itself uses. Compile the library's source with this ('--source')

A call of a library's member that the library has no body for: an instantiation of a generic that it does not use itself.

## RVN5016: Library is out of date

Error. Link.

> The library '{0}' was built against another version of the library '{1}'; build '{0}' again

A library was built against one version of a reference, and another is given: its code has the first one's fields and functions.

## RVN5017: Compose slot is filled in the library

Warning. Library.

> The compose slot '{0}' was filled with '{1}' while building this library, and a consumer cannot fill it with another shader

A compose slot is filled while building the library, as a permutation key is read.

## RVN5018: Set when the library was built

Error. Link.

> '{0}' was '{1}' when the library '{2}' was built, and '{3}' cannot replace it there. Compile the library's source with this ('--source'), or build the library with it

A key or a slot is given a value that a library was built without.

## RVN5019: Type cannot be exported

Error. Library.

> The type '{0}' cannot be written to a library

A type there is no form for in the file.

## RVN5020: Library does not call the override

Error. Link.

> '{0}' overrides '{1}', which '{2}' of the library '{3}' calls, and goes on calling. Compile the library's source with this ('--source')

A library's code is compiled, so it calls its own method where source would call the one that overrides it.

## RVN5021: Function nests too deeply for a library

Error. Library.

> '{0}' cannot be exported to a library: its statements nest deeper than one can be read back. Write a 'switch' for a long chain of 'else if', or move the inner statements into a function

A function that a library cannot hold.

## RVN5022: Type nests too deeply for a library

Error. Library.

> '{0}' cannot be exported to a library: a type in its declaration nests deeper than one can be read back. Give the inner part of it a struct of its own

A type of a declaration that a library cannot hold.
