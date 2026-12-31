// Finds the folders in which mod managers keep their mods. Changes nothing and starts nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SpicyScanner
{
    public record StagingFolder(string Path, string Manager);

    // Active: where the archives are that the game loads.
    public record Installation(string Game, List<StagingFolder> Folders, List<string> Active, bool HasArchiveXL);

    public static class ModFolders
    {
        record Organizer(string Game, string Mods, List<string> Enabled);

        static readonly StringComparer Same = StringComparer.OrdinalIgnoreCase;

        public static bool IsGame(string folder) { return !string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, "bin\\x64\\Cyberpunk2077.exe")); }

        // Without this, the same folder written in two ways would be searched twice.
        public static string Clean(string folder) { return Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)); }

        // root: the folder with this mod's "bin" folder. Normally that is the game. Mod Organizer leaves every mod in a folder of its own.
        public static Installation Find(string root)
        {
            root = Clean(root);
            List<Organizer> organizers = Organizers(root);
            string game = root;
            if (!IsGame(root))
            {
                Organizer own = organizers.FirstOrDefault(o => Same.Equals(o.Mods, Path.GetDirectoryName(root)));
                if (own == null) return null;
                game = own.Game;
            }
            organizers.RemoveAll(o => !Same.Equals(o.Game, game));
            // Of the same folder, the first one counts.
            var folders = VortexFolders(game).Select(f => new StagingFolder(f, "Vortex")).Concat(organizers.Select(o => new StagingFolder(o.Mods, "Mod Organizer 2")))
                .DistinctBy(f => f.Path, Same).ToList();
            var enabled = organizers.SelectMany(o => o.Enabled).ToList();
            var active = enabled.Select(m => Path.Combine(m, "archive\\pc\\mod")).Where(Directory.Exists).Select(Clean)
                .Prepend(Path.Combine(game, "archive\\pc\\mod")).Distinct(Same).ToList();
            // ArchiveXL is no archive but a plugin. With Mod Organizer it stays in the folder of its mod, for some setups below "root".
            bool hasArchiveXL = enabled.SelectMany(m => new[] { m, Path.Combine(m, "root") }).Prepend(game)
                .Any(f => File.Exists(Path.Combine(f, "red4ext\\plugins\\ArchiveXL\\ArchiveXL.dll")));
            return new Installation(game, folders, active, hasArchiveXL);
        }

        // Only looking at a folder on the network can send the user's login there, so files of others must not decide that. The user can
        // still type such a folder.
        static bool IsNetwork(string path) { return path != null && path.Replace('/', '\\').TrimStart().StartsWith("\\\\"); }

        // Vortex notes in the game folder what it put there and from where. The file can have many megabytes, the folder is at its beginning.
        static IEnumerable<string> VortexFolders(string game)
        {
            foreach (string file in Directory.GetFiles(game, "vortex.deployment*.json"))
            {
                string folder = null;
                try
                {
                    Match match = Regex.Match(string.Join("\n", File.ReadLines(file).Take(30)), "\"stagingPath\"\\s*:\\s*(\"(?:[^\"\\\\]|\\\\.)*\")");
                    if (match.Success) using (var text = JsonDocument.Parse(match.Groups[1].Value)) folder = text.RootElement.GetString();
                    folder = !IsNetwork(folder) && Directory.Exists(folder) ? Clean(folder) : null;
                }
                catch { folder = null; }
                if (folder != null) yield return folder;
            }
        }

        // Mod Organizer 2 has one settings file per game: in the user's profile, or beside the program if that is portable.
        static List<Organizer> Organizers(string root)
        {
            var files = new List<string>();
            try
            {
                string profile = Environment.GetEnvironmentVariable("LOCALAPPDATA");
                if (!string.IsNullOrEmpty(profile)) files.AddRange(Directory.GetDirectories(Path.Combine(profile, "ModOrganizer")));
            }
            catch { }
            string above = Path.GetDirectoryName(Path.GetDirectoryName(root) ?? "");
            if (!string.IsNullOrEmpty(above)) files.Add(above);
            var found = new List<Organizer>();
            foreach (string file in files.Select(f => Path.Combine(f, "ModOrganizer.ini")))
                try { if (File.Exists(file) && Read(file) is Organizer organizer) found.Add(organizer); }
                catch { }
            return found;
        }

        static Organizer Read(string file)
        {
            var values = new Dictionary<string, string>();
            foreach (string line in File.ReadLines(file))
            {
                Match match = Regex.Match(line, "^(gamePath|base_directory|mod_directory|profiles_directory|selected_profile)=(.*)$");
                if (match.Success) values[match.Groups[1].Value] = Regex.Replace(Regex.Replace(match.Groups[2].Value, "^@ByteArray\\((.*)\\)$", "$1"), "^\"(.*)\"$", "$1").Replace("\\\\", "\\");
            }
            string Value(string key) { return values.TryGetValue(key, out string value) && value != "" ? value : null; }
            if (values.Values.Any(IsNetwork) || !IsGame(Value("gamePath"))) return null;
            string home = Value("base_directory") ?? Path.GetDirectoryName(file);
            string mods = Value("mod_directory")?.Replace("%BASE_DIR%", home) ?? Path.Combine(home, "mods");
            if (!Directory.Exists(mods)) return null;
            string profiles = Value("profiles_directory")?.Replace("%BASE_DIR%", home) ?? Path.Combine(home, "profiles");
            string list = Value("selected_profile") is string profile ? Path.Combine(profiles, profile, "modlist.txt") : null;
            // The mods that are switched on begin with a plus in the list of the profile.
            var enabled = File.Exists(list) ? File.ReadLines(list).Where(l => l.Length > 1 && l[0] == '+' && l.IndexOfAny(new[] { '\\', '/', ':' }) < 0).Select(l => Path.Combine(mods, l.Substring(1))).ToList() : new List<string>();
            return new Organizer(Clean(Value("gamePath")), Clean(mods), enabled);
        }

        // Turns what was typed into a folder, or returns null and says why that cannot be searched.
        public static string Resolve(string text, string game, out string problem)
        {
            problem = "This folder does not exist. Please type the whole path, such as D:\\Mods.";
            string folder;
            try
            {
                text = text.Trim().Trim('"').Trim();
                if (!Path.IsPathFullyQualified(text) || !Directory.Exists(text)) return null;
                folder = Clean(text);
            }
            catch { return null; }
            // The game's own archives are no mods.
            if (IsInside(game, folder) || IsInside(folder, Path.Combine(game, "archive")))
            {
                problem = "This is the folder of the game or contains it. Mods in the game are searched anyway.";
                return null;
            }
            problem = null;
            return folder;
        }

        static bool IsInside(string folder, string parent) { return (folder + "\\").StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }
    }
}
