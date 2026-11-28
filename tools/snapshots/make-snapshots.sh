#!/bin/sh
# SPDX-FileCopyrightText: Copyright (c) Rikarin
# SPDX-License-Identifier: Apache-2.0
#
# Writes tests/snapshots/: the C# Raven's syntax tree and syntax diagnostics for every file of the
# corpus (Library/, tests/fixtures/ and tests/cases/), which SnapshotTests compares the Sable
# parser's with; and the hashes of the snapshots of mutants of two of them, which MutantTests
# does. Needs dotnet and a checkout of Vixen (VIXEN, by default ~/Projects/Vixen); every build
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
    --mutants=Library/Example1.rvn,tests/fixtures/all_constructs.rvn Library tests/fixtures tests/cases
