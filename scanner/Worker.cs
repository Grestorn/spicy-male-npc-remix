// Waits for a request of the menu, scans in the background and reports in a status file. The menu and this DLL only share files.
// It never writes outside of the mod's own folder and the game's archive folder, and a request cannot name a place to write to.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Text;
using System.Threading;
using MaleNpcBodies;

namespace SpicyScanner
{
    class Worker
    {
        readonly string game, folder, archive, list, nextArchive, nextList, clothes;
        readonly ManualResetEventSlim stop = new ManualResetEventSlim();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly object writing = new object();
        Thread thread, pulse;
        volatile string[] waiting;
        volatile string id = "", task = "", phase = "ready", message = "", last = "", installed = "nothing new";
        // The folders of the mod managers, as lines of the status.
        volatile string[] found = new string[0];
        int beat;
        // Up to 1.0.1 the scanner was a download of its own. It still runs if it was not uninstalled, so the request and the status have
        // other names than before: it gets no requests and does not write into this status.
        bool isOldInstalled;

        public Worker(string game)
        {
            this.game = game;
            folder = Path.Combine(game, "bin\\x64\\plugins\\cyber_engine_tweaks\\mods\\spicy_male_npc_remix");
            archive = Path.Combine(game, "archive\\pc\\mod", Mods.Result);
            list = Path.Combine(folder, "bodies.txt");
            // The game keeps its archives open while it runs, so a new one waits for the next start, together with its list.
            nextArchive = archive + ".next";
            nextList = Path.Combine(folder, "bodies.next.txt");
            // What could be copied, not what is in the archive. So it needs no restart.
            clothes = Path.Combine(folder, "clothes.txt");
        }

        // Runs while the game loads its plugins, before it opens its archives and before the menu reads the list.
        public void Start()
        {
            // Without the mod itself there is nothing to do.
            if (!File.Exists(Path.Combine(folder, "init.lua"))) return;
            isOldInstalled = File.Exists(Path.Combine(game, "red4ext\\plugins\\SpicyMaleNpcScanner\\SpicyMaleNpcScanner.dll"));
            Trim();
            Log("---- The game was started. Scanner " + typeof(Worker).Assembly.GetName().Version.ToString(3) + ", mod " + ModVersion() + ", game folder " + game);
            try { if (Install()) installed = "installed"; }
            catch (Exception e) { installed = "failed: " + e.Message; }
            Log("New archive: " + installed);
            if (isOldInstalled) Log("The old, separate scanner is still installed. It is not needed any more.");
            // A request from an earlier session is not meant any more.
            try { File.Delete(Path.Combine(folder, "scanner request.txt")); } catch (Exception e) { Log("Old request: " + e.Message); }
            thread = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Spicy scanner" };
            pulse = new Thread(Pulse) { IsBackground = true, Name = "Spicy scanner status" };
            thread.Start();
            pulse.Start();
        }

        string[] Unfinished() { return new[] { nextArchive + ".work", nextArchive + ".work.new", nextList + ".work", clothes + ".work" }; }

        // The list is always moved last. So an archive without a list was never completed, and a list without an archive belongs to
        // the one that is installed already.
        bool Install()
        {
            foreach (string rest in Unfinished()) Delete(rest);
            if (!File.Exists(nextList)) { Delete(nextArchive); return false; }
            if (File.Exists(nextArchive)) File.Move(nextArchive, archive, true);
            File.Move(nextList, list, true);
            return true;
        }

        // File.Delete fails if the folder is missing. Without any mods, the game has no folder for them.
        static void Delete(string file) { if (File.Exists(file)) File.Delete(file); }

        public void Stop()
        {
            if (thread == null) return;
            // In this order: a request that arrives now clears the second one, but then Loop sees the first.
            stop.Set();
            Work.IsCancelled = true;
            bool ended = thread.Join(3000) & pulse.Join(1000);
            Log(ended ? "Stopped" : "Stopped, but a thread is still busy");
        }

        // The only one that reads requests, so that "cancel" also arrives during the work.
        void Pulse()
        {
            string request = Path.Combine(folder, "scanner request.txt");
            for (int i = 0; !stop.Wait(250); i++)
            {
                try
                {
                    if (File.Exists(request))
                    {
                        string[] lines = File.ReadAllLines(request);
                        File.Delete(request);
                        Log("Request: " + string.Join(" | ", lines));
                        if (lines.FirstOrDefault() == "cancel") { if (waiting != null) Work.IsCancelled = true; }
                        else if (lines.FirstOrDefault() is "scan" or "shrink" or "clothes" && waiting == null) { Work.IsCancelled = false; waiting = lines; wake.Set(); }
                    }
                    if (i % 2 == 0) { beat++; Report(); }
                }
                catch (Exception e) { Log("Status: " + e.Message); }
            }
            wake.Set();
        }

        void Loop()
        {
            // The menu suggests these.
            try { found = ModFolders.Find(game)?.Folders.Select(f => "found=" + f.Manager + "\t" + f.Path).ToArray() ?? found; }
            catch (Exception e) { Log("Folders: " + e); }
            while (true)
            {
                wake.WaitOne();
                if (stop.IsSet) return;
                string[] request = waiting;
                task = request[0];
                id = Value(request, "id").FirstOrDefault() ?? "";
                message = last = "";
                Work.Stage = "";
                phase = "scanning";
                string end;
                try { message = task == "shrink" ? Shrink(request) : Scan(request); end = "done"; }
                catch (OperationCanceledException) { end = "cancelled"; }
                catch (Exception e) { message = e.Message; end = "failed"; Log(e.ToString()); }
                Log(end + ": " + message);
                foreach (string rest in Unfinished())
                    try { Delete(rest); } catch (Exception e) { Log(e.Message); }
                // The game needs the memory more than this does.
                GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
                // In this order: as soon as the menu sees the end, it may ask for the next scan.
                waiting = null;
                phase = end;
            }
        }

        static IEnumerable<string> Value(string[] request, string key) { return request.Where(l => l.StartsWith(key + "=")).Select(l => l.Substring(key.Length + 1)); }

        // Also for "clothes", which only changes the clothes in the installed archive.
        string Scan(string[] request)
        {
            bool isScan = task == "scan";
            if (!isScan)
            {
                if (!File.Exists(archive) || !File.Exists(list)) throw new Exception("there is no scan yet to add clothes to");
                CheckNothingWaits();
            }
            Rules.Load(Path.Combine(folder, "mod_scanner\\scan_rules.txt"));
            Installation place = ModFolders.Find(game);
            if (place == null) throw new Exception("The game was not found in " + game);
            var folders = new List<string>();
            foreach (string text in Value(request, "folder"))
            {
                string path = ModFolders.Resolve(text, game, out string problem);
                if (path == null) throw new Exception(text + ": " + problem);
                if (!folders.Contains(path, StringComparer.OrdinalIgnoreCase)) folders.Add(path);
            }
            var watch = Stopwatch.StartNew();
            Log("---- " + (isScan ? "Scan" : "Clothes") + ". Windows " + Environment.OSVersion.Version + ", " + Environment.ProcessorCount + " processor threads, " + Work.Threads + " used, ArchiveXL " + (place.HasArchiveXL ? "installed" : "not installed"));
            foreach (StagingFolder one in place.Folders) Log("Mod manager: " + one.Manager + ", " + one.Path + (folders.Contains(one.Path, StringComparer.OrdinalIgnoreCase) ? "" : "  (switched off in the menu)"));
            if (place.Folders.Count == 0) Log("Mod manager: none found");
            foreach (string one in place.Active) Log("The game loads archives from: " + one);
            Action<string> log = line => { last = line.Trim(); Log(line); };
            List<ModArchive> mods = Mods.Collect(game, place, folders, log);
            string[] paths = mods.Select(m => m.Path).ToArray(), names = mods.Select(m => m.Name).ToArray();
            Chosen chosen = Chosen.From(Value(request, "clothes"), Value(request, "pair"));
            int count = isScan
                ? Finder.Run(game, place.Active.ToArray(), paths, names, chosen, nextArchive + ".work", nextList + ".work", clothes + ".work", log, false, place.HasArchiveXL)
                : Finder.RunClothes(game, paths, names, archive, list, chosen, nextArchive + ".work", nextList + ".work", clothes + ".work", log, place.HasArchiveXL);
            Work.Check();
            if (File.Exists(clothes + ".work")) File.Move(clothes + ".work", clothes, true);
            bool isReady = File.Exists(nextList + ".work");
            if (isReady) Offer();
            Log("It took " + (int)watch.Elapsed.TotalSeconds + " seconds.");
            return isReady ? "restart\t" + count : "nothing\t0";
        }

        // The new archive waits for the next start. In this order, see Install.
        void Offer()
        {
            File.Delete(nextList);
            File.Move(nextArchive + ".work", nextArchive, true);
            File.Move(nextList + ".work", nextList);
        }

        // The choice was made from the list that is installed now.
        void CheckNothingWaits() { if (File.Exists(nextList)) throw new Exception("a new archive is already waiting, restart the game first"); }

        // Only what the menu names stays in the archive. Never a part of a scan: the user decides after seeing the men.
        string Shrink(string[] request)
        {
            if (!File.Exists(archive) || !File.Exists(list)) throw new Exception("there is no scan to take something from");
            CheckNothingWaits();
            var wanted = new Wanted { Bodies = Value(request, "body").ToHashSet(), Models = Value(request, "model").ToHashSet(), Pants = Value(request, "pants").ToHashSet(),
                Clothes = Chosen.From(Value(request, "clothes"), new string[0]).Pieces.Keys.ToHashSet() };
            Log("---- Shrink");
            int removed = Shrinker.Run(game, archive, list, wanted, nextArchive + ".work", nextList + ".work", line => { last = line.Trim(); Log(line); });
            Work.Check();
            if (removed == 0) return "same\t0";
            Offer();
            return "restart\t" + removed;
        }

        void Report()
        {
            var lines = new List<string> { "beat=" + beat, "task=" + task, "id=" + id, "phase=" + phase, "stage=" + Work.Stage, "current=" + Work.Current, "total=" + Work.Total,
                "last=" + last, "message=" + message, "installed=" + installed, "old=" + (isOldInstalled ? 1 : 0), "next=" + (File.Exists(nextList) ? 1 : 0),
                // The list keeps its time when it is moved, so this is when the installed scan was made.
                "scanned=" + (File.Exists(list) ? File.GetLastWriteTime(list).ToString("yyyy-MM-dd HH:mm") : ""),
                "size=" + (File.Exists(archive) ? new FileInfo(archive).Length / 1000000 : 0) };
            lines.AddRange(found);
            string file = Path.Combine(folder, "scanner status.txt");
            // Messages can contain line breaks, which would start another entry.
            File.WriteAllLines(file + ".new", lines.Select(l => l.Replace('\r', ' ').Replace('\n', ' ')));
            // The menu may be reading the old one at this moment.
            for (int attempt = 1; ; attempt++)
            {
                try { File.Move(file + ".new", file, true); return; }
                catch (Exception e) when (attempt < 10 && (e is IOException || e is UnauthorizedAccessException)) { Thread.Sleep(10); }
            }
        }

        string ModVersion()
        {
            try { return File.ReadLines(Path.Combine(folder, "CHANGELOG.md")).First(l => l.StartsWith("## ")).Substring(3); }
            catch { return "unknown"; }
        }

        // Every scan is followed by a restart, so the log has to outlive it. Only the oldest part goes when it gets long.
        void Trim()
        {
            try
            {
                string file = Path.Combine(folder, "scanner.log");
                if (!File.Exists(file) || new FileInfo(file).Length < 2000000) return;
                string[] lines = File.ReadAllLines(file);
                File.WriteAllLines(file, lines.Skip(lines.Length / 2));
            }
            catch { }
        }

        void Log(string line)
        {
            try
            {
                string file = Path.Combine(folder, "scanner.log"), text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + line + "\r\n";
                lock (writing) File.AppendAllText(file, text);
            }
            catch { }
        }
    }
}
