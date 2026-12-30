# Libraries

Compile shared code once, and link other shaders against it without its source:

```sh
raven compile Math.rvn libs/Math.rvnlib --emit-library
raven compile Lit.rvn out --reference libs/Math.rvnlib
```

A `.rvnlib` holds the functions, structs and shaders of its inputs, checked, and serves every target. A
compilation takes from it only what it reaches.

## What a library can hold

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

## Rules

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
