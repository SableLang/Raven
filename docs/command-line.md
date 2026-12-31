# The command line

```sh
raven compile <input> <output> [options]
```

The input is a `.rvn` file. The output is a file when it has an extension, and then the shader must make exactly
one file. Otherwise it is a directory, which is created if it is missing, and so is a path that ends in a
separator or is a directory already, whatever its name.
A file that is called as another target's are, `a.spv` for GLSL, is refused.
The output `-` prints the text of the one stage there is.

```sh
# GLSL: out/Lambert.vert.glsl and out/Lambert.frag.glsl
raven compile Lambert.rvn out

# SPIR-V, with its readable listing, the reflection and the compiled effect
raven compile Lambert.rvn out --target spirv --emit-listing --emit-reflection --emit-effect

# A variant: a permutation key set, and a compose slot filled
raven compile Lit.rvn out -D UseDetail=true -C light=PointLight

# A shader that imports a package, from its source or from a compiled library
raven compile Lit.rvn out --source Math.rvn
raven compile Lit.rvn out --reference libs/Math.rvnlib
```

```sh
# Only the diagnostics, those of the target too
raven compile Lit.rvn --check --target essl
```

## Options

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
| `--check` | write nothing, and end with the status that compiling would; the output is then not needed |
| `-v`, `--verbose` | name every file as it is written |
| `--deny-warnings` | fail when there is a warning, with status 1, and write nothing |
| `--no-color` | never color the diagnostics (they are colored only on a terminal, and not with `NO_COLOR` set or `TERM=dumb`) |
| `-h`, `--help` | the help |

`-D`, `-C`, `-r`, `-s` and `--shader` may be given more than once (`-D A -D B=2`), and each takes
every value up to the next option (`-D A B=2`). So give them after the input and the output:
`raven compile lit.rvn out -D A B=2`.
Two different values for one key or slot are refused.

A key and a slot are named alone (`Count`), with their shader (`Lit.Count`), or with its package too
(`Vixen.Lit.Count`) where two shaders have one name. The longest that fits wins.

`raven --version` prints the version, and those of the formats it writes.

## The files it writes

| File | What it is |
|---|---|
| `<Shader>.<stage>.glsl` | a stage's source, for `glsl` and `essl`; the stage is `vert`, `frag` or `comp` |
| `<Shader>.<stage>.spv` | a stage's SPIR-V; `--emit-listing` adds the text of it, `.spvasm` |
| `<Shader>.<stage>.wgsl`, `<Shader>.<stage>.metal` | a stage's source for those targets |
| `<Shader>.reflect.json` | the reflection: bindings, offsets, vertex inputs, formats (`--emit-reflection`) |
| `<Shader>.rvnfx` | the compiled effect: every stage and the reflection in one file, for a runtime to load (`--emit-effect`) |
| `<name>.ir` | the IR dump, one for the compilation, named after the first input (`--emit-ir`) |
| `<name>.rvnlib` | a [library](libraries.md) (`--emit-library`) |

Beside an output that is a file, these take its name and not the shader's: `one.spv` has `one.spvasm`,
`one.reflect.json`, `one.rvnfx` and `one.ir`.

The names do not say the target: `glsl` and `essl` both write `<Shader>.<stage>.glsl`, and an effect is
`<Shader>.rvnfx` for every one. Give each target an output directory of its own.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | everything was written, or with `--check` nothing is wrong |
| 1 | the shader has errors, or warnings with `--deny-warnings`, or no input declares an entry point |
| 2 | the command line, an input, a reference or the output path is wrong, the standard output cannot be written, or SPIRV-Cross is missing where a target needs it |

What an `RVN` code means is in [Diagnostics](diagnostics.md).

## SPIRV-Cross

The `essl` and `metal` targets go through SPIRV-Cross's C library, which is loaded when one of them is used.
Raven looks for it in this order:

1. the file that the environment variable `RAVEN_SPIRV_CROSS` names, and then no other
2. `libspirv-cross-c-shared`, where the system's loader looks
3. the same in `/opt/homebrew/lib` and `/usr/local/lib`

The other targets need nothing installed.
