using System;
using System.Collections.Generic;
using System.Text;

namespace Fili.PlaySphere.Stores;

/// <summary>A node in Valve's KeyValues ("VDF") text format.</summary>
public sealed class VdfNode
{
    public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, VdfNode> Children { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string? GetValue(string key) => Values.TryGetValue(key, out var v) ? v : null;
    public VdfNode? GetChild(string key) => Children.TryGetValue(key, out var c) ? c : null;
}

/// <summary>
/// Minimal parser for Steam's KeyValues text files (libraryfolders.vdf,
/// appmanifest_*.acf, loginusers.vdf). Tolerant of comments and unquoted tokens.
/// </summary>
public static class VdfParser
{
    public static VdfNode Parse(string text)
    {
        var position = 0;
        var root = new VdfNode();
        ParseInto(root, text, ref position);
        return root;
    }

    private static void ParseInto(VdfNode node, string text, ref int position)
    {
        while (true)
        {
            var key = NextToken(text, ref position);
            if (key == null || key == "}")
                return;

            var next = NextToken(text, ref position);
            if (next == null)
                return;

            if (next == "{")
            {
                var child = new VdfNode();
                ParseInto(child, text, ref position);
                node.Children[key] = child;
            }
            else
            {
                node.Values[key] = next;
            }
        }
    }

    private static string? NextToken(string text, ref int position)
    {
        while (position < text.Length)
        {
            var c = text[position];

            if (char.IsWhiteSpace(c))
            {
                position++;
                continue;
            }

            // line comments
            if (c == '/' && position + 1 < text.Length && text[position + 1] == '/')
            {
                while (position < text.Length && text[position] != '\n')
                    position++;
                continue;
            }

            if (c is '{' or '}')
            {
                position++;
                return c.ToString();
            }

            if (c == '"')
            {
                position++;
                var builder = new StringBuilder();
                while (position < text.Length && text[position] != '"')
                {
                    if (text[position] == '\\' && position + 1 < text.Length)
                    {
                        position++;
                        builder.Append(text[position] switch
                        {
                            'n' => '\n',
                            't' => '\t',
                            '\\' => '\\',
                            '"' => '"',
                            var other => other
                        });
                    }
                    else
                    {
                        builder.Append(text[position]);
                    }
                    position++;
                }
                position++; // closing quote
                return builder.ToString();
            }

            // unquoted token
            var start = position;
            while (position < text.Length && !char.IsWhiteSpace(text[position]) &&
                   text[position] is not ('{' or '}' or '"'))
                position++;
            return text[start..position];
        }
        return null;
    }
}
