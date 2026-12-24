#!/bin/sh
# SPDX-FileCopyrightText: Copyright (c) Rikarin
# SPDX-License-Identifier: Apache-2.0
#
# Writes tests/snapshots/: the C# Raven's syntax tree and syntax diagnostics for every file of the
# corpus (Library/, tests/fixtures/ and tests/cases/), which SnapshotTests compares the Sable
# parser's with; and the hashes of the snapshots of mutants of two of them, which MutantTests
# does; and the C# lowerer's IR of the corpus and of variants of the whole library, which
# IrSnapshotTests does; and the GLSL and SPIR-V the C# backends generate from that IR, which
# CodeGenSnapshotTests does; and the reflection, the .rvnfx and .rvnlib artefacts the C# writers make and
# a consumer linked against .rvnlib references, which ReflectionSnapshotTests and LibrarySnapshotTests do; and what the C# essl target
# (SPIR-V through SPIRV-Cross to GLSL ES) makes of the same modules, which EsslSnapshotTests does. Needs dotnet and a checkout of Vixen (VIXEN, by default ~/Projects/Vixen); every build
# output goes to a temporary directory, none into either checkout. The trees are of the Vixen
# commit checked out there, which PORTING.md names.
#
#   tools/snapshots/make-snapshots.sh
set -eu

root=$(cd "$(dirname "$0")/../.." && pwd)
vixen=${VIXEN:-$HOME/Projects/Vixen}
artifacts=$(mktemp -d)
trap 'rm -rf "$artifacts"' EXIT

rm -rf "$root/tests/snapshots"
nice dotnet run --project "$root/tools/snapshots/Snapshots.csproj" --artifacts-path "$artifacts" \
    -p:VixenRoot="$vixen" -- "$root" "$root/tests/snapshots" \
    --mutants=Library/Example1.rvn,tests/fixtures/all_constructs.rvn --ir=tools/snapshots/library-variants.txt --artefacts --essl \
    Library tests/fixtures tests/cases
