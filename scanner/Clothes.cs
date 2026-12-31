// Clothes for V from mods, for any part of the body: lists what is there, and copies what the user has chosen.
// It only reports facts, such as the slots, the colours and what is covered. What belongs together is decided by the menu.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MaleNpcBodies
{
    // What the user has chosen: pieces by their id, and pairs of ids: legs, and the shoes they are worn with.
    public class Chosen
    {
        // With the parts of the body, as bits, that the mod hides below the piece. They need not fit.
        public Dictionary<string, int> Pieces = new Dictionary<string, int>();
        public List<string[]> Pairs = new List<string[]>();

        public static Chosen From(IEnumerable<string> pieces, IEnumerable<string> pairs)
        {
            var chosen = new Chosen();
            foreach (string[] piece in pieces.Select(p => p.Split(':'))) { int hidden = 0; if (piece.Length > 1) int.TryParse(piece[1], out hidden); chosen.Pieces[piece[0]] = hidden; }
            chosen.Pairs = pairs.Select(p => p.Split('+')).Where(p => p.Length == 2).ToList();
            return chosen;
        }
    }

    // The compiled part of an entity: what an item consists of.
    public static class Compiled
    {
        public class Component { public string Type = "", Name = "", Mesh = "", Appearance = ""; public ulong Mask = ulong.MaxValue; }

        public static List<Component> Components(byte[] data)
        {
            var found = new List<Component>();
            if (data.Length < 36 || BitConverter.ToUInt16(data, 2) != 7) return found;
            // Everything is counted from here, after a list of numbers.
            int start = 36 + 8 * BitConverter.ToUInt16(data, 34);
            Func<int, int> header = at => BitConverter.ToInt32(data, at);
            Func<int, int, int, List<string>> texts = (from, to, bits) => Enumerable.Range(0, (to - from) / 4).Select(i =>
            {
                uint place = BitConverter.ToUInt32(data, start + from + 4 * i);
                return Encoding.GetEncoding(28591).GetString(data, start + (int)(place & ((1u << bits) - 1)), (int)(place >> bits & 0xFF)).TrimEnd('\0');
            }).ToList();
            List<string> files = texts(header(8), header(12), 23), names = texts(header(16), header(20), 24);
            for (int at = header(24); at < header(28); at += 8)
            {
                var component = new Component { Type = names[header(start + at)] };
                int body = start + header(start + at + 4);
                for (int i = 0; i < BitConverter.ToUInt16(data, body); i++)
                {
                    int field = body + 2 + 8 * i, value = body + header(field + 4);
                    switch (names[BitConverter.ToUInt16(data, field)] + ":" + names[BitConverter.ToUInt16(data, field + 2)])
                    {
                        case "name:CName": component.Name = names[BitConverter.ToUInt16(data, value)]; break;
                        case "meshAppearance:CName": component.Appearance = names[BitConverter.ToUInt16(data, value)]; break;
                        case "mesh:raRef:CMesh": component.Mesh = files[BitConverter.ToUInt16(data, value)]; break;
                        case "chunkMask:Uint64": component.Mask = BitConverter.ToUInt64(data, value); break;
                    }
                }
                if (component.Mesh != "") found.Add(component);
            }
            return found;
        }
    }

    // The files beside an archive that describe its items, as far as they are needed here.
    public class ItemFiles
    {
        public class Record { public string Id, Appearance = "", Base = "", Slots = ""; }
        // When something with this tag is worn, these parts of another component are hidden or shown.
        public class Override { public string Tag, Component, Action, Parts; }

        public readonly List<Record> Records = new List<Record>();
        public readonly List<Override> Overrides = new List<Override>();

        public static ItemFiles Beside(string archive)
        {
            var files = new ItemFiles();
            string folder = Path.GetDirectoryName(archive), mod = Path.GetFullPath(Path.Combine(folder, "..\\..\\.."));
            // The files of a mod in a folder of its own. In the game's folder nobody can tell whose they are.
            if (!folder.EndsWith("\\archive\\pc\\mod", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(mod, "bin\\x64\\Cyberpunk2077.exe"))) return files;
            string tweaks = Path.Combine(mod, "r6\\tweaks");
            if (Directory.Exists(tweaks))
                foreach (string file in Directory.EnumerateFiles(tweaks, "*.yaml", SearchOption.AllDirectories).Take(200).Where(IsSmall)) files.ReadRecords(File.ReadAllLines(file));
            foreach (string file in Directory.EnumerateFiles(folder, "*.xl").Where(IsSmall)) files.ReadOverrides(File.ReadAllLines(file));
            files.Resolve();
            return files;
        }
        static bool IsSmall(string file) { return new FileInfo(file).Length < 2000000; }

        // ReadRecords for each file, then Resolve once.
        public void ReadRecords(string[] lines)
        {
            Record record = null;
            foreach (string line in lines.Select(l => Regex.Replace(l, @"(^|\s)#.*$", "")))
            {
                Match match = Regex.Match(line, @"^(Items\.[^\s:]+):");
                if (match.Success) { Records.Add(record = new Record { Id = match.Groups[1].Value.Substring(6) }); continue; }
                if (line.Length > 0 && !char.IsWhiteSpace(line[0])) record = null;
                if (record == null) continue;
                match = Regex.Match(line, @"^\s+(appearanceName|\$base):\s*[""']?([^\s""']+)");
                if (match.Success && match.Groups[1].Value == "$base") record.Base = match.Groups[2].Value;
                else if (match.Success) record.Appearance = Plain(match.Groups[2].Value);
                foreach (Match slot in Regex.Matches(line, @"OutfitSlots\.(\w+)")) record.Slots += (record.Slots == "" ? "" : ",") + slot.Groups[1].Value;
            }
        }

        // One colour is often built on another one of the same mod. Damaged files can go round in circles.
        public void Resolve()
        {
            var byId = new Dictionary<string, Record>();
            foreach (Record one in Records) byId.TryAdd("Items." + one.Id, one);
            foreach (Record one in Records)
            {
                var seen = new HashSet<Record> { one };
                for (Record above; byId.TryGetValue(one.Base, out above) && seen.Add(above);)
                { if (one.Slots == "") one.Slots = above.Slots; if (one.Appearance == "") one.Appearance = above.Appearance; one.Base = above.Base; }
            }
        }

        // "shirt_!${colour}", "shirt_&male" and "shirt_" are the same item.
        public static string Plain(string appearance) { return appearance.Split('!', '&')[0].TrimEnd('_').ToLowerInvariant(); }

        public void ReadOverrides(string[] lines)
        {
            // The names above the current line, by how far they are indented.
            var above = new List<KeyValuePair<int, string>>();
            foreach (string line in lines.Select(l => Regex.Replace(l, @"(^|\s)#.*$", "")))
            {
                Match match = Regex.Match(line, @"^(\s*)([^\s:{\[]+):\s*(.*?)\s*$");
                if (!match.Success) continue;
                int indent = match.Groups[1].Length;
                above.RemoveAll(a => a.Key >= indent);
                above.Add(new KeyValuePair<int, string>(indent, match.Groups[2].Value));
                var path = above.Select(a => a.Value).ToList();
                if (path.Count < 4 || path[0] != "overrides" || path[1] != "tags") continue;
                string text = path.Count == 4 ? match.Groups[3].Value : path[4] + ": " + match.Groups[3].Value;
                foreach (Match action in Regex.Matches(text, @"\b(hide|show|set):\s*\[?([\d,\s]+)"))
                    Overrides.Add(new Override { Tag = path[2], Component = path[3], Action = action.Groups[1].Value, Parts = Regex.Replace(action.Groups[2].Value, @"\s", "").Trim(',') });
            }
        }
    }

    // The skin of a whole body, to measure clothes on it.
    public class Skin
    {
        const int Count = 40000;
        const float Cell = 0.02f, Near = 0.04f;
        readonly float[][] points = new float[Count][], normals = new float[Count][];
        readonly int[] parts = new int[Count];
        readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();

        // numbers: which part of the usual body each part of this one stands for. Null if it has the same parts.
        public Skin(StoredFile body, List<int> numbers = null) : this(body, new List<int>(), numbers) { }
        Skin(StoredFile body, List<int> pieces, List<int> numbers) : this(Groin.Triangles(body, pieces), pieces, numbers) { }

        // pieces: the part each triangle belongs to.
        public Skin(List<float[][]> all, List<int> pieces, List<int> numbers)
        {
            var across = all.Select(Across).ToArray();
            // Some meshes list their corners the other way round. Seen from the middle of a leg, the skin faces outwards.
            double outwards = 0;
            foreach (int side in new[] { -1, 1 })
            {
                var leg = Enumerable.Range(0, all.Count).Where(i => all[i][0][0] * side > 0 && Math.Abs(all[i][0][0]) < 0.3f && all[i][0][2] > 0.3f && all[i][0][2] < 0.7f).ToList();
                if (leg.Count == 0) continue;
                float x = leg.Average(i => all[i][0][0]), y = leg.Average(i => all[i][0][1]);
                outwards += leg.Sum(i => (double)((all[i][0][0] - x) * across[i][0] + (all[i][0][1] - y) * across[i][1]));
            }
            float sign = outwards < 0 ? -1 : 1;
            int n = 0;
            foreach (var at in Spread(all, across, Count))
            {
                float length = Length(across[at.Key]);
                points[n] = at.Value;
                normals[n] = across[at.Key].Select(v => length > 0 ? sign * v / length : 0).ToArray();
                parts[n] = numbers == null ? pieces[at.Key] : numbers[pieces[at.Key]];
                long key = Key(at.Value, Cell);
                List<int> cell;
                if (!cells.TryGetValue(key, out cell)) cells[key] = cell = new List<int>();
                cell.Add(n++);
            }
        }

        static float[] Across(float[][] t)
        {
            float ax = t[1][0] - t[0][0], ay = t[1][1] - t[0][1], az = t[1][2] - t[0][2], bx = t[2][0] - t[0][0], by = t[2][1] - t[0][1], bz = t[2][2] - t[0][2];
            return new[] { ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx };
        }
        static float Length(float[] v) { return (float)Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]); }
        static long Key(int x, int y, int z) { return ((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(z + 100000); }
        static int Step(float at, float cell) { return (int)Math.Floor(at / cell); }
        static long Key(float[] p, float cell) { return Key(Step(p[0], cell), Step(p[1], cell), Step(p[2], cell)); }

        // Points spread evenly over triangles, always the same ones, so that a new scan gives the same result.
        static IEnumerable<KeyValuePair<int, float[]>> Spread(List<float[][]> all, float[][] across, int count)
        {
            var sums = new double[all.Count];
            double sum = 0;
            for (int i = 0; i < all.Count; i++) sums[i] = sum += Length(across[i]);
            var random = new Random(1);
            for (int n = 0; n < count; n++)
            {
                int i = Array.BinarySearch(sums, random.NextDouble() * sum);
                if (i < 0) i = Math.Min(~i, all.Count - 1);
                float a = (float)random.NextDouble(), b = (float)random.NextDouble();
                if (a + b > 1) { a = 1 - a; b = 1 - b; }
                var t = all[i];
                yield return new KeyValuePair<int, float[]>(i, Enumerable.Range(0, 3).Select(k => t[0][k] + a * (t[1][k] - t[0][k]) + b * (t[2][k] - t[0][k])).ToArray());
            }
        }
        public static List<float[]> Sample(List<float[][]> cloth) { return cloth.Count == 0 ? new List<float[]>() : Spread(cloth, cloth.Select(Across).ToArray(), 4000).Select(p => p.Value).ToList(); }

        // How well a piece fits. Inside: the share of the cloth more than 2 mm inside the body. Room: a tenth of the cloth is closer
        // to the skin than this, Gap: half of it, in mm. Only cloth close to the skin counts, and none over hidden parts.
        public struct Fit { public float Inside, Room, Gap; public bool Touches; }

        public Fit Measure(List<float[]> cloth, int hidden)
        {
            var distances = new List<float>();
            foreach (float[] c in cloth)
            {
                float least = Near * Near;
                int best = -1, x = Step(c[0], Cell), y = Step(c[1], Cell), z = Step(c[2], Cell);
                for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) for (int k = -2; k <= 2; k++)
                {
                    List<int> cell;
                    if (!cells.TryGetValue(Key(x + i, y + j, z + k), out cell)) continue;
                    foreach (int n in cell)
                    {
                        float dx = points[n][0] - c[0], dy = points[n][1] - c[1], dz = points[n][2] - c[2], d = dx * dx + dy * dy + dz * dz;
                        if (d < least) { least = d; best = n; }
                    }
                }
                if (best < 0 || (hidden >> parts[best] & 1) != 0) continue;
                distances.Add(1000 * ((c[0] - points[best][0]) * normals[best][0] + (c[1] - points[best][1]) * normals[best][1] + (c[2] - points[best][2]) * normals[best][2]));
            }
            // It hangs free, or everything below it is hidden.
            if (distances.Count < cloth.Count / 100 + 1) return new Fit { Room = 40, Gap = 40 };
            distances.Sort();
            return new Fit { Inside = distances.Count(d => d < -2) / (float)distances.Count, Room = distances[distances.Count / 10], Gap = distances[distances.Count / 2], Touches = true };
        }

        // For each part of the body, how much of it is behind cloth, in percent. A look from the skin straight outwards.
        public int[] Covered(List<float[][]> cloth, int count)
        {
            const float cell = 0.03f, from = -0.02f, to = 0.1f;
            var grid = new Dictionary<long, List<float[][]>>();
            // No look goes further than this. A single triangle of a mod can be any size.
            int[] first = Enumerable.Range(0, 3).Select(a => Step(points.Min(p => p[a]) - to, cell) - 1).ToArray(), final = Enumerable.Range(0, 3).Select(a => Step(points.Max(p => p[a]) + to, cell) + 1).ToArray();
            long entries = 0;
            foreach (var t in cloth)
            {
                int[] low = Enumerable.Range(0, 3).Select(a => Math.Max(first[a], Step(t.Min(p => p[a]), cell))).ToArray(), high = Enumerable.Range(0, 3).Select(a => Math.Min(final[a], Step(t.Max(p => p[a]), cell))).ToArray();
                if (Enumerable.Range(0, 3).Any(a => low[a] > high[a])) continue;
                entries += (long)(high[0] - low[0] + 1) * (high[1] - low[1] + 1) * (high[2] - low[2] + 1);
                if (entries > TriangleGrid.Most) throw new Exception("its triangles are too large");
                for (int x = low[0]; x <= high[0]; x++)
                    for (int y = low[1]; y <= high[1]; y++)
                        for (int z = low[2]; z <= high[2]; z++)
                        {
                            List<float[][]> list;
                            if (!grid.TryGetValue(Key(x, y, z), out list)) grid[Key(x, y, z)] = list = new List<float[][]>();
                            list.Add(t);
                        }
            }
            var all = new int[count];
            var behind = new int[count];
            // Every fourth point is enough for a percentage.
            for (int n = 0; n < Count; n += 4)
            {
                if (parts[n] >= count) continue;
                all[parts[n]]++;
                float[] p = points[n], d = normals[n];
                long last = -1;
                bool isHit = false;
                for (float at = from; at <= to && !isHit; at += 0.005f)
                {
                    long key = Key(new[] { p[0] + at * d[0], p[1] + at * d[1], p[2] + at * d[2] }, cell);
                    List<float[][]> list;
                    if (key == last || !grid.TryGetValue(last = key, out list)) continue;
                    isHit = list.Any(t => Hits(p, d, t, from, to));
                }
                if (isHit) behind[parts[n]]++;
            }
            return Enumerable.Range(0, count).Select(i => all[i] == 0 ? 0 : 100 * behind[i] / all[i]).ToArray();
        }

        static bool Hits(float[] p, float[] d, float[][] t, float from, float to)
        {
            float ax = t[1][0] - t[0][0], ay = t[1][1] - t[0][1], az = t[1][2] - t[0][2], bx = t[2][0] - t[0][0], by = t[2][1] - t[0][1], bz = t[2][2] - t[0][2];
            float hx = d[1] * bz - d[2] * by, hy = d[2] * bx - d[0] * bz, hz = d[0] * by - d[1] * bx, volume = ax * hx + ay * hy + az * hz;
            if (Math.Abs(volume) < 1e-12f) return false;
            float sx = p[0] - t[0][0], sy = p[1] - t[0][1], sz = p[2] - t[0][2], u = (sx * hx + sy * hy + sz * hz) / volume;
            if (u < 0 || u > 1) return false;
            float qx = sy * az - sz * ay, qy = sz * ax - sx * az, qz = sx * ay - sy * ax, v = (d[0] * qx + d[1] * qy + d[2] * qz) / volume;
            if (v < 0 || u + v > 1) return false;
            float distance = (bx * qx + by * qy + bz * qz) / volume;
            return distance >= from && distance <= to;
        }

        // Of the versions with enough room to move the closest one, else the one with the most room.
        public static int Best(IList<Fit> fits)
        {
            float room = Rules.Current.Limit("clothes room"), inside = Rules.Current.Limit("clothes inside") / 100;
            var good = Enumerable.Range(0, fits.Count).Where(i => fits[i].Room >= room && fits[i].Inside < inside).ToList();
            return good.Count > 0 ? good.OrderBy(i => fits[i].Gap).First() : Enumerable.Range(0, fits.Count).OrderByDescending(i => fits[i].Room).First();
        }
    }

    // Legs that run down inside a shoe come through its shaft in places. On V the game hides them, on NPCs nothing does.
    public static class Tuck
    {
        const int Directions = 16;
        static int Direction(float x, float y) { return Math.Min(Directions - 1, (int)((Math.Atan2(y, x) + Math.PI) / (2 * Math.PI) * Directions)); }

        // The outline at a height, for one leg.
        static List<float[]> Slice(List<float[][]> cloth, int side, float z)
        {
            var found = new List<float[]>();
            foreach (var t in cloth)
            {
                if (t[0][0] * side <= 0) continue;
                for (int i = 0; i < 3; i++)
                {
                    float[] a = t[i], b = t[(i + 1) % 3];
                    if ((a[2] - z) * (b[2] - z) >= 0) continue;
                    float at = (z - a[2]) / (b[2] - a[2]);
                    found.Add(new[] { a[0] + at * (b[0] - a[0]), a[1] + at * (b[1] - a[1]) });
                }
            }
            return found;
        }

        static float[] Radius(List<float[]> outline, float x, float y)
        {
            var radius = new float[Directions];
            foreach (float[] p in outline)
            {
                int i = Direction(p[0] - x, p[1] - y);
                radius[i] = Math.Max(radius[i], (float)Math.Sqrt((p[0] - x) * (p[0] - x) + (p[1] - y) * (p[1] - y)));
            }
            return radius;
        }

        // How much wider the shoe is than the leg, in the middle of all heights and directions, in mm. Clearly below zero, the leg
        // is worn over the shoe. Minus infinity if they do not meet.
        public static float Room(List<float[][]> shoe, List<float[][]> leg)
        {
            var all = new List<float>();
            float top = shoe.Max(t => t.Max(p => p[2]));
            foreach (int side in new[] { -1, 1 })
                for (float z = 0.1f; z < top - 0.04f; z += 0.02f)
                {
                    List<float[]> outer = Slice(shoe, side, z), inner = Slice(leg, side, z);
                    if (outer.Count < 8 || inner.Count < 8) continue;
                    float x = outer.Average(p => p[0]), y = outer.Average(p => p[1]);
                    float[] a = Radius(outer, x, y), b = Radius(inner, x, y);
                    for (int i = 0; i < Directions; i++) if (a[i] > 0 && b[i] > 0) all.Add(1000 * (a[i] - b[i]));
                }
            if (all.Count < 2 * Directions) return float.NegativeInfinity;
            all.Sort();
            return all[all.Count / 2];
        }

        // The leg without what is inside the shoe, or the same file if there is nothing to leave out.
        public static StoredFile Into(StoredFile shoe, StoredFile leg, out float room)
        {
            List<float[][]> outside = Groin.Triangles(shoe);
            room = Room(outside, Groin.Triangles(leg));
            if (room < Rules.Current.Limit("legs over shoes")) return leg;
            float top = outside.Max(t => t.Max(p => p[2])), margin = Rules.Current.Limit("shoe edge");
            // The edge of the shaft is seldom level.
            const float upper = 0.12f;
            var middle = new float[2][];
            var edge = new float[2][];
            for (int side = 0; side < 2; side++)
            {
                var shaft = outside.SelectMany(t => t).Where(p => p[0] > 0 == (side == 1) && p[2] > top - upper).ToList();
                if (shaft.Count == 0) return leg;
                middle[side] = new[] { shaft.Average(p => p[0]), shaft.Average(p => p[1]) };
                edge[side] = Enumerable.Repeat(top - upper, Directions).ToArray();
                foreach (float[] p in shaft) { int i = Direction(p[0] - middle[side][0], p[1] - middle[side][1]); edge[side][i] = Math.Max(edge[side][i], p[2]); }
            }
            Func<float[], bool> isInside = p => { int side = p[0] > 0 ? 1 : 0; return p[2] < edge[side][Direction(p[0] - middle[side][0], p[1] - middle[side][1])] - margin; };

            var mesh = new Mesh(leg);
            int segment = Mesh.PointSegment(leg);
            byte[] data = (byte[])Oodle.Unpack(leg.Segments[segment].Data, leg.Segments[segment].Size).Clone();
            bool isChanged = false;
            foreach (var part in Groin.Corners(leg, mesh))
                for (int at = part.Start; at + 6 <= part.Start + 2 * part.Count; at += 6)
                {
                    if (!Enumerable.Range(0, 3).All(i => isInside(part.Chunk.Vertices[BitConverter.ToUInt16(data, at + 2 * i)]))) continue;
                    // Three times the same corner shows nothing, and the file keeps its layout.
                    for (int i = 2; i < 6; i++) data[at + i] = data[at + i % 2];
                    isChanged = true;
                }
            return isChanged ? Copier.Replace(leg, segment, data) : leg;
        }
    }

    public partial class Finder
    {
        // Paths: the versions of the mesh for other bodies. Mask: the parts of the mesh that are shown. IsVariant: hidden until
        // something else is worn with it, such as a shirt that is tucked in.
        class ClothesPart { public string Component; public string[] Paths; public ulong Mask; public bool IsVariant; public List<string> Colours; public List<Version> Versions = new List<Version>(); }
        class Clothes
        {
            public string Id, Name = "", Group = "", Item = "", Slots = "", Base = "", Problem = "";
            // 0: no. 1: maybe, a texture may have holes in it, or none. 2: yes, at least in some colours.
            public int SeeThrough;
            public GameArchive Mod;
            public List<string> Tags = new List<string>(), Colours = new List<string>(), Remarks = new List<string>();
            public List<ClothesPart> Parts = new List<ClothesPart>();
            public int[] Covered = new int[NpcParts];
            public Skin.Fit Fit;
            // The parts of the body that the author wants to hide.
            public int Hidden;

            // An O line. The same in both lists.
            public string Line()
            {
                return Row.Of("O", Id, Mod.Name, Group, Name, Item, Slots, Base, string.Join(",", Tags), Hidden, string.Join(",", Covered), SeeThrough,
                    Math.Round(Fit.Room), Math.Round(100 * Fit.Inside), string.Join(",", Colours));
            }
        }

        // All clothes in the mods. Those that cannot be used have a problem.
        List<Clothes> FindClothes(List<GameArchive> mods, List<string> overrides)
        {
            var all = new List<Clothes>();
            var seen = new HashSet<string>();
            foreach (GameArchive mod in mods)
            {
                try
                {
                    // What an item consists of, by the path of the entity.
                    var entities = new Dictionary<ulong, List<Compiled.Component>>();
                    var roots = new List<KeyValuePair<string, KeyValuePair<string, string>>>();
                    foreach (ulong hash in mod.EntityCandidates())
                        try
                        {
                            if (mod.TypeOf(hash) != "entEntityTemplate") continue;
                            StoredFile file = mod.Read(hash);
                            ReadLooks(hash, file, roots);
                            var components = file.Segments.Skip(1).Select(s => Oodle.Unpack(s.Data, s.Size)).Where(d => d.Length >= 36 && BitConverter.ToUInt32(d, 0) != 0x57325243)
                                .SelectMany(Compiled.Components).ToList();
                            if (components.Count > 0) entities[hash] = components;
                        }
                        catch (Exception e) { Note(mod, "an item could not be read: " + e.Message); }
                    if (entities.Count == 0) continue;

                    ItemFiles files;
                    try { files = ItemFiles.Beside(mod.FilePath); }
                    catch (Exception e) { files = new ItemFiles(); Note(mod, "its item files could not be read: " + e.Message); }
                    var pieces = new Dictionary<string, Clothes>();
                    var used = new HashSet<ulong>();
                    var apps = new Dictionary<string, Dictionary<string, Look>>();
                    foreach (var root in roots)
                    {
                        string app = root.Value.Key;
                        // What V sees of himself, a second version of the same.
                        if (!mod.Has(app) || Regex.IsMatch(root.Key + root.Value.Value, "[&_]fpp")) continue;
                        Dictionary<string, Look> looks;
                        if (!apps.TryGetValue(app, out looks)) apps[app] = looks = LooksIn(mod.Read(Hash.Path(app)));
                        Look look;
                        if (!looks.TryGetValue(root.Value.Value, out look)) continue;
                        var parts = look.Entities.Select(Hash.Path).Where(entities.ContainsKey).ToList();
                        if (parts.Count == 0) continue;
                        used.UnionWith(parts);
                        string key = string.Join("|", parts), name = ItemFiles.Plain(root.Key);
                        Clothes piece;
                        if (!pieces.TryGetValue(key, out piece))
                        {
                            pieces[key] = piece = new Clothes { Mod = mod, Name = name, Group = app };
                            AddParts(piece, parts.SelectMany(p => entities[p]));
                        }
                        piece.Tags = piece.Tags.Union(look.Tags).ToList();
                        ItemFiles.Record record = files.Records.FirstOrDefault(r => r.Appearance == name);
                        if (record != null && piece.Item == "") { piece.Item = record.Id; piece.Slots = record.Slots; piece.Base = record.Base; }
                    }
                    // Files that no look mentions, in older mods.
                    foreach (var entity in entities.Where(e => !used.Contains(e.Key)))
                    {
                        var piece = pieces[entity.Key.ToString("x16")] = new Clothes { Mod = mod, Name = entity.Value[0].Name.ToLowerInvariant() };
                        AddParts(piece, entity.Value);
                    }
                    int before = all.Count;
                    foreach (Clothes piece in pieces.Values.Where(p => p.Parts.Count > 0))
                    {
                        piece.Id = Hash.Path(piece.Parts[0].Paths[0]).ToString("x16");
                        // The same mod can be there twice, in the game and in the folder of the mod manager.
                        if (seen.Add(string.Join("|", piece.Parts.Select(p => p.Paths[0])))) all.Add(piece);
                    }
                    var shownNames = new HashSet<string>(all.Skip(before).SelectMany(p => p.Parts).Select(p => p.Component));
                    foreach (ItemFiles.Override one in files.Overrides.Where(o => shownNames.Contains(o.Component))) overrides.Add(Row.Of("R", mod.Name, one.Tag, one.Component, one.Action, one.Parts));
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e) { log("  Skipped the clothes in " + mod.Name + ": " + e.Message); }
            }
            // Two pieces of one mod can begin with the same mesh.
            foreach (var same in all.GroupBy(p => p.Id).Where(g => g.Count() > 1))
                foreach (Clothes piece in same.Skip(1)) piece.Id = Hash.Path(string.Join("|", piece.Parts.Select(p => p.Paths[0]))).ToString("x16");
            return all;
        }

        class Look { public List<string> Entities = new List<string>(), Tags = new List<string>(); }

        // The names under which items ask for a look: name -> file with looks, name in there.
        static void ReadLooks(ulong hash, StoredFile file, List<KeyValuePair<string, KeyValuePair<string, string>>> roots)
        {
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            var main = resource.Export(0);
            if (!main.ContainsKey("appearances")) return;
            int at = main["appearances"].At, count = resource.Int(at);
            at += 4;
            for (int i = 0; i < count; i++)
            {
                var look = resource.Fields(ref at);
                if (!look.ContainsKey("name") || !look.ContainsKey("appearanceResource") || !look.ContainsKey("appearanceName")) continue;
                roots.Add(new KeyValuePair<string, KeyValuePair<string, string>>(resource.Name(look["name"].At), new KeyValuePair<string, string>(
                    resource.Import(BitConverter.ToUInt16(resource.Data, look["appearanceResource"].At)), resource.Name(look["appearanceName"].At))));
            }
        }

        static Dictionary<string, Look> LooksIn(StoredFile file)
        {
            var looks = new Dictionary<string, Look>();
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "appearanceAppearanceDefinition") continue;
                var fields = resource.Export(i);
                if (!fields.ContainsKey("name")) continue;
                var look = looks[resource.Name(fields["name"].At)] = new Look();
                if (fields.ContainsKey("partsValues"))
                {
                    int at = fields["partsValues"].At, count = resource.Int(at);
                    at += 4;
                    for (int n = 0; n < count; n++)
                    {
                        var part = resource.Fields(ref at);
                        if (part.ContainsKey("resource")) look.Entities.Add(resource.Import(BitConverter.ToUInt16(resource.Data, part["resource"].At)));
                    }
                }
                if (!fields.ContainsKey("visualTags")) continue;
                var tags = resource.Inner(fields, "visualTags");
                if (!tags.ContainsKey("tags")) continue;
                int list = tags["tags"].At;
                for (int n = 0; n < resource.Int(list); n++) look.Tags.Add(resource.Name(list + 4 + 2 * n));
            }
            return looks;
        }

        void AddParts(Clothes piece, IEnumerable<Compiled.Component> components)
        {
            foreach (Compiled.Component component in components)
            {
                string[] paths = Pants.Versions(component.Mesh);
                // The mod may add simple shadows of the game.
                if (paths.Length == 0 || !paths.Any(piece.Mod.Has) || paths.Any(p => game.Any(g => g.Has(p)))) continue;
                if (Regex.IsMatch(component.Name, "[&_=]fpp") || Path.GetFileName(paths[0]).Contains("fpp")) continue;
                // Skin and hair of V, whose colour depends on the player.
                if (Regex.IsMatch(component.Appearance, @"\{(?!variant)")) { piece.Remarks.Add("without " + component.Name + ", which takes " + component.Appearance.Trim('*') + " from V"); continue; }
                if (component.Type != "entSkinnedMeshComponent" && component.Type != "entGarmentSkinnedMeshComponent") { piece.Remarks.Add("without " + component.Name + ", which is no cloth"); continue; }
                if (Rules.Current.Models.Any(m => paths.Contains(m.Path)) || Rules.Current.InstalledMods.Any(m => m.Sizes.Any(s => paths.Contains(s.Path)))) continue;
                if (piece.Parts.Any(p => p.Component == component.Name)) continue;
                piece.Parts.Add(new ClothesPart { Component = component.Name, Paths = paths, Mask = component.Mask });
            }
        }

        // Its colours only exist while the game runs, in a way a copy cannot repeat.
        static bool IsDynamic(StoredFile file)
        {
            string text = Encoding.GetEncoding(28591).GetString(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            return text.Contains("{variant") || text.Contains("{material") || Copier.Templates(file).Any(t => Copier.Fill(t, "") == null);
        }

        // Glass is always see-through. A material with a mask may have holes, like a fishnet, but most have none.
        static int SeeThrough(StoredFile file, List<GameArchive> archives)
        {
            var seen = new HashSet<string>();
            Func<StoredFile, int, bool> isGlass = null;
            isGlass = (from, depth) => Copier.PathsIn(from).Any(path =>
            {
                if (Rules.Current.SeeThrough.Any(r => r.IsMatch(path))) return true;
                if (!path.EndsWith(".mi") || depth > 8 || !seen.Add(path)) return false;
                GameArchive holder = archives.FirstOrDefault(a => a.Has(path));
                return holder != null && isGlass(holder.Read(Hash.Path(path)), depth + 1);
            });
            if (isGlass(file, 0)) return 2;
            return file.Segments.Any(s => Oodle.Unpack(s.Data, s.Size).AsSpan().IndexOf(Encoding.ASCII.GetBytes("\0enableMask\0")) >= 0) ? 1 : 0;
        }

        // Reads the meshes and measures them on the game's usual body. Runs on several threads.
        void Examine(Clothes piece, List<GameArchive> mods, Skin usual, HashSet<string> joints)
        {
            try
            {
                foreach (ClothesPart part in piece.Parts) ReadVersions(piece, part, mods, joints);
                var shown = piece.Parts.Where(p => !p.IsVariant).ToList();
                if (shown.Count == 0) throw new Exception("nothing of it is shown");
                // Only what all parts have. A part of one colour goes with every other.
                var several = shown.Where(p => p.Colours.Count > 1).ToList();
                piece.Colours = several.Count == 0 ? shown[0].Colours : several[0].Colours.Where(c => several.All(p => p.Colours.Contains(c))).ToList();
                if (piece.Colours.Count == 0) throw new Exception("its parts have no colour in common");
                piece.Covered = usual.Covered(shown.SelectMany(p => Groin.Triangles(p.Versions[0].File, null, p.Mask)).ToList(), NpcParts);
                var archives = new[] { piece.Mod }.Concat(mods).Concat(game).ToList();
                piece.SeeThrough = shown.Max(p => SeeThrough(p.Versions[0].File, archives));
                foreach (string tag in piece.Tags) { int hides; if (Rules.Current.HideTags.TryGetValue(tag, out hides)) piece.Hidden |= hides; }
                // The worst of its parts.
                foreach (ClothesPart part in shown)
                {
                    var fits = part.Versions.Select(v => usual.Measure(v.Points, piece.Hidden)).ToList();
                    Skin.Fit fit = fits[Skin.Best(fits)];
                    if (part == shown[0] || fit.Room < piece.Fit.Room) piece.Fit = fit;
                }
                if (100 * piece.Fit.Inside > Rules.Current.Limit("clothes too deep")) throw new Exception("they are not made for a man, " + Math.Round(100 * piece.Fit.Inside) + " % is inside his body");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e) { piece.Problem = e.Message; }
        }

        void ReadVersions(Clothes piece, ClothesPart part, List<GameArchive> mods, HashSet<string> joints)
        {
            var shapes = new HashSet<string>();
            // The mod itself first. Refits are other archives with the same path.
            foreach (string path in part.Paths)
                foreach (GameArchive from in new[] { piece.Mod }.Concat(mods.Where(m => m != piece.Mod)))
                {
                    if (!from.Has(path)) continue;
                    string problem = null;
                    try
                    {
                        StoredFile file = from.Read(Hash.Path(path));
                        var mesh = new Mesh(file);
                        var used = mesh.IsUsable && mesh.HasJoints ? Mesh.UsedJoints(file) : new HashSet<string>();
                        string foreign = used.FirstOrDefault(j => !joints.Contains(j) && !Rules.Current.ClothesJoints.Any(r => r.IsMatch(j)));
                        if (used.Count == 0) problem = "it has no joints or no materials";
                        else if (used.Any(j => Rules.Current.JointWords.Any(w => j.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))) problem = "it is worn on the penis";
                        else if (foreign != null) problem = "it uses joints NPCs do not have, such as " + foreign;
                        else if (IsDynamic(file)) problem = "its colours only exist while the game runs";
                        else if (!hasArchiveXL && Copier.NeedsArchiveXL(file)) problem = "it needs ArchiveXL, which is not installed";
                        if (problem == null)
                        {
                            if (part.Versions.Count == 0)
                            {
                                part.Colours = mesh.Colours();
                                int count = mesh.Chunks.Count;
                                part.IsVariant = (part.Mask & (count >= 64 ? ulong.MaxValue : (1ul << count) - 1)) == 0;
                                if (part.Colours.Count == 0) problem = "its colours only exist while the game runs";
                            }
                            else if (part.Colours.Except(mesh.Colours()).Any()) continue;
                        }
                        if (problem == null && shapes.Add(MeshShape(file))) part.Versions.Add(new Version { File = file, From = from, Points = Skin.Sample(Groin.Triangles(file, null, part.Mask)) });
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception e) { problem = e.Message; }
                    // One refit that cannot be used must not cost the original and the other refits.
                    if (problem != null && part.Versions.Count == 0) throw new Exception(problem);
                }
            if (part.Versions.Count == 0) throw new Exception("its mesh was not found");
        }

        // The list of all clothes for the menu, and those that were chosen. What fails here must not cost the rest of the scan.
        List<string> DoClothes(List<GameArchive> mods, List<GameArchive> helpers, HashSet<string> knownMissing, Chosen chosen)
        {
            var lines = new List<string> { "format\t1" };
            var overrides = new List<string>();
            Work.Begin("Clothes", 0);
            List<Clothes> all = FindClothes(mods, overrides);
            StoredFile body = ReadGameFile(Average[0]);
            var joints = new HashSet<string>(new Mesh(body).Bones);
            var usual = new Skin(body);
            Work.Begin("Clothes", all.Count);
            Work.Map(all, piece => { Examine(piece, mods, usual, joints); System.Threading.Interlocked.Increment(ref Work.Current); return 0; });
            foreach (Clothes piece in all)
            {
                Note(piece.Mod, piece.Problem == "" ? "clothes" : "clothes that cannot be used: " + piece.Problem);
                foreach (string remark in piece.Remarks) Note(piece.Mod, remark);
                if (piece.Problem != "") continue;
                lines.Add(piece.Line());
                foreach (ClothesPart part in piece.Parts) lines.Add(Row.Of("A", piece.Id, part.Component, part.Paths.First(piece.Mod.Has), part.Mask, part.IsVariant ? 1 : 0));
            }
            lines.AddRange(overrides.Distinct());
            log("Clothes: " + all.Count(p => p.Problem == "") + " pieces in " + all.Where(p => p.Problem == "").Select(p => p.Mod).Distinct().Count() + " mods.");
            if (chosen.Pieces.Count > 0) CopyClothes(all, helpers, knownMissing, chosen);
            return lines;
        }

        // O line: a chosen piece. A lines: its meshes, now with the path of the copy for the game's usual body. F lines: that path, a
        // body, and the path of the version for that body. T lines: legs, shoes, and the legs without what is inside the shoes.
        void CopyClothes(List<Clothes> all, List<GameArchive> helpers, HashSet<string> knownMissing, Chosen chosen)
        {
            var bodies = BodiesInList();
            Work.Begin("Copying clothes", chosen.Pieces.Count);
            // The path of each copy, for each piece, its part and the number of the body. The files before their materials were copied.
            var copies = new Dictionary<string, List<string[]>>();
            var sources = new Dictionary<string, Version>();
            foreach (string id in chosen.Pieces.Keys)
            {
                Work.Current++;
                Clothes piece = all.FirstOrDefault(p => p.Id == id);
                if (piece == null || piece.Problem != "") { log("  Chosen, but not found any more: " + (piece == null ? id : piece.Name + ", " + piece.Problem)); continue; }
                try
                {
                    var targets = new List<string[]>();
                    var lines = new List<string> { piece.Line() };
                    int hidden = piece.Hidden | chosen.Pieces[id];
                    var ready = new List<KeyValuePair<Copier, KeyValuePair<string, StoredFile>>>();
                    foreach (ClothesPart part in piece.Parts)
                    {
                        var best = Work.Map(bodies, b => Skin.Best(part.Versions.Select(v => b.Skin.Measure(v.Points, hidden)).ToList()));
                        var paths = new Dictionary<int, string>();
                        foreach (int v in best.Distinct())
                        {
                            Version version = part.Versions[v];
                            paths[v] = ClothesPath(part.Paths[0] + "|" + MeshShape(version.File));
                            sources[paths[v]] = version;
                            ready.Add(CopyOne(version.File, version.From, paths[v], helpers, knownMissing));
                        }
                        targets.Add(best.Select(v => paths[v]).ToArray());
                        lines.Add(Row.Of("A", piece.Id, part.Component, paths[best[0]], part.Mask, part.IsVariant ? 1 : 0));
                        for (int b = 1; b < best.Length; b++)
                            if (best[b] != best[0]) lines.AddRange(bodies[b].Paths.Select(path => "F\t" + paths[best[0]] + "\t" + path + "\t" + paths[best[b]]));
                    }
                    foreach (var one in ready) { Keep(one.Key); output[Hash.Path(one.Value.Key)] = one.Value.Value; }
                    list.AddRange(lines);
                    copies[id] = targets;
                    log("  Clothes: " + piece.Name + " (" + piece.Mod.Name + "), " + piece.Colours.Count + " colours.");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e) { log("  Skipped the clothes " + piece.Name + " (" + piece.Mod.Name + "): " + e.Message); }
            }

            var done = new HashSet<string>();
            foreach (string[] pair in chosen.Pairs)
            {
                List<string[]> legs, shoes;
                if (!copies.TryGetValue(pair[0], out legs) || !copies.TryGetValue(pair[1], out shoes)) continue;
                foreach (string[] leg in legs)
                    foreach (string[] shoe in shoes)
                        for (int b = 0; b < bodies.Count; b++)
                        {
                            string key = leg[b] + "\t" + shoe[b];
                            if (!done.Add(key)) continue;
                            try
                            {
                                Version of = sources[leg[b]];
                                float room;
                                StoredFile tucked = Tuck.Into(sources[shoe[b]].File, of.File, out room);
                                if (tucked == of.File) continue;
                                string path = ClothesPath(key);
                                var copy = CopyOne(tucked, of.From, path, helpers, knownMissing);
                                Keep(copy.Key);
                                output[Hash.Path(path)] = copy.Value.Value;
                                list.Add("T\t" + key + "\t" + path);
                            }
                            catch (OperationCanceledException) { throw; }
                            catch (Exception e) { log("  These legs stay as they are inside the shoes: " + e.Message); }
                        }
            }
        }

        static string ClothesPath(string from)
        {
            using (var sha = SHA1.Create()) return "mnb\\clothes\\" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(from)), 0, 8).Replace("-", "").ToLowerInvariant() + ".mesh";
        }

        KeyValuePair<Copier, KeyValuePair<string, StoredFile>> CopyOne(StoredFile file, GameArchive from, string path, List<GameArchive> helpers, HashSet<string> knownMissing)
        {
            var copier = new Copier(null, from, game, helpers);
            StoredFile copy = copier.CopyMesh(file);
            string missing = copier.Missing.Except(knownMissing).FirstOrDefault();
            if (missing != null) throw new Exception("it needs another mod that was not found, for " + missing);
            return new KeyValuePair<Copier, KeyValuePair<string, StoredFile>>(copier, new KeyValuePair<string, StoredFile>(path, copy));
        }

        class Wearer { public string Shape; public Skin Skin; public List<string> Paths = new List<string>(); }

        // The bodies men can have, those of one shape together. The first one is the game's usual body.
        List<Wearer> BodiesInList()
        {
            var bodies = new List<Wearer>();
            Action<string, StoredFile, List<int>> add = (path, file, numbers) =>
            {
                string shape = MeshShape(file);
                Wearer known = bodies.FirstOrDefault(b => b.Shape == shape);
                if (known == null) bodies.Add(known = new Wearer { Shape = shape, Skin = new Skin(file, numbers) });
                known.Paths.Add(path);
            };
            foreach (string path in Average) if (game.Any(a => a.Has(path))) add(path, ReadGameFile(path), null);
            for (int i = 1; i < list.Count; i++)
            {
                if (!list[i].StartsWith("P\t") || !list[i - 1].StartsWith("B\t")) continue;
                StoredFile file = output[Hash.Path(list[i].Substring(2))];
                add(list[i].Substring(2), file, Numbers(new Mesh(file).Chunks.Select(c => c.Level).ToList(), list.Skip(i + 1).TakeWhile(l => l.StartsWith("C\t"))));
            }
            return bodies;
        }

        // Bodies of mods can have other parts than the game's, or in another order. The C lines say what each one stands for. Skin only
        // counts the parts of the near detail level.
        public static List<int> Numbers(List<int> levels, IEnumerable<string> lines)
        {
            List<int> all = lines.Select(l => int.Parse(l.Split('\t')[1])).ToList();
            if (all.Count != levels.Count) throw new Exception("The list of the last scan is damaged. Scan again.");
            return all.Where((_, i) => (levels[i] & 1) != 0).ToList();
        }

        // Adds clothes to the archive of the last scan, or takes them away. Everything else in it stays as it is.
        public static int RunClothes(string gamePath, string[] archives, string[] names, string source, string sourceList, Chosen chosen, string targetArchive, string targetList,
            string targetClothes, Action<string> log, bool hasArchiveXL)
        {
            Action<string> write = line => { if (!Work.IsCancelled) log(line); };
            try
            {
                var finder = new Finder(write) { active = new string[0], hasArchiveXL = hasArchiveXL };
                List<GameArchive> mods = finder.Open(gamePath, archives, names);
                foreach (var file in Shrinker.WithoutClothes(source, File.ReadAllLines(sourceList), finder.list)) finder.output[file.Key] = file.Value;
                var original = new Copier(null, null, finder.game, new List<GameArchive>());
                foreach (string path in Average.Concat(Big).Concat(Arms).Concat(new[] { Body })) original.Copy(path);
                List<string> lines = finder.DoClothes(mods, mods.OrderByDescending(m => m.Hashes.Count).ToList(), original.Missing, chosen);
                Work.Begin("Writing the archive", finder.output.Count);
                GameArchive.Write(targetArchive, finder.output);
                File.WriteAllLines(targetClothes, lines, new UTF8Encoding(false));
                // Last, as for a scan. The time says when the scan was made.
                File.WriteAllLines(targetList, finder.list, new UTF8Encoding(false));
                File.SetLastWriteTimeUtc(targetList, File.GetLastWriteTimeUtc(sourceList));
                write(finder.output.Count + " files, " + new FileInfo(targetArchive).Length / 1000000 + " MB.");
                return finder.list.Count(l => l.StartsWith("O\t"));
            }
            finally { Copier.Forget(); }
        }
    }
}
