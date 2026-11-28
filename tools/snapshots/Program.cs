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
// Usage: Snapshots <root> <output dir> [--mutants=<file>,...] <file or directory relative to root>...

using System.Security.Cryptography;
using System.Text;
using Vixen.Core.Syntax;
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

foreach (var input in args.Skip(2)) {
    if (input.StartsWith("--mutants=", StringComparison.Ordinal)) {
        mutated.AddRange(input["--mutants=".Length..].Split(',', StringSplitOptions.RemoveEmptyEntries));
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

Console.WriteLine($"wrote {files.Count} snapshots and {mutated.Count} sets of mutants to {Path.GetRelativePath(root, output)}");
return 0;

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
