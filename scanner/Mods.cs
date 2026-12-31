// Collects the archives to look into, with names people recognise. Only unpacked mods: the scanner unpacks nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SpicyScanner
{
    public record ModArchive(string Path, string Name);

    public class Mods
    {
        const string Own = "bin\\x64\\plugins\\cyber_engine_tweaks\\mods\\spicy_male_npc_remix";
        const string Downloads = Own + "\\Put body mods here";
        // The result of this mod. It holds copies and must not be taken for a mod.
        public const string Result = "spicy-male-npc-remix.archive";

        public readonly List<ModArchive> Archives = new List<ModArchive>();
        readonly Action<string> log;

        Mods(Action<string> log) { this.log = log; }

        // root: where this mod is. folders: the staging folders to search.
        public static List<ModArchive> Collect(string root, Installation place, IEnumerable<string> folders, Action<string> log)
        {
            var mods = new Mods(log);
            string downloads = Path.Combine(root, Downloads);
            var staging = folders.ToList();
            // A mod manager's folder contains this mod as well, maybe with mods that were put there instead of in the game folder.
            var inside = staging.Where(Directory.Exists).SelectMany(Directory.GetDirectories).Select(f => Path.Combine(f, Downloads))
                .Where(f => !f.Equals(downloads, StringComparison.OrdinalIgnoreCase) && Directory.Exists(f)).ToList();
            foreach (string folder in inside.Prepend(downloads)) if (Directory.Exists(folder)) mods.AddFolder(folder, false);
            foreach (string folder in staging)
                if (Directory.Exists(folder)) mods.AddFolder(folder, true);
                else log("  Folder is gone, ignored: " + folder);
            // Body mods that are installed in the game work without any copying around.
            string installed = Path.Combine(place.Game, "archive\\pc\\mod");
            if (Directory.Exists(installed)) { log("Folder: " + installed); mods.AddMod(installed, ""); }
            return mods.Archives;
        }

        void AddFolder(string folder, bool isStaging)
        {
            // Our own folders for mods are mostly empty, except for the explanation.
            if (isStaging || Directory.EnumerateFileSystemEntries(folder).Any(f => !f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(f) != "__folder_managed_by_vortex"))
                log("Folder: " + folder);
            foreach (string mod in Directory.GetDirectories(folder))
                if (!Directory.Exists(Path.Combine(mod, Own))) AddMod(mod, Path.GetFileName(mod));
            foreach (string file in Directory.GetFiles(folder))
            {
                string kind = Path.GetExtension(file).ToLowerInvariant();
                if (kind == ".archive" && !IsResult(file)) Archives.Add(new ModArchive(file, ModName(Path.GetFileNameWithoutExtension(file))));
                // In a staging folder these are only leftovers. In our own folder the user expects something to happen.
                if (!isStaging && (kind == ".zip" || kind == ".7z" || kind == ".rar")) log("  Not unpacked, ignored: " + Path.GetFileName(file) + ". Extract it into a folder here.");
            }
        }

        static bool IsResult(string file) { return Path.GetFileName(file).Equals(Result, StringComparison.OrdinalIgnoreCase); }

        // name: of the mod, or empty if every archive is one of its own.
        void AddMod(string folder, string name)
        {
            var files = FilesIn(folder).Where(f => !IsResult(f)).ToList();
            foreach (string file in files)
            {
                string own = ModName(Path.GetFileNameWithoutExtension(file));
                Archives.Add(new ModArchive(file, name == "" ? own : files.Count > 1 ? ModName(name) + " / " + own : ModName(name)));
            }
        }

        // The files of a folder before those of the folders in it.
        static IEnumerable<string> FilesIn(string folder)
        {
            string[] files, folders;
            try { files = Directory.GetFiles(folder, "*.archive"); folders = Directory.GetDirectories(folder); }
            catch { return new string[0]; }
            return files.Concat(folders.Where(f => (File.GetAttributes(f) & FileAttributes.ReparsePoint) == 0).SelectMany(FilesIn));
        }

        // "02_GYMFIEND_VTK 6423 1.4.3 2026-10-10" and "Atlas - Basic-8766-1-2-1" are names of Nexus downloads: name, number, version.
        public static string ModName(string name)
        {
            foreach (var rule in MaleNpcBodies.Rules.Current.DownloadNames) name = rule.Key.Replace(name, rule.Value);
            name = Regex.Replace(name.Replace('_', ' '), @"\s+", " ").Trim(' ', '-', '.');
            foreach (var rule in MaleNpcBodies.Rules.Current.ModNames) name = rule.Key.Replace(name, rule.Value);
            return name == "" ? "Unnamed mod" : name;
        }
    }
}
