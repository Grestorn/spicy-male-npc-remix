// Makes the archive of the copies smaller: only what the user has ticked, and everything that needs, goes into a new one.
// Whole entries of the menu, no single colours. Reads only the archive and the list of the last scan, no mods.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace MaleNpcBodies
{
    // What to keep: the names of bodies and skins, the paths of penis models, the types of pants,
    // and the ids of other clothes.
    public class Wanted { public HashSet<string> Bodies = new HashSet<string>(), Models = new HashSet<string>(), Pants = new HashSet<string>(), Clothes = new HashSet<string>(); }

    public class Shrinker
    {
        readonly GameArchive archive;
        readonly SortedDictionary<ulong, StoredFile> kept = new SortedDictionary<ulong, StoredFile>();
        readonly HashSet<string> seen = new HashSet<string>();

        Shrinker(GameArchive archive) { this.archive = archive; }

        // Returns how many entries of the menu were removed. If there are none, nothing is written.
        public static int Run(string gamePath, string source, string sourceList, Wanted wanted, string target, string targetList, Action<string> log)
        {
            string[] lines = File.ReadAllLines(sourceList);
            var files = new List<string>();
            List<string> removed, list = Select(lines, wanted, files, out removed);
            if (removed.Count == 0) return 0;

            Oodle.Load(gamePath);
            var shrinker = new Shrinker(new GameArchive(source, "copies"));
            Work.Begin("Looking for what is needed", files.Count);
            foreach (string path in files) { Work.Current++; shrinker.Keep(path, null); }
            foreach (string line in removed) log("  Removed: " + line);
            log(shrinker.kept.Count + " of " + shrinker.archive.Hashes.Count + " files stay.");

            Work.Begin("Writing the archive", shrinker.kept.Count);
            GameArchive.Write(target, shrinker.kept);
            // Last, as for a scan. The time says when the scan was made.
            File.WriteAllLines(targetList, list, new UTF8Encoding(false));
            File.SetLastWriteTimeUtc(targetList, File.GetLastWriteTimeUtc(sourceList));
            log(new FileInfo(target).Length / 1000000 + " MB instead of " + new FileInfo(source).Length / 1000000 + " MB.");
            return removed.Count;
        }

        // Everything in an archive except clothes, to add others. list: gets the lines for it.
        public static SortedDictionary<ulong, StoredFile> WithoutClothes(string source, string[] lines, List<string> list)
        {
            var fields = lines.Select(l => l.Split('\t')).ToList();
            Func<string, int, HashSet<string>> all = (kinds, field) => fields.Where(f => kinds.Contains(f[0])).Select(f => f[field]).ToHashSet();
            var wanted = new Wanted { Bodies = all("BS", 1), Models = all("G", 2), Pants = all("W", 1) };
            var files = new List<string>();
            list.AddRange(Select(lines, wanted, files, out _));
            var shrinker = new Shrinker(new GameArchive(source, "copies"));
            foreach (string path in files) shrinker.Keep(path, null);
            return shrinker.kept;
        }

        // Returns the new list. files: the paths the script uses directly. removed: names for the log.
        // X lines remember for the menu what was removed: B, name; S, name, for average men, for big men; G, name; W, type, label.
        public static List<string> Select(string[] lines, Wanted wanted, List<string> files, out List<string> removed)
        {
            var list = new List<string>();
            var gone = new List<string>();
            removed = new List<string>();
            var models = new HashSet<string>();
            // The meshes of removed bodies. Hair and pants that were fitted to them go as well, unless another body has the same one.
            var goneMeshes = new HashSet<string>();
            var keptMeshes = new HashSet<string>();
            var pants = new HashSet<string>();
            var clothes = new HashSet<string>();
            bool inBody = false, isKept = false, dangles = false;
            foreach (string line in lines)
            {
                string[] f = line.Split('\t');
                if (f[0] == "B" || f[0] == "S")
                {
                    inBody = true;
                    isKept = wanted.Bodies.Contains(f[1]);
                    if (!isKept)
                    {
                        gone.Add("X\t" + f[0] + "\t" + f[1] + (f[0] == "S" ? "\t0\t0" : ""));
                        removed.Add(f[1]);
                    }
                }
                else if (f[0] == "P" || f[0] == "C" || f[0] == "R")
                {
                    if (!inBody) throw new Exception("The list of the last scan is damaged. Scan again.");
                    if (f[0] == "P") (isKept ? keptMeshes : goneMeshes).Add(f[1]);
                    if (isKept && f[0] == "P") files.Add(f[1]);
                    if (isKept && f[0] == "R") files.Add(f[2]);
                    if (!isKept && f[0] == "R" && gone[gone.Count - 1].StartsWith("X\tS\t"))
                    {
                        string[] marks = gone[gone.Count - 1].Split('\t');
                        marks[f[3] == "1" ? 4 : 3] = "1";
                        gone[gone.Count - 1] = string.Join("\t", marks);
                    }
                }
                else
                {
                    inBody = false;
                    isKept = true;
                    if (f[0] == "G")
                    {
                        isKept = wanted.Models.Contains(f[2]);
                        if (isKept)
                        {
                            models.Add(f[2]);
                            files.Add(f[2]);
                            if (f.Length > 9 && f[9] != "") { files.Add(f[9]); dangles = true; }
                        }
                        else { gone.Add("X\tG\t" + f[1]); removed.Add(f[1]); }
                    }
                    else if (f[0] == "K")
                    {
                        isKept = models.Contains(f[1]);
                        if (isKept) files.AddRange(f.Skip(3).Where(p => p != ""));
                    }
                    else if (f[0] == "W")
                    {
                        isKept = wanted.Pants.Contains(f[1]);
                        if (isKept) { pants.Add(f[4]); files.Add(f[4]); }
                        else if (!gone.Any(g => g.StartsWith("X\tW\t" + f[1] + "\t"))) { gone.Add("X\tW\t" + f[1] + "\t" + f[2]); removed.Add(f[2]); }
                    }
                    else if (f[0] == "V")
                    {
                        isKept = pants.Contains(f[1]) && !(goneMeshes.Contains(f[2]) && !keptMeshes.Contains(f[2]));
                        if (isKept) files.Add(f[3]);
                    }
                    else if (f[0] == "H")
                    {
                        isKept = !(goneMeshes.Contains(f[1]) && !keptMeshes.Contains(f[1]));
                        if (isKept) files.AddRange(models.Select(m => m.Substring(m.LastIndexOf('\\') + 1)).Concat(new[] { "none.mesh" }).Select(name => f[2] + name));
                    }
                    // Clothes need no mark, because the menu has a list of all that can be copied.
                    else if (f[0] == "O")
                    {
                        isKept = wanted.Clothes.Contains(f[1]);
                        if (!isKept) removed.Add(f[4]);
                    }
                    else if (f[0] == "A")
                    {
                        isKept = wanted.Clothes.Contains(f[1]);
                        if (isKept) { clothes.Add(f[3]); files.Add(f[3]); }
                    }
                    else if (f[0] == "F")
                    {
                        isKept = clothes.Contains(f[1]) && !(goneMeshes.Contains(f[2]) && !keptMeshes.Contains(f[2]));
                        if (isKept) { clothes.Add(f[3]); files.Add(f[3]); }
                    }
                    else if (f[0] == "T")
                    {
                        isKept = clothes.Contains(f[1]) && clothes.Contains(f[2]);
                        if (isKept) files.Add(f[3]);
                    }
                    // Removed earlier: stays in the menu.
                    else if (f[0] != "X") throw new Exception("The list of the last scan is from another version. Scan again.");
                }
                if (isKept) list.Add(line);
            }
            if (dangles) files.AddRange(new[] { "mnb\\dangle\\penis_dangles.rig", "mnb\\dangle\\penis_dangles.animgraph" });
            list.AddRange(gone);
            return list;
        }

        // The same way through the files as Copier.Copy, which gave them their paths. What is not in the archive belongs to the game or a mod.
        void Keep(string path, List<string> materials, int depth = 0)
        {
            if (depth > Copier.Deepest + 1) throw new Exception("The archive of the last scan is damaged. Scan again.");
            ulong hash = Hash.Path(path);
            if (!archive.Has(hash) || !seen.Add(materials == null ? path : path + "|" + string.Join("|", materials))) return;
            StoredFile file = archive.Read(hash);
            kept[hash] = file;
            if (path.EndsWith(".xbm")) return;
            Func<string, List<string>> names = _ => materials;
            if (path.EndsWith(".mesh")) names = new Materials(file).For;
            foreach (string child in Copier.PathsIn(file))
            {
                List<string> below = names(child);
                if (!child.StartsWith("*")) { Keep(child, below, depth + 1); continue; }
                foreach (string material in below ?? new List<string>())
                {
                    string filled = Copier.Fill(child, material);
                    if (filled != null) Keep(filled, new List<string> { material }, depth + 1);
                }
            }
        }
    }
}
