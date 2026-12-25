#!/bin/sh
# SPDX-FileCopyrightText: Copyright (c) Rikarin
# SPDX-License-Identifier: Apache-2.0
#
# Has the C# Raven write what tests/snapshots/ is compared with, into target/snapshots/:
#
#   Library/, tests/  the syntax tree and syntax diagnostics of every file of the corpus (Library/,
#                     tests/fixtures/ and tests/cases/), for SnapshotTests
#   mutants/          the hashes of the snapshots of mutants of two of them, for MutantTests
#   ir/               the lowerer's IR of the corpus and of variants of the library (IrSnapshotTests)
#   codegen/          the GLSL and SPIR-V made from that IR (CodeGenSnapshotTests)
#   essl/             the same through SPIRV-Cross to GLSL ES (EsslSnapshotTests)
#   artefacts/        the reflection, the .rvnfx and the .rvnlib, and a consumer of the .rvnlib
#                     (ReflectionSnapshotTests, LibrarySnapshotTests)
#
# In tests/snapshots/ the first three are the C# compiler's but for the departures that PORTING.md
# names. The other four are RAVEN'S OWN by now: `sable test --bless` writes them, and what C# makes is
# only something to compare with.
#
#   tools/snapshots/make-snapshots.sh                write target/snapshots/ and change nothing else
#   tools/snapshots/make-snapshots.sh --replace      then put the first three in tests/snapshots/
#   tools/snapshots/make-snapshots.sh --replace-all  then put all of them there, over Raven's own
#
# Needs dotnet and a checkout of Vixen (VIXEN, by default ~/Projects/Vixen); every build output goes to
# a temporary directory, none into either checkout. The trees are of the Vixen commit checked out
# there, which PORTING.md names.
set -eu

case "${1:-}" in
    "") replaced="" ;;
    --replace) replaced="Library tests mutants" ;;
    --replace-all) replaced="Library tests mutants ir codegen essl artefacts" ;;
    *) echo "usage: make-snapshots.sh [--replace | --replace-all]" >&2; exit 2 ;;
esac

root=$(cd "$(dirname "$0")/../.." && pwd)
vixen=${VIXEN:-$HOME/Projects/Vixen}
command -v dotnet > /dev/null || { echo "make-snapshots.sh: dotnet is not installed" >&2; exit 1; }
[ -d "$vixen/Raven" ] || { echo "make-snapshots.sh: no checkout of Vixen at $vixen (set VIXEN)" >&2; exit 1; }

artifacts=$(mktemp -d)
trap 'rm -rf "$artifacts"' EXIT

nice dotnet run --project "$root/tools/snapshots/Snapshots.csproj" --artifacts-path "$artifacts/build" \
    -p:VixenRoot="$vixen" -- "$root" "$artifacts/snapshots" \
    --mutants=Library/Example1.rvn,tests/fixtures/all_constructs.rvn --ir=tools/snapshots/library-variants.txt --artefacts --essl \
    Library tests/fixtures tests/cases

# Only now that it has succeeded.
for part in $replaced; do
    [ -d "$artifacts/snapshots/$part" ] || { echo "make-snapshots.sh: $part was not written; nothing is replaced" >&2; exit 1; }
done

rm -rf "$root/target/snapshots"
mkdir -p "$root/target"
cp -R "$artifacts/snapshots" "$root/target/snapshots"
for part in $replaced; do
    rm -rf "${root:?}/tests/snapshots/$part"
    cp -R "$artifacts/snapshots/$part" "$root/tests/snapshots/$part"
done

echo "written to target/snapshots/; replaced in tests/snapshots/: ${replaced:-nothing}"
