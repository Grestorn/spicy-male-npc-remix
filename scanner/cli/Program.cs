// The scanner without the game, for development. Not part of any download. The commands are explained in scanner/README.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using SpicyScanner;

Console.OutputEncoding = new UTF8Encoding(false);
string rules = Environment.GetEnvironmentVariable("SCANNER_RULES") ?? Path.Combine(AppContext.BaseDirectory,
    @"..\..\..\..\mod\bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix\mod_scanner\scan_rules.txt");
if (args.FirstOrDefault() is "names" or "list" or "scan" or "clothes" or "rules" or "ask" or "game-parts")
    try { MaleNpcBodies.Rules.Load(rules); }
    catch (Exception e) { Console.Error.WriteLine(e.Message); return 2; }
IEnumerable<string> Entries(string[] request, string key) => request.Where(l => l.StartsWith(key + "=")).Select(l => l.Substring(key.Length + 1));
switch (args.FirstOrDefault())
{
    case "folders":
        Installation place = ModFolders.Find(args[1]);
        if (place == null) { Console.WriteLine("none"); break; }
        Console.WriteLine("game\t" + place.Game);
        foreach (StagingFolder folder in place.Folders) Console.WriteLine("folder\t" + folder.Path + "\t" + folder.Manager);
        foreach (string folder in place.Active) Console.WriteLine("active\t" + folder);
        Console.WriteLine("archivexl\t" + place.HasArchiveXL);
        break;
    case "start":
        // <folder with the mod>: a start and an end of the game, as the DLL sees it. Shows the status.
        var worker = new Worker(Path.GetFullPath(args[1]));
        worker.Start();
        System.Threading.Thread.Sleep(1000);
        worker.Stop();
        Console.Write(File.ReadAllText(Path.Combine(args[1], @"bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix\scanner status.txt")));
        break;
    case "resolve":
        foreach (string text in args.Skip(2)) Console.WriteLine(ModFolders.Resolve(text, args[1], out string problem) ?? "! " + problem);
        break;
    case "rules":
        Console.WriteLine("fine");
        break;
    case "names":
        foreach (string name in args.Skip(1)) Console.WriteLine(Mods.ModName(name));
        break;
    case "ask":
        for (string line; (line = Console.ReadLine()) != null;) Console.WriteLine(Questions.Answer(line));
        break;
    case "list":
        // <game folder> <staging folder>...: what the DLL would look into, for "scan". What it leaves out goes to the error output.
        Installation from = ModFolders.Find(args[1]);
        if (from == null) { Console.Error.WriteLine("No game in " + args[1]); return 2; }
        List<ModArchive> found = Mods.Collect(args[1], from, args.Skip(2), Console.Error.WriteLine);
        Console.WriteLine("game\t" + from.Game);
        Console.WriteLine("archivexl\t" + from.HasArchiveXL);
        foreach (string folder in from.Active) Console.WriteLine("active\t" + folder);
        foreach (ModArchive mod in found) Console.WriteLine(mod.Path + "\t" + mod.Name);
        break;
    case "game-parts":
        // <game folder> <empty folder>: reads all files of the game and leaves the new game_parts.txt in the folder.
        Directory.CreateDirectory(Path.Combine(args[2], "mod_scanner"));
        MaleNpcBodies.Finder.Run(args[1], new string[0], new string[0], new string[0], new MaleNpcBodies.Chosen(), Path.Combine(args[2], "result.archive"), Path.Combine(args[2], "bodies.txt"),
            Path.Combine(args[2], "clothes.txt"), Console.WriteLine, true, false);
        break;
    case "scan":
        // <list from "list"> <folder for the result> [<file for the times> [<request with clothes>]]
        string[] wants = args.Length > 4 ? File.ReadAllLines(args[4]) : new string[0];
        var rows = File.ReadAllLines(args[1]).Select(l => l.Split('\t')).ToList();
        var mods = rows.Skip(2).Where(r => r[0] != "active").ToList();
        var lines = new List<string>();
        if (int.TryParse(Environment.GetEnvironmentVariable("SCANNER_THREADS"), out int threads)) MaleNpcBodies.Work.Threads = threads;
        // When each line came, and the memory in use and in total at that time.
        var times = new List<string>();
        Directory.CreateDirectory(Path.Combine(args[2], "mod_scanner"));
        var watch = Stopwatch.StartNew();
        MaleNpcBodies.Finder.Run(rows[0][1], rows.Where(r => r[0] == "active").Select(r => r[1]).ToArray(), mods.Select(r => r[0]).ToArray(), mods.Select(r => r[1]).ToArray(),
            MaleNpcBodies.Chosen.From(Entries(wants, "clothes"), Entries(wants, "pair")),
            Path.Combine(args[2], "result.archive"), Path.Combine(args[2], "bodies.txt"), Path.Combine(args[2], "clothes.txt"), line =>
            {
                lines.Add(line);
                times.Add($"{watch.Elapsed.TotalSeconds,6:0.0} s {GC.GetTotalMemory(false) >> 20,5} MB {Environment.WorkingSet >> 20,5} MB  {line}");
            }, false, rows[1][1] == "True");
        File.WriteAllLines(Path.Combine(args[2], "log.txt"), lines);
        if (args.Length > 3) File.WriteAllLines(args[3], times);
        Console.WriteLine($"{watch.Elapsed.TotalSeconds:0.0} s, {Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds:0} s of processor time on {MaleNpcBodies.Work.Threads} threads, at most {Process.GetCurrentProcess().PeakWorkingSet64 >> 20} MB");
        break;
    case "clothes":
        // <list from "list"> <result folder of a scan> <empty folder> <request as the menu writes it>
        var table = File.ReadAllLines(args[1]).Select(l => l.Split('\t')).ToList();
        var from2 = table.Skip(2).Where(r => r[0] != "active").ToList();
        string[] chosen = File.ReadAllLines(args[4]);
        var timer = Stopwatch.StartNew();
        Directory.CreateDirectory(args[3]);
        Console.WriteLine(MaleNpcBodies.Finder.RunClothes(table[0][1], from2.Select(r => r[0]).ToArray(), from2.Select(r => r[1]).ToArray(), Path.Combine(args[2], "result.archive"),
            Path.Combine(args[2], "bodies.txt"), MaleNpcBodies.Chosen.From(Entries(chosen, "clothes"), Entries(chosen, "pair")), Path.Combine(args[3], "result.archive"), Path.Combine(args[3], "bodies.txt"),
            Path.Combine(args[3], "clothes.txt"), Console.WriteLine, table[1][1] == "True") + " pieces in the archive");
        Console.WriteLine($"{timer.Elapsed.TotalSeconds:0.0} s, at most {Process.GetCurrentProcess().PeakWorkingSet64 >> 20} MB");
        break;
    case "shrink":
        // <game folder> <result folder of a scan> <empty folder> <request as the menu writes it, or "all" or "none">
        string[] listed = File.ReadAllLines(Path.Combine(args[2], "bodies.txt"));
        IEnumerable<string> Asked(string key) => File.ReadAllLines(args[4]).Where(l => l.StartsWith(key + "=")).Select(l => l.Substring(key.Length + 1));
        IEnumerable<string> All(string kinds, int field) => listed.Select(l => l.Split('\t')).Where(f => kinds.Contains(f[0])).Select(f => f[field]);
        var wanted = new MaleNpcBodies.Wanted();
        if (args[4] == "all") wanted = new MaleNpcBodies.Wanted { Bodies = All("BS", 1).ToHashSet(), Models = All("G", 2).ToHashSet(), Pants = All("W", 1).ToHashSet(), Clothes = All("O", 1).ToHashSet() };
        else if (args[4] != "none") wanted = new MaleNpcBodies.Wanted { Bodies = Asked("body").ToHashSet(), Models = Asked("model").ToHashSet(), Pants = Asked("pants").ToHashSet(),
            Clothes = MaleNpcBodies.Chosen.From(Asked("clothes"), new string[0]).Pieces.Keys.ToHashSet() };
        var clock = Stopwatch.StartNew();
        Directory.CreateDirectory(args[3]);
        Console.WriteLine(MaleNpcBodies.Shrinker.Run(args[1], Path.Combine(args[2], "result.archive"), Path.Combine(args[2], "bodies.txt"), wanted,
            Path.Combine(args[3], "result.archive"), Path.Combine(args[3], "bodies.txt"), Console.WriteLine) + " entries removed");
        Console.WriteLine($"{clock.Elapsed.TotalSeconds:0.0} s, at most {Process.GetCurrentProcess().PeakWorkingSet64 >> 20} MB");
        break;
    default:
        Console.Error.WriteLine("folders, start, resolve, rules, names, ask, list, scan, clothes, shrink or game-parts");
        return 1;
}
return 0;
