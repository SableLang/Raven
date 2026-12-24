// SPDX-FileCopyrightText: Copyright (c) Rikarin
// SPDX-License-Identifier: Apache-2.0

// Writes the C# Raven's syntax tree and syntax diagnostics for each .rvn file it is given, in the
// form tests/Raven.Parsing/SnapshotTests.sb reads (Raven.Parsing's SyntaxSnapshot writes the same
// text from the Sable parser's tree):
//
//   a node        Kind                       (a list of two or more items: List)
//   a token       Kind "text"   or  Kind missing
//   its trivia    ~Kind "text"  before it (leading), ~>Kind "text" after it (trailing)
//   a diagnostic  !ID Severity start+length "message"
//
// one per line, children indented two spaces under their node. Offsets are UTF-8 bytes, as
// Sable.Syntax counts them (C# counts UTF-16 units). A list of one item is that item, and an empty
// list or an empty slot is nothing: Vixen.Core.Syntax stores them so, and cannot tell them apart.
//
// With --mutants=<file>,<file>..., it also writes <output dir>/mutants/<file>.mutants: for each
// line n (from 0) of each such file, the SHA-256 of the snapshot of the file with line n taken
// out ("drop n <hash>") and of the file cut after line n ("cut n <hash>"), a line ending with its
// '\n'. These are broken files by the hundred, too many to keep whole; a mismatch is found again by
// writing that mutant out and snapshotting it (MutantTests says which).
//
// With --ir=<variants file>, it also writes what the C# compiler lowers (tests/Raven.Lowering's
// IrSnapshotTests compares the Sable lowerer's with):
//
//   <output dir>/ir/<file>.ir     for each file of the corpus but the library's that binds with no
//                                 diagnostic, alone: IrPrinter's dump of the module, then each
//                                 lowering or verifier diagnostic, "!" and its ToString(), a line each
//   <output dir>/ir/Library.ir    the same of the whole library (the packages of LibraryTreeTests,
//                                 one compilation, each file named by its file name) in the first
//                                 variant of the variants file
//   <output dir>/ir/Library.hashes  for each variant, "<name> <SHA-256 of that text>"
//
// and what the C# backends generate from that IR (tests/Raven.CodeGen's CodeGenSnapshotTests
// compares the Sable backends' with):
//
//   <output dir>/codegen/<file>.glsl   for each such file of the corpus whose lowering and
//   <output dir>/codegen/<file>.spirv  verification reported no error: each unit the backend
//                                      generated, "== <name> <stage>" (and for SPIR-V the SHA-256
//                                      of its bytes) and then its code (the GLSL; the SPIR-V
//                                      listing), then each backend diagnostic, "!" and its
//                                      ToString(), a line each
//   <output dir>/codegen/Library.glsl, Library.spirv  the same of the library in the first variant
//   <output dir>/codegen/Library.hashes  for each variant and target, "<name> <target> <SHA-256 of
//                                      that text>"
//
// With --artefacts (and --ir), it also writes what the C# reflection and artefact writers make
// (tests/Raven.Artefacts' ReflectionSnapshotTests and LibrarySnapshotTests compare the Sable writers' with), in
// <output dir>/artefacts/:
//
//   <file>.effects     for each corpus file whose code it wrote, for each target (glsl, spirv) and
//                      each shader of the module: "== <shader> <target> <SHA-256 of the .rvnfx
//                      bytes>", then the .rvnfx's JSON header on a line (its reflection, the
//                      modules' offsets)
//   <file>.library     for each corpus file whose IR it wrote: the SHA-256 of the .rvnlib bytes of
//                      LibraryBuilder's library of it (named Test), each diagnostic ("!"), then
//                      the library's indented JSON (CompiledLibraryWriter.WriteJson)
//   Library.reflect    the library's reflection in the first variant: "== <shader>" and the
//                      reflection's JSON (the .rvnfx header's form) on a line, for each shader
//   Library.hashes     for each variant, "<name> reflect <SHA-256 of that text>" and, for each
//                      target, "<name> effects-<target> <SHA-256 of the effects text of the
//                      library for it>" (its sources the library's files, its permutation values
//                      the variant's)
//   Library.library    LibraryBuilder's library of the whole library in the first variant: the
//                      SHA-256 of its bytes and each diagnostic
//   Exported.rvnlib    the library of the exported packages (Core, Shading, Geometry) named
//                      Exported: the bytes themselves
//   Exported.json      the same, indented
//   Exported.hashes    for each exported file, "<name> <SHA-256 of the bytes of the library of the
//                      exported packages named for it>", as LibraryTreeTests builds them
//   Consumer.ir        tests/artefacts/Consumer.rvn lowered against those libraries, each written
//                      to a .rvnlib file and read back as a reference: the IR dump and diagnostics,
//                      as <file>.ir is
//   Consumer.glsl, Consumer.spirv  what the backends make of that module, as <file>.glsl is
//
// With --essl (and --ir), it also writes what the C# essl target (Vixen.Raven.Transpile: the SPIR-V
// backend's modules through SPIRV-Cross to GLSL ES 3.00) makes of the same modules
// (tests/Raven.Transpile's EsslSnapshotTests compares the Sable target's with), in <output dir>/essl/:
//
//   <file>.essl        for each corpus file whose code it wrote: each unit, "== <name> <stage>" and
//                      its GLSL ES, then each backend diagnostic, as <file>.glsl is
//   Library.essl       the same of the library in the first variant
//
// A variant is a line "<name> <key=value,...|-> <slot=shader,...|-|minimal>": the permutation
// values, and the compose bindings over LibraryComposition.With's defaults (or Minimal's).
//
// Usage: Snapshots <root> <output dir> [--mutants=<file>,...] [--ir=<file>] [--artefacts] [--essl] <file or directory relative to root>...

using System.Security.Cryptography;
using System.Text;
using Vixen.Core.Syntax;
using Vixen.Core.Syntax.Diagnostics;
using Vixen.Raven;
using Vixen.Raven.Artefacts;
using Vixen.Raven.Reflection;
using Vixen.Raven.CodeGen;
using Vixen.Raven.IR;
using Vixen.Raven.Lowering;
using Vixen.Raven.Syntax;
using SyntaxTree = Vixen.Raven.Syntax.SyntaxTree;

if (args.Length < 3) {
    Console.Error.WriteLine("usage: Snapshots <root> <output dir> <input>...");
    return 2;
}

var root = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
var files = new List<string>();
var mutated = new List<string>();
string? variantsFile = null;
var artefacts = false;
var essl = false;

foreach (var input in args.Skip(2)) {
    if (input.StartsWith("--mutants=", StringComparison.Ordinal)) {
        mutated.AddRange(input["--mutants=".Length..].Split(',', StringSplitOptions.RemoveEmptyEntries));
        continue;
    }

    if (input == "--essl") {
        essl = true;
        continue;
    }

    if (input == "--artefacts") {
        artefacts = true;
        continue;
    }

    if (input.StartsWith("--ir=", StringComparison.Ordinal)) {
        variantsFile = input["--ir=".Length..];
        continue;
    }

    var path = Path.Combine(root, input);
    if (Directory.Exists(path)) {
        files.AddRange(Directory.GetFiles(path, "*.rvn", SearchOption.AllDirectories));
    } else {
        files.Add(path);
    }
}

files.Sort(StringComparer.Ordinal);

foreach (var file in files) {
    var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
    var bytes = File.ReadAllBytes(file);
    var text = new UTF8Encoding(false, true).GetString(bytes);
    var tree = SyntaxTree.ParseText(text, path: relative);

    if (tree.GetRoot().ToFullString() != text) {
        Console.Error.WriteLine($"{relative}: the tree does not give back the text");
        return 1;
    }

    var target = Path.Combine(output, relative + ".tree");
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllText(target, Snapshot(tree, text), new UTF8Encoding(false));
}

foreach (var relative in mutated) {
    var text = new UTF8Encoding(false, true).GetString(File.ReadAllBytes(Path.Combine(root, relative)));
    var lines = Lines(text);
    var builder = new StringBuilder();

    for (var n = 0; n < lines.Count; n++) {
        var dropped = string.Concat(lines.Take(n)) + string.Concat(lines.Skip(n + 1));
        var cut = string.Concat(lines.Take(n + 1));
        builder.Append("drop ").Append(n).Append(' ').Append(Hash(dropped)).Append('\n');
        builder.Append("cut ").Append(n).Append(' ').Append(Hash(cut)).Append('\n');
    }

    var target = Path.Combine(output, "mutants", relative + ".mutants");
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllText(target, builder.ToString(), new UTF8Encoding(false));
}

var lowered = 0;
var generated = 0;
var artefactCount = 0;
var esslCount = 0;
if (essl) {
    // The essl backend is internal to Vixen.Raven.Transpile, which registers it from the CLI's entry
    // point; the tool does the same by reflection rather than by a friend assembly.
    var backend = Type.GetType("Vixen.Raven.Transpile.EsslBackend, Vixen.Raven.Transpile", throwOnError: true)!;
    backend.GetMethod("Register", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!
        .Invoke(null, null);
}

if (variantsFile is not null) {
    foreach (var file in files) {
        var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
        if (relative.StartsWith("Library/", StringComparison.Ordinal)) {
            continue;
        }

        var tree = SyntaxTree.ParseText(File.ReadAllText(file), path: relative);
        var compilation = Compilation.Create("Test", tree);
        if (compilation.GetDiagnostics().Count != 0) {
            continue;
        }

        var target = Path.Combine(output, "ir", relative + ".ir");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, Lowered(compilation), new UTF8Encoding(false));
        lowered++;

        var wroteCode = false;
        foreach (var (name, code) in Generated(compilation)) {
            var generatedTarget = Path.Combine(output, "codegen", relative + "." + name);
            Directory.CreateDirectory(Path.GetDirectoryName(generatedTarget)!);
            File.WriteAllText(generatedTarget, code, new UTF8Encoding(false));
            generated++;
            wroteCode = true;
        }

        if (essl && wroteCode) {
            foreach (var (_, code) in Generated(compilation, "essl")) {
                var esslTarget = Path.Combine(output, "essl", relative + ".essl");
                Directory.CreateDirectory(Path.GetDirectoryName(esslTarget)!);
                File.WriteAllText(esslTarget, code, new UTF8Encoding(false));
                esslCount++;
            }
        }

        if (artefacts) {
            var artefactTarget = Path.Combine(output, "artefacts", relative);
            Directory.CreateDirectory(Path.GetDirectoryName(artefactTarget)!);
            if (wroteCode) {
                File.WriteAllText(
                    artefactTarget + ".effects",
                    Effects(compilation, PermutationValues.Empty),
                    new UTF8Encoding(false)
                );
                artefactCount++;
            }

            File.WriteAllText(artefactTarget + ".library", Library(compilation, true), new UTF8Encoding(false));
            artefactCount++;
        }
    }

    var library = new[] {
            "Core", "Shading", "Geometry", "DistanceFields", "IrradianceFields", "PunctualShadows", "VirtualShadows",
            "ScreenProbes", "SurfaceCache", "Reflections", "Material", "Pipeline", "Ui", "PostFx", "Vfx", "Terrain", "Water"
        }
        .SelectMany(package => Directory.EnumerateFiles(Path.Combine(root, "Library", package), "*.rvn"))
        .OrderBy(static file => file, StringComparer.Ordinal)
        .Select(static file => SyntaxTree.ParseText(File.ReadAllText(file), path: Path.GetFileName(file)))
        .ToArray();

    var hashes = new StringBuilder();
    var generatedHashes = new StringBuilder();
    var artefactHashes = new StringBuilder();
    var first = true;
    var firstGenerated = true;
    Directory.CreateDirectory(Path.Combine(output, "ir"));
    foreach (var line in File.ReadAllLines(Path.Combine(root, variantsFile))) {
        if (line.Length == 0 || line.StartsWith('#')) {
            continue;
        }

        var parts = line.Split(' ');
        var permutations = parts[1] == "-" ? PermutationValues.Empty : PermutationValues.Parse(parts[1].Split(','));
        var compilation = Compilation.Create("Library", permutations, Composition(parts[2]), library);
        var diagnostics = compilation.GetDiagnostics();
        if (diagnostics.Count != 0) {
            Console.Error.WriteLine($"variant {parts[0]} does not bind:\n" + string.Join("\n", diagnostics));
            return 1;
        }

        var text = Lowered(compilation);
        if (first) {
            File.WriteAllText(Path.Combine(output, "ir", "Library.ir"), text, new UTF8Encoding(false));
            first = false;
        }

        hashes.Append(parts[0]).Append(' ')
            .Append(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))).Append('\n');
        lowered++;

        Directory.CreateDirectory(Path.Combine(output, "codegen"));
        foreach (var (name, code) in Generated(compilation)) {
            if (firstGenerated) {
                File.WriteAllText(Path.Combine(output, "codegen", "Library." + name), code, new UTF8Encoding(false));
            }

            generatedHashes.Append(parts[0]).Append(' ').Append(name).Append(' ')
                .Append(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(code)))).Append('\n');
            generated++;
        }

        if (essl && firstGenerated) {
            Directory.CreateDirectory(Path.Combine(output, "essl"));
            foreach (var (_, code) in Generated(compilation, "essl")) {
                File.WriteAllText(Path.Combine(output, "essl", "Library.essl"), code, new UTF8Encoding(false));
                esslCount++;
            }
        }

        if (artefacts) {
            Directory.CreateDirectory(Path.Combine(output, "artefacts"));
            var reflection = Reflected(compilation);
            if (firstGenerated) {
                File.WriteAllText(Path.Combine(output, "artefacts", "Library.reflect"), reflection, new UTF8Encoding(false));
                File.WriteAllText(
                    Path.Combine(output, "artefacts", "Library.library"),
                    Library(compilation, false),
                    new UTF8Encoding(false)
                );
                artefactCount += 2;
            }

            artefactHashes.Append(parts[0]).Append(" reflect ").Append(Sha(reflection)).Append('\n');
            foreach (var (target, effects) in EffectsByTarget(compilation, permutations)) {
                artefactHashes.Append(parts[0]).Append(" effects-").Append(target).Append(' ').Append(Sha(effects))
                    .Append('\n');
            }
        }

        firstGenerated = false;
    }

    if (artefacts) {
        File.WriteAllText(
            Path.Combine(output, "artefacts", "Library.hashes"),
            artefactHashes.ToString(),
            new UTF8Encoding(false)
        );
        artefactCount += 1 + Exported(root, output);
    }

    File.WriteAllText(Path.Combine(output, "ir", "Library.hashes"), hashes.ToString(), new UTF8Encoding(false));
    File.WriteAllText(
        Path.Combine(output, "codegen", "Library.hashes"),
        generatedHashes.ToString(),
        new UTF8Encoding(false)
    );
}

Console.WriteLine(
    $"wrote {files.Count} snapshots, {mutated.Count} sets of mutants, {lowered} lowerings, {generated} generations, {artefactCount} artefact files and {esslCount} essl files to {Path.GetRelativePath(root, output)}"
);
return 0;

// The dump of a compilation's lowered module, then what lowering and the verifier reported.
static string Lowered(Compilation compilation) {
    var bag = new DiagnosticBag();
    var module = Lowerer.Lower(compilation, bag);
    IrVerifier.Verify(module, bag);
    var builder = new StringBuilder(IrPrinter.Print(module));
    foreach (var diagnostic in bag.ToArray()) {
        builder.Append('!').Append(diagnostic).Append('\n');
    }

    return builder.ToString();
}

// What each backend generates from a compilation's lowered module, when lowering and the verifier
// reported no error: the target's name and its text. Each unit is "== <name> <stage>" (and the
// SHA-256 of a binary unit's bytes) and then its code; then what the backend reported.
static IEnumerable<(string Target, string Code)> Generated(Compilation compilation, params string[] targets) {
    var bag = new DiagnosticBag();
    var module = Lowerer.Lower(compilation, bag);
    IrVerifier.Verify(module, bag);
    if (bag.ToArray().Any(static d => d.Severity == DiagnosticSeverity.Error)) {
        yield break;
    }

    foreach (var target in targets.Length == 0 ? ["glsl", "spirv"] : targets) {
        var backendBag = new DiagnosticBag();
        var units = TargetBackends.Create(target)!.Generate(module, backendBag);
        var builder = new StringBuilder();
        foreach (var unit in units) {
            builder.Append("== ").Append(unit.Name).Append(' ').Append(unit.Stage);
            if (unit.Binary is { } binary) {
                builder.Append(' ').Append(Convert.ToHexStringLower(SHA256.HashData(binary)));
            }

            builder.Append('\n').Append(unit.Code);
            if (!unit.Code.EndsWith('\n')) {
                builder.Append('\n');
            }
        }

        foreach (var diagnostic in backendBag.ToArray()) {
            builder.Append('!').Append(diagnostic).Append('\n');
        }

        yield return (target, builder.ToString());
    }
}

// The hex SHA-256 of a text's UTF-8.
static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

// The reflection of each shader of a compilation's module: "== <shader>" and its JSON on a line.
static string Reflected(Compilation compilation) {
    var module = Lowerer.Lower(compilation, new DiagnosticBag());
    var builder = new StringBuilder();
    foreach (var shader in module.Shaders) {
        var reflection = ReflectionBuilder.Describe(shader, compilation.UsedPermutationKeys);
        builder.Append("== ").Append(shader.Name).Append('\n').Append(ReflectionJson(reflection)).Append('\n');
    }

    return builder.ToString();
}

// A reflection as the .rvnfx header writes it (CompiledEffectFormat.Json's options).
static string ReflectionJson(RavenReflection reflection) {
    var options = new System.Text.Json.JsonSerializerOptions {
        WriteIndented = false, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };
    return System.Text.Json.JsonSerializer.Serialize(reflection, options);
}

// The effects of a compilation, both targets.
static string Effects(Compilation compilation, PermutationValues permutations) =>
    string.Concat(EffectsByTarget(compilation, permutations).Select(static entry => entry.Text));

// For each target, the effects of every shader of a compilation's module, as the command line
// makes them (a unit is its shader's by its name, "<shader>.<stage>"): "== <shader> <target>
// <SHA-256 of the .rvnfx bytes>" and the .rvnfx's JSON header on a line.
static IEnumerable<(string Target, string Text)> EffectsByTarget(Compilation compilation, PermutationValues permutations) {
    var module = Lowerer.Lower(compilation, new DiagnosticBag());
    var sources = compilation.SyntaxTrees.Select(static tree => tree.Text?.ToString() ?? string.Empty).ToArray();
    foreach (var target in new[] { "glsl", "spirv" }) {
        var generated = TargetBackends.Create(target)!.Generate(module, new DiagnosticBag());
        var builder = new StringBuilder();
        foreach (var shader in module.Shaders) {
            var units = generated
                .Where(unit => unit.Name.StartsWith(shader.Name + ".", StringComparison.Ordinal))
                .ToArray();
            var effect = CompiledEffect.Create(
                shader.Name,
                target,
                units,
                ReflectionBuilder.Describe(shader, compilation.UsedPermutationKeys),
                permutations,
                sources
            );
            var bytes = CompiledEffectWriter.Write(effect);
            var headerLength = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(10));
            builder.Append("== ").Append(shader.Name).Append(' ').Append(target).Append(' ')
                .Append(Convert.ToHexStringLower(SHA256.HashData(bytes))).Append('\n')
                .Append(Encoding.UTF8.GetString(bytes, 14, headerLength)).Append('\n');
        }

        yield return (target, builder.ToString());
    }
}

// LibraryBuilder's library of a compilation: the SHA-256 of its .rvnlib bytes, each diagnostic,
// and (when asked) its indented JSON.
static string Library(Compilation compilation, bool withJson) {
    var bag = new DiagnosticBag();
    var lowered = Lowerer.LowerWithLinks(compilation, bag);
    var library = LibraryBuilder.Build(compilation, lowered, bag);
    var builder = new StringBuilder();
    builder.Append(Convert.ToHexStringLower(SHA256.HashData(CompiledLibraryWriter.Write(library)))).Append('\n');
    foreach (var diagnostic in bag.ToArray()) {
        builder.Append('!').Append(diagnostic).Append('\n');
    }

    if (withJson) {
        builder.Append(CompiledLibraryWriter.WriteJson(library)).Append('\n');
    }

    return builder.ToString();
}

// The libraries of the exported packages, and a consumer linked against them, as LibraryTreeTests
// builds them: Exported.rvnlib, Exported.json, Exported.hashes, Consumer.ir, Consumer.glsl and
// Consumer.spirv. Gives how many files it wrote.
static int Exported(string root, string output) {
    var files = new[] { "Core", "Shading", "Geometry" }
        .SelectMany(package => Directory.EnumerateFiles(Path.Combine(root, "Library", package), "*.rvn"))
        .OrderBy(static file => file, StringComparer.Ordinal)
        .ToArray();

    CompiledLibrary Build(string name) {
        var trees = files
            .Select(static f => SyntaxTree.ParseText(File.ReadAllText(f), path: Path.GetFileName(f)))
            .ToArray();
        var compilation = Compilation.Create(name, trees);
        if (compilation.GetDiagnostics().Count != 0) {
            throw new InvalidOperationException("the exported packages do not bind");
        }

        var bag = new DiagnosticBag();
        var lowered = Lowerer.LowerWithLinks(compilation, bag);
        var library = LibraryBuilder.Build(compilation, lowered, bag);
        if (bag.ToArray().Any(static d => d.Severity == DiagnosticSeverity.Error)) {
            throw new InvalidOperationException($"{name} does not export:\n" + string.Join("\n", bag.ToArray()));
        }

        return library;
    }

    var directory = Path.Combine(output, "artefacts");
    Directory.CreateDirectory(directory);
    var exported = Build("Exported");
    File.WriteAllBytes(Path.Combine(directory, "Exported.rvnlib"), CompiledLibraryWriter.Write(exported));
    File.WriteAllText(
        Path.Combine(directory, "Exported.json"),
        CompiledLibraryWriter.WriteJson(exported) + "\n",
        new UTF8Encoding(false)
    );

    var hashes = new StringBuilder();
    var temporary = Directory.CreateTempSubdirectory("raven-snapshots").FullName;
    var references = new List<RavenReference>();
    try {
        foreach (var file in files) {
            var name = Path.GetFileNameWithoutExtension(file);
            var library = Build(name);
            hashes.Append(name).Append(' ')
                .Append(Convert.ToHexStringLower(SHA256.HashData(CompiledLibraryWriter.Write(library)))).Append('\n');
            var path = Path.Combine(temporary, name + CompiledLibraryFormat.Extension);
            CompiledLibraryWriter.WriteFile(path, library);
            references.Add(RavenReference.FromFile(path));
        }
    } finally {
        Directory.Delete(temporary, true);
    }

    File.WriteAllText(Path.Combine(directory, "Exported.hashes"), hashes.ToString(), new UTF8Encoding(false));

    var consumer = SyntaxTree.ParseText(
        File.ReadAllText(Path.Combine(root, "tests", "artefacts", "Consumer.rvn")),
        path: "Consumer.rvn"
    );
    var linked = Compilation.Create("Consumer", references, [consumer]);
    var diagnostics = linked.GetDiagnostics();
    if (diagnostics.Count != 0) {
        throw new InvalidOperationException("the consumer does not bind:\n" + string.Join("\n", diagnostics));
    }

    File.WriteAllText(Path.Combine(directory, "Consumer.ir"), Lowered(linked), new UTF8Encoding(false));
    var count = 4;
    foreach (var (name, code) in Generated(linked)) {
        File.WriteAllText(Path.Combine(directory, "Consumer." + name), code, new UTF8Encoding(false));
        count++;
    }

    return count;
}

// The compose bindings of a variant: LibraryComposition.With's, these over them, or Minimal's.
static ComposeBindings Composition(string spec) {
    string[] chain = ["first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth"];
    List<KeyValuePair<string, string>> bindings = [new("surface", "MetalRoughnessSurface"), new("shading", "StandardShading")];
    foreach (var slot in chain) {
        bindings.Add(new(slot, "IdentitySurface"));
    }

    if (spec == "minimal") {
        return ComposeBindings.Create(bindings);
    }

    bindings.Add(new("under", "IdentitySurface"));
    bindings.Add(new("over", "IdentitySurface"));
    bindings.Add(new("distanceField", "GlobalDistanceField"));
    bindings.Add(new("irradiance", "IrradianceFieldProbes"));
    bindings.Add(new("surfaceCache", "SurfaceCacheSource"));
    bindings.Add(new("miss", "SkyMissSource"));
    if (spec != "-") {
        foreach (var binding in spec.Split(',')) {
            var at = binding.IndexOf('=');
            bindings.Add(new(binding[..at], binding[(at + 1)..]));
        }
    }

    return ComposeBindings.Create(bindings);
}

// The snapshot of a text's tree and diagnostics.
static string Snapshot(SyntaxTree tree, string text) {
    var builder = new StringBuilder();
    var offsets = Utf8Offsets(text);
    Dump(tree.GetRoot(), builder, 0, offsets);

    foreach (var diagnostic in tree.Diagnostics) {
        var span = diagnostic.Location.SourceSpan;
        var start = offsets[span.Start];
        var length = offsets[span.End] - start;
        builder.Append('!').Append(diagnostic.Id).Append(' ').Append(diagnostic.Severity)
            .Append(' ').Append(start).Append('+').Append(length)
            .Append(' ').Append(Quote(diagnostic.GetMessage())).Append('\n');
    }

    return builder.ToString();
}

// The hex SHA-256 of the UTF-8 of the snapshot of a text.
static string Hash(string text) {
    var tree = SyntaxTree.ParseText(text);
    if (tree.GetRoot().ToFullString() != text) {
        throw new InvalidOperationException("a mutant's tree does not give back its text");
    }

    return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Snapshot(tree, text))));
}

// The text's lines, each with its '\n'; the last without one if the text does not end with one.
static List<string> Lines(string text) {
    var lines = new List<string>();
    var start = 0;
    for (var i = 0; i < text.Length; i++) {
        if (text[i] == '\n') {
            lines.Add(text[start..(i + 1)]);
            start = i + 1;
        }
    }

    if (start < text.Length) {
        lines.Add(text[start..]);
    }

    return lines;
}

// The UTF-8 offset of every UTF-16 offset of the text, its end included.
static int[] Utf8Offsets(string text) {
    var offsets = new int[text.Length + 1];
    var at = 0;
    for (var i = 0; i < text.Length; i++) {
        offsets[i] = at;
        var c = text[i];
        if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) {
            offsets[i + 1] = at;
            at += 4;
            i++;
        } else {
            at += c < 0x80 ? 1 : c < 0x800 ? 2 : 3;
        }
    }

    offsets[text.Length] = at;
    return offsets;
}

static void Dump(SyntaxNode node, StringBuilder builder, int depth, int[] offsets) {
    if (node is SyntaxToken token) {
        foreach (var trivia in token.LeadingTrivia) {
            Indent(builder, depth).Append('~').Append((SyntaxKind)trivia.RawKind).Append(' ')
                .Append(Quote(trivia.Text)).Append('\n');
        }

        Indent(builder, depth).Append((SyntaxKind)token.RawKind);
        builder.Append(token.IsMissing ? " missing" : " " + Quote(token.Text)).Append('\n');

        foreach (var trivia in token.TrailingTrivia) {
            Indent(builder, depth).Append("~>").Append((SyntaxKind)trivia.RawKind).Append(' ')
                .Append(Quote(trivia.Text)).Append('\n');
        }

        return;
    }

    Indent(builder, depth).Append(node.IsList ? "List" : ((SyntaxKind)node.RawKind).ToString()).Append('\n');

    for (var i = 0; i < node.SlotCount; i++) {
        if (node.GetSlot(i) is { } child) {
            Dump(child, builder, depth + 1, offsets);
        }
    }
}

static StringBuilder Indent(StringBuilder builder, int depth) => builder.Append(' ', depth * 2);

// The text in double quotes: a backslash, a quote and the control characters escaped, the rest as
// it is.
static string Quote(string text) {
    var builder = new StringBuilder("\"");
    foreach (var c in text) {
        switch (c) {
            case '\\': builder.Append("\\\\"); break;
            case '"': builder.Append("\\\""); break;
            case '\n': builder.Append("\\n"); break;
            case '\r': builder.Append("\\r"); break;
            case '\t': builder.Append("\\t"); break;
            default:
                if (c < 0x20 || c == 0x7F) {
                    builder.Append("\\u{").Append(((int)c).ToString("X")).Append('}');
                } else {
                    builder.Append(c);
                }

                break;
        }
    }

    return builder.Append('"').ToString();
}
