# Contributing to Raven

## The layout

| Where | What |
|---|---|
| `package.sb` | the manifest: the two executables, `raven` and `sable-raven` |
| `sable-toolchain` | the toolchain version this repository is built with |
| `src/<Module>/` | one directory per module, named after it; [ARCHITECTURE.md](ARCHITECTURE.md) has a table of them and the order they import each other in |
| `src/bin/raven.sb` | the executable's `main` |
| `docs/` | what a user reads after the README: the language, the command line, the targets, libraries, the diagnostics |
| `Library/` | the shader library, and the reflection (`.reflect.json`) of the shaders that publish theirs |
| `tests/<Module>/` | the tests of that module, and the `…TestSupport.sb` they share |
| `tests/fixtures/` | shaders with their expected tree, IR, GLSL and SPIR-V |
| `tests/cases/` | small inputs, most of them broken on purpose |
| `tests/snapshots/` | what the compiler makes of the library, the fixtures and the cases: read [AGENTS.md](AGENTS.md) before writing them |
| `tests/library-variants.txt` | the variants the whole library is compiled in |
| `tools/library-build/` | builds the whole library with a `raven`, compares two builds, and times two compilers |
| `tools/spelling/` | finds what is not in US spelling, and respells it |

The way from source to output:

`Raven.Parsing` → `Raven.Binding` → `Raven.Lowering` → `Raven.IR` →
`Raven.CodeGen.Glsl`, `Raven.CodeGen.Spirv`, `Raven.CodeGen.Wgsl` → `Raven.Transpile` (`essl` and
`metal`, from the SPIR-V)

## What to install

The [Sable toolchain](https://github.com/Rikarin/Sable), at the version in
`sable-toolchain`. That is enough to build Raven and run most of the tests.

The rest of the tests skip, with the reason, until they find:

- **`spirv-val`, `spirv-dis` and a GLSL compiler** (`glslc` or
  `glslangValidator`) on the `PATH`. On macOS:

  ```bash
  brew install spirv-tools shaderc
  ```

  On Debian or Ubuntu:

  ```bash
  sudo apt-get install spirv-tools glslang-tools
  ```

- **SPIRV-Cross's C library**, for the `essl` and `metal` targets. Name the file in
  `RAVEN_SPIRV_CROSS`. The snapshots were written with version 2.23.0 of
  Silk.NET's build, and another version may write other GLSL;
  [ci.yml](.github/workflows/ci.yml) has its address and its SHA-256.
- **Metal**, for the tests that compile the `metal` target's output and run it on the GPU: macOS 15
  or later, with nothing to install. Xcode's Metal toolchain is not needed, as it is Metal's
  run-time compiler that is asked.

`RAVEN_REQUIRE_SPIRV_CROSS=1` and `RAVEN_REQUIRE_METAL=1` make a test that would skip for want of
either fail instead, as CI does on macOS.

## The commands

```bash
sable check
```

```bash
sable test --affected origin/master
```

```bash
sable test --doc --affected origin/master
```

```bash
sable fmt
```

```bash
sable test --coverage
```

```bash
sable build --release
```

`--affected origin/master` runs only the tests a change since master can
reach, and `--list` says which and why. `sable test <name>` runs the tests
whose name contains it. CI runs every test and doc example, and a release
build, on Linux, macOS and Windows, for every pull request and every push to
master.

## Fixing a bug

1. Write a test that shows it, with the issue's number in its comment.
2. Fix it where the cause is. A wrong value on every target is usually the
   binder or the lowerer; on one target only, that backend.
3. Run the tests with SPIRV-Cross and the validators installed.
4. If a snapshot differs, read the difference. It is either a mistake or part
   of the change, and then the commit message says so.
5. If a user would notice, change the page of `docs/` that says it; if it changes a choice that
   ARCHITECTURE.md describes, change that too.

## Adding a diagnostic

1. Add its descriptor to the enum of its phase in `src/Raven.Diagnostics/`,
   with the next free code of the range and a doc comment that says when it
   is reported.
2. Report it at the narrowest place in the source that explains it.
3. Test that it is reported, and that the nearest correct program is not.

## Adding a module

1. Make `src/<Module>/`, and start each file with its SPDX lines and
   `module <Module>`. `package.sb` does not list modules.
2. Import only modules that come before it in ARCHITECTURE.md's order, and add it
   to the drawing and the table there.
3. Put its tests in `tests/<Module>/`.

## Before opening a pull request

- `sable fmt --check` and `sable check` pass, and so do
  `sable test --affected origin/master` and
  `sable test --doc --affected origin/master`.
- `python3 -I -X utf8 tools/spelling/us.py --check` finds nothing: names,
  messages, comments and documents are in US spelling.
- Anything not run or not verified is said plainly in the description, the
  tests that were skipped among it.
- No `Co-Authored-By` lines.
