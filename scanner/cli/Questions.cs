// Single functions of the scanner, for the tests: one JSON array per line of the input, a function and its values, and one line for each answer.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using MaleNpcBodies;

static class Questions
{
    static string[] Texts(JsonElement list) { return list.EnumerateArray().Select(t => t.GetString()).ToArray(); }
    static float[] Numbers(JsonElement list) { return list.EnumerateArray().Select(n => n.GetSingle()).ToArray(); }
    static float[][] Points(JsonElement list) { return list.EnumerateArray().Select(Numbers).ToArray(); }

    public static string Answer(string line)
    {
        using JsonDocument document = JsonDocument.Parse(line);
        JsonElement[] q = document.RootElement.EnumerateArray().ToArray();
        switch (q[0].GetString())
        {
            case "CanDangle": return Finder.CanDangle(Texts(q[1])).ToString();
            case "Best": return Pants.Best(Numbers(q[1]), Numbers(q[2]), q[3].GetInt32()).ToString();
            case "Describe":
                Pants.Kind kind = Pants.Describe(q[1].GetString(), q[2].GetString());
                return string.Join("\t", kind.Id, kind.Label, kind.Name, kind.Bulge);
            case "Versions": return string.Join("\t", Pants.Versions(q[1].GetString()));
            // Points, and the triangles the middle line comes from.
            case "AreWorn": return Pants.AreWorn(Points(q[1]), Pants.MiddleLine(q[2].EnumerateArray().Select(Points))).ToString();
            case "IsOpen": return Pants.IsOpen(Points(q[1]), Pants.MiddleLine(q[2].EnumerateArray().Select(Points))).ToString();
            case "Fill": return Copier.Fill(q[1].GetString(), q[2].GetString()) ?? "";
            case "Chunks":
                return string.Join(",", Materials.Chunks(q[1].EnumerateArray().Select(l => new KeyValuePair<string, List<string>>(l[0].GetString(), Texts(l[1]).ToList())).ToList()));
            case "EntryOf": return Materials.EntryOf(q[1].GetString(), Texts(q[2]), out string name) + "|" + name;
            default: throw new Exception("unknown question: " + q[0]);
        }
    }
}
