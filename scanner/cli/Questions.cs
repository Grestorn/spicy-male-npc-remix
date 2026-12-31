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

    static string Try(Func<string> answer) { try { return answer(); } catch (Exception e) { return "! " + e.Message; } }
    static Skin Body(JsonElement triangles, List<int> numbers) { var all = triangles.EnumerateArray().Select(Points).ToList(); return new Skin(all, all.Select(_ => 0).ToList(), numbers); }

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
            // Lines of an item file: id, look, base and slots of each item, and the rules for tags.
            case "Records":
                var items = new ItemFiles();
                items.ReadRecords(Texts(q[1]));
                items.Resolve();
                return string.Join("|", items.Records.Select(r => string.Join(";", r.Id, r.Appearance, r.Base, r.Slots)));
            case "Overrides":
                var rules = new ItemFiles();
                rules.ReadOverrides(Texts(q[1]));
                return string.Join("|", rules.Overrides.Select(r => string.Join(";", r.Tag, r.Component, r.Action, r.Parts)));
            // Room, share inside in percent and gap of each version.
            case "BestFit": return Skin.Best(Points(q[1]).Select(f => new Skin.Fit { Room = f[0], Inside = f[1] / 100, Gap = f[2] }).ToList()).ToString();
            // Triangles of a shoe and of a leg.
            case "TuckRoom": return Tuck.Room(q[1].EnumerateArray().Select(Points).ToList(), q[2].EnumerateArray().Select(Points).ToList()).ToString("0");
            // The fields of the first part of a resource, in base 64.
            case "Fields": return Try(() => string.Join(",", new Resource(q[1].GetBytesFromBase64()).Export(0).Keys));
            // An archive: how many meshes and how many items it could have.
            case "Candidates": return Try(() => { var some = new GameArchive(q[1].GetString(), "x"); return some.MeshCandidates().Count + "," + some.EntityCandidates().Count; });
            // An archive and a path in it: whether everything it refers to can be copied.
            case "Copy":
                return Try(() => new Copier(null, new GameArchive(q[1].GetString(), "x"), new List<GameArchive>(), new List<GameArchive>()).Copy(q[2].GetString()) == q[2].GetString() ? "same" : "copied");
            // Triangles of a body, all in one part, and of cloth: how much of the part is covered.
            case "Covered": return Try(() => Body(q[1], null).Covered(q[2].EnumerateArray().Select(Points).ToList(), 1)[0].ToString());
            // The same, the part of the usual body this one stands for, the parts that are hidden, and points of cloth: whether any skin counts.
            case "Touches": return Body(q[1], new List<int> { q[2].GetInt32() }).Measure(Points(q[4]).ToList(), q[3].GetInt32()).Touches.ToString();
            // The detail levels of the parts of a body, and its C lines.
            case "Numbers": return string.Join(",", Finder.Numbers(Numbers(q[1]).Select(n => (int)n).ToList(), Texts(q[2])));
            // Triangles, and a place: how many are found there.
            case "Grid": return Try(() => new TriangleGrid(q[1].EnumerateArray().Select(Points), 0f).At(q[2].GetSingle(), q[3].GetSingle()).Count.ToString());
            case "Row": return Row.Of(Texts(q[1]));
            default: throw new Exception("unknown question: " + q[0]);
        }
    }
}
