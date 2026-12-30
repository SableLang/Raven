# Working on Raven: notes for coding agents

Raven is a shading language and its compiler, written in Sable.
[README.md](README.md) is what a user reads first, and `docs/` has the
language, the command line, the targets and the libraries;
[CONTRIBUTING.md](CONTRIBUTING.md) has the layout and the commands;
[ARCHITECTURE.md](ARCHITECTURE.md) has the modules, the design and the
snapshots. This file is what to hold to while changing things.

## Ground rules

- **Nothing but the toolchain.** No packages. SPIRV-Cross is the one outside
  library, for the `essl` and `metal` targets only, and it is opened at run time if it is
  there. The other targets need nothing installed.
- **Input never traps.** A shader, a `.rvnlib`, a `.rvnfx` or a command line
  can be anything: cut short, damaged, nested a thousand deep. The answer is
  a diagnostic or a thrown error, never a trap, which `try?` does not catch.
  Check a length, a count or an index before using it.
- **Refuse rather than guess.** What Raven cannot compile rightly gets a
  diagnostic at its place in the source, not output that is quietly wrong.
- **Every target gives the same value.** A change to what an expression means
  is made in the binder or the lowerer, where all targets get it. A change to
  one backend is checked against the other.
- **Diagnostic codes are stable.** A code is never reused or given another
  meaning; a new one takes the next free number of its range, in
  `src/Raven.Diagnostics/`: `RVN1xxx` syntax, `2xxx` semantic, `3xxx`
  lowering, `4xxx` backend, `5xxx` library.
- **Modules import only those before them.** ARCHITECTURE.md draws the order; a
  cycle is an error. A file's `module` line says which module it is in, and
  its directory has the same name.
- **A changed file format gets a new version**: `version` in
  `CompiledLibraryFormat.sb` for `.rvnlib`, in `CompiledEffectFormat.sb` for
  `.rvnfx`. A reader refuses the versions it does not know.
- **A gap in Sable is fixed in Sable.** Where a workaround has to stay for
  now, mark it `// GAP: <name>` where it is and describe it under "Sable gaps" in
  ARCHITECTURE.md.
- **One spelling for each thing.** Before adding API, look for what exists,
  here and in Sable.Syntax, and extend it.
- **US spelling,** in code and in text: names, messages, comments, documents,
  tests and file names (`initializer`, `color`, `artifact`, `behavior`,
  `center`). `python3 -I -X utf8 tools/spelling/us.py --check` lists what is
  not, and `--write` respells it. What stays (the shader library, the snapshots
  of it, and tests that name what is in it) is in its `EXCEPTIONS`, each with
  the reason; a new one is added there and nowhere else.
- **The README and `docs/` say what a user of the language can count on.** A
  change to that changes the page that has it too: `docs/language.md` most
  often. The README stays short: what Raven is, how to start, and where the
  rest is. Both are written for who writes shaders, not for who works on the
  compiler: ARCHITECTURE.md has the choices behind it.

## Snapshots

- `tests/snapshots/` is what the compiler made of the corpus when it was last
  blessed. **Do not bless to make a test pass**: a snapshot that differs is
  first explained.
- `sable test --bless Snapshot Golden MutantTests theCheckedInReflection
  everyDiagnosticIsInItsList` writes them, and
  `docs/diagnostics.md`, from the tree as it is. Without `--bless`, a library
  variant that differs is written under `target/` (`target/ir/`,
  `target/codegen/`, `target/artifacts/`, `target/essl/`) to compare with.
- A snapshot changes only when the output was meant to change. Read the whole
  difference first, and say in the commit message what changed and why.

## Building and testing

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
sable fmt --check
```

- Run from the repository root: tests find their data from there.
- While developing, a filter (`sable test <TestModule>`) is enough. Before a
  push, run what the change reaches with `--affected`; `--list` says what and
  why. CI runs everything.
- A changed file that `--affected` lists as unmapped (a snapshot, a fixture)
  reaches no test by itself: run the tests that read it by name.
- `sable check` prints warnings that were there before, so
  `--deny-warnings` fails. Add none.
- The toolchain is pinned in `sable-toolchain`. Raising it is a change of its
  own, and `.github/workflows/ci.yml` names the same version.
- **Look at what was skipped.** Without SPIRV-Cross the `essl` and `metal` tests skip,
  and without `spirv-val` or a GLSL compiler the validation tests do.
  A backend change is not tested until they have run.

## Tests

- `@test`, `expect`, `require`, `assertEqual`, cases with
  `@test(arguments:)`. One module per file, named after it, in
  `tests/<Module>/`.
- What a file shares is in that directory's `…TestSupport.sb`. Use its
  helpers rather than writing new ones.
- **A fixed bug gets a test** that fails without the fix, with the issue's
  number in its comment. It goes beside the tests of the part it is about, or
  in the rule suites: `LanguageRuleTests`, `OutputRuleTests`,
  `LibraryRuleTests`, `EsslRuleTests`.
- A test of generated code also runs it through the validator, not only
  through a comparison of text.
- **No test may depend on the clock, the network or scheduling.** Count work,
  not time.
- What a runner may lack is a `skip` with the reason, not a silent pass.

## Language and file habits

- Every `.sb` file under `src/` and `tests/` starts with the two SPDX lines.
- Every public type has a doc comment, with a ```` ```sable ```` example where
  one helps; `sable test --doc` runs them.
- A class too long for one file is split into extensions, `Class+Part.sb`.
- `T[]` only grows; `Sable.Collections.List` inserts and removes.
- `.rvn`, `.tree` and `.mutants` files are kept byte for byte. Do not let an
  editor change their line endings.

## Commits and issues

- No `Co-Authored-By` lines in commit messages or pull requests.
- `Fixes #N` only when every "Done when" item of the issue is truly met;
  otherwise `Part of #N`.
- An issue about wrong output gives the shader, the command, the real output,
  and the Raven commit and Sable version.
- A report or issue says what was not run or not verified, plainly.
