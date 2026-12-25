#!/usr/bin/env python3
# SPDX-FileCopyrightText: Copyright (c) Rikarin
# SPDX-License-Identifier: Apache-2.0
#
# Compiles the whole shader library (Library/) with a `raven` executable, the way Vixen's build
# compiles shaders (build/Build.Shaders.cs, CheckShaders): a shader's import closure is one
# compilation, given with `--source`, and `--shader` picks what is written. Three kinds of job:
#
#   whole/<target>     every Library/**/*.rvn as one compilation (LibraryCompileWorkTests'
#                      compilation, with LibraryTreeTests' compose bindings), for spirv, glsl,
#                      essl and metal (which need SPIRV-Cross's C library: the Sable raven finds
#                      it by RAVEN_SPIRV_CROSS or the system loader, the C# one beside itself),
#                      with --emit-effect --emit-reflection --emit-ir (and --emit-listing for spirv)
#   lib/<Package>      each package's closure as a .rvnlib (--emit-library)
#   fx/<Package>/<F>   each Library/<Package>/<F>.rvn, as CheckShaders compiles one: its package's
#                      import closure, --target spirv --shader <F> --emit-effect --emit-reflection
#
# Every job binds the compose slots as LibraryTreeTests does (a binding no slot takes is ignored);
# CheckShaders binds none, as the shaders it compiles have no slot, but Pipeline's do.
#
# Every job's exit status and both streams are kept in log/, so two compilers' trees can be compared
# whole (`--compare`), failures included. Run from the package's root, so the paths the
# diagnostics name are the same for both compilers.
#
#   tools/library-build/build-library.py <raven> <out>             build
#   tools/library-build/build-library.py --compare <out-a> <out-b> compare two builds byte for byte
#   tools/library-build/build-library.py --jobs <raven> <out>      print the command lines only
import os
import subprocess
import sys

LIBRARY = "Library"

# LibraryTreeTests' LibraryComposition.With(), the slots every compilation of the library binds.
COMPOSE = (
    ["surface=MetalRoughnessSurface", "shading=StandardShading"]
    + [f"{slot}=IdentitySurface" for slot in
       ["first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "under", "over"]]
    + ["distanceField=GlobalDistanceField", "irradiance=IrradianceFieldProbes",
       "surfaceCache=SurfaceCacheSource", "miss=SkyMissSource"]
)


def package_files():
    """Library/<directory>/*.rvn, as CheckShaders' glob (`*/*.rvn`) finds them, sorted."""
    found = []
    for directory in sorted(os.listdir(LIBRARY)):
        path = os.path.join(LIBRARY, directory)
        if os.path.isdir(path):
            found += [os.path.join(path, f) for f in sorted(os.listdir(path)) if f.endswith(".rvn")]
    return sorted(found)


def closure(package, files):
    """Every file of the packages `package` reaches by its import lines (CheckShaders' SourcesFor)."""
    declared, imports = {}, {}
    for file in files:
        directory = os.path.basename(os.path.dirname(file))
        with open(file, encoding="utf-8") as text:
            for line in text:
                line = line.strip()
                if line.startswith("package "):
                    declared[directory] = line[8:].strip()
                elif line.startswith("import "):
                    imports.setdefault(directory, set()).add(line[7:].strip())
    directories = {}
    for directory, name in sorted(declared.items()):
        directories.setdefault(name, directory)
    wanted, pending = set(), [package]
    while pending:
        current = pending.pop()
        if current in wanted:
            continue
        wanted.add(current)
        for name in imports.get(current, ()):
            if name in directories:
                pending.append(directories[name])
    return [f for f in files if os.path.basename(os.path.dirname(f)) in wanted]


def jobs(out):
    files = package_files()
    every = sorted(os.path.join(root, f) for root, _, names in os.walk(LIBRARY) for f in names if f.endswith(".rvn"))
    compose = [a for c in COMPOSE for a in ("--compose", c)]
    result = []
    for target in ["spirv", "glsl", "essl", "metal"]:
        sources = [a for f in every[1:] for a in ("--source", f)]
        extra = ["--emit-listing"] if target == "spirv" else []
        result.append((f"whole-{target}", ["compile", every[0], os.path.join(out, "whole", target), "--target", target,
                                           "--emit-effect", "--emit-reflection", "--emit-ir", *extra, "--no-color",
                                           *compose, *sources]))
    packages = sorted({os.path.basename(os.path.dirname(f)) for f in files})
    for package in packages:
        own = closure(package, files)
        sources = [a for f in own[1:] for a in ("--source", f)]
        result.append((f"lib-{package}", ["compile", own[0], os.path.join(out, "lib", package + ".rvnlib"),
                                          "--emit-library", "--no-color", *compose, *sources]))
    for file in files:
        package = os.path.basename(os.path.dirname(file))
        shader = os.path.splitext(os.path.basename(file))[0]
        sources = [a for f in closure(package, files) if f != file for a in ("--source", f)]
        result.append((f"fx-{package}-{shader}", ["compile", file, os.path.join(out, "fx", package, shader),
                                                  "--target", "spirv", "--shader", shader, "--emit-effect",
                                                  "--emit-reflection", "--no-color", *compose, *sources]))
    return result


def build(raven, out):
    log = os.path.join(out, "log")
    os.makedirs(log, exist_ok=True)
    failed, broken = 0, []
    every = jobs(out)
    for name, arguments in every:
        try:
            run = subprocess.run([raven, *arguments], capture_output=True)
        except OSError as error:
            sys.exit(f"'{raven}' could not start: {error}")
        # Below 0 is a signal. Some jobs are refused, which is their result.
        if run.returncode < 0 or run.returncode in (126, 127):
            broken.append(name)
        with open(os.path.join(log, name + ".status"), "w") as status:
            status.write(f"{run.returncode}\n")
        with open(os.path.join(log, name + ".stdout"), "wb") as stdout:
            stdout.write(run.stdout)
        # The output directory's own name is the one thing the two builds differ in.
        with open(os.path.join(log, name + ".stderr"), "wb") as stderr:
            stderr.write(run.stderr.replace(out.encode(), b"<out>"))
        failed += run.returncode != 0
    print(f"{len(every)} jobs, {failed} exited non-zero; statuses and streams in {log}")
    if broken:
        print("ended by a signal, or did not start: " + ", ".join(broken))
    if failed == len(every):
        print("no job succeeded")
    return 1 if broken or failed == len(every) else 0


def tree(root):
    found = {}
    for directory, _, names in os.walk(root):
        for name in names:
            path = os.path.join(directory, name)
            with open(path, "rb") as file:
                found[os.path.relpath(path, root)] = file.read()
    return found


def compare(a, b):
    left, right = tree(a), tree(b)
    differ = sorted(p for p in left.keys() & right.keys() if left[p] != right[p])
    only = sorted(left.keys() ^ right.keys())
    for path in differ:
        print(f"differs: {path}")
    for path in only:
        print(f"only in {a if path in left else b}: {path}")
    kinds = {}
    for path in left:
        kind = os.path.basename(path).split(".", 1)[-1] if "." in os.path.basename(path) else ""
        kinds[kind] = kinds.get(kind, 0) + 1
    print(f"{len(left)} files in {a}, {len(right)} in {b}: {len(differ)} differ, {len(only)} in one only")
    print("by kind: " + ", ".join(f"{k} {v}" for k, v in sorted(kinds.items())))
    return 1 if differ or only else 0


if __name__ == "__main__":
    if len(sys.argv) == 4 and sys.argv[1] == "--compare":
        sys.exit(compare(sys.argv[2], sys.argv[3]))
    if len(sys.argv) == 4 and sys.argv[1] == "--jobs":
        for name, arguments in jobs(sys.argv[3]):
            print(name, sys.argv[2], " ".join(arguments))
        sys.exit(0)
    if len(sys.argv) != 3:
        sys.exit(__doc__ or "usage: build-library.py <raven> <out> | --compare <a> <b> | --jobs <raven> <out>")
    sys.exit(build(sys.argv[1], sys.argv[2]))
