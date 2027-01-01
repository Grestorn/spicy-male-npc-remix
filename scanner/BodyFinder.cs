// Finds male bodies and skins in body mods and copies them to paths of their own, so NPCs can use them while V stays unchanged.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MaleNpcBodies
{
    // What the scanner knows about other mods, from scan_rules.txt. That file explains each keyword. There are no values in the
    // program to fall back on: without the file, or with one it does not understand, it does not scan.
    public class Rules
    {
        const int Format = 2;

        public class Model { public string Path, Name, Colours; }
        public class Installed { public string Name, File, Skins; public string[] Variants; public List<Size> Sizes = new List<Size>(); }
        public class Size { public string Name, Path, Id; }
        public class Item { public Regex Path; public string Id, Mod; }

        static Rules current;
        public static Rules Current { get { if (current == null) throw new Exception("scan_rules.txt was not read."); return current; } }

        public readonly List<KeyValuePair<Regex, string>> DownloadNames = new List<KeyValuePair<Regex, string>>(), ModNames = new List<KeyValuePair<Regex, string>>(),
            SameTextures = new List<KeyValuePair<Regex, string>>();
        public readonly List<Regex> SkinTextures = new List<Regex>();
        public readonly List<string> Bodies = new List<string>(), JointWords = new List<string>(), FileWords = new List<string>(), WomanWords = new List<string>(), ManWords = new List<string>();
        public readonly List<Item> Pants = new List<Item>();
        // The parts of the body a tag of an item hides, as bits. Joints of clothes that NPCs have beside those of their body.
        public readonly Dictionary<string, int> HideTags = new Dictionary<string, int>();
        public readonly List<Regex> ClothesJoints = new List<Regex>();
        // Materials of the game that are see-through.
        public readonly List<Regex> SeeThrough = new List<Regex>();
        public readonly List<Model> Models = new List<Model>();
        public readonly List<Installed> InstalledMods = new List<Installed>();
        readonly Dictionary<string, float> limits = new Dictionary<string, float>();

        public float Limit(string name)
        {
            float value;
            if (!limits.TryGetValue(name, out value)) throw new Exception("scan_rules.txt has no limit \"" + name + "\".");
            return value;
        }

        // Does this file belong to the body's own skin?
        public bool IsSkinTexture(string path) { return SkinTextures.Any(t => t.IsMatch(path)); }

        public static void Load(string file)
        {
            current = null;
            if (!File.Exists(file)) throw new Exception("scan_rules.txt is missing. Please install the mod again.");
            var rules = new Rules();
            bool hasFormat = false;
            int number = 0;
            foreach (string line in File.ReadAllLines(file))
            {
                number++;
                if (line == "" || line[0] == '#') continue;
                string[] f = line.Split('\t');
                if (!hasFormat)
                {
                    int format;
                    if (f[0] != "format" || f.Length != 2 || !int.TryParse(f[1], out format)) throw new Exception("scan_rules.txt is damaged. Please install the mod again.");
                    if (format > Format) throw new Exception("This version of the mod needs a newer version of the scanner.");
                    if (format < Format) throw new Exception("This version of the scanner needs a newer version of the mod.");
                    hasFormat = true;
                    continue;
                }
                try { rules.Add(f); }
                catch (Exception e) { throw new Exception("scan_rules.txt, line " + number + ": " + e.Message); }
            }
            if (!hasFormat || rules.Bodies.Count == 0) throw new Exception("scan_rules.txt is damaged. Please install the mod again.");
            foreach (string limit in new[] { "penis pieces", "penis points", "penis size", "penis lowest top", "penis highest base", "penis highest base in mods", "big men gap", "skin files",
                "pants too deep", "pants noticeable", "clothes room", "clothes inside", "clothes too deep", "legs over shoes", "shoe edge" }) rules.Limit(limit);
            current = rules;
        }

        static Regex Pattern(string text) { return new Regex(text, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2)); }

        void Add(string[] f)
        {
            var counts = new Dictionary<string, int> { { "download name", 3 }, { "mod name", 3 }, { "skin texture", 2 }, { "same texture", 3 }, { "body", 2 }, { "pants", 4 }, { "joint word", 2 },
                { "file word", 2 }, { "hide tag", 3 }, { "clothes joint", 2 }, { "see-through material", 2 }, { "woman word", 2 }, { "man word", 2 }, { "model", 4 }, { "installed mod", 5 }, { "installed model", 5 }, { "limit", 3 } };
            int count;
            if (!counts.TryGetValue(f[0], out count)) throw new Exception("unknown keyword \"" + f[0] + "\"");
            if (f.Length != count) throw new Exception("\"" + f[0] + "\" needs " + (count - 1) + " values");
            switch (f[0])
            {
                case "download name": DownloadNames.Add(new KeyValuePair<Regex, string>(Pattern(f[1]), f[2])); break;
                case "mod name": ModNames.Add(new KeyValuePair<Regex, string>(Pattern(f[1]), f[2])); break;
                case "skin texture": SkinTextures.Add(Pattern(f[1])); break;
                case "same texture": SameTextures.Add(new KeyValuePair<Regex, string>(Pattern(f[1]), f[2])); break;
                case "body": Bodies.Add(f[1]); break;
                case "pants": Pants.Add(new Item { Path = Pattern(f[1]), Id = f[2], Mod = f[3] }); break;
                case "hide tag": HideTags[f[1]] = f[2].Split(',').Sum(part => 1 << int.Parse(part)); break;
                case "clothes joint": ClothesJoints.Add(Pattern(f[1])); break;
                case "see-through material": SeeThrough.Add(Pattern(f[1])); break;
                case "joint word": JointWords.Add(f[1]); break;
                case "file word": FileWords.Add(f[1]); break;
                case "woman word": WomanWords.Add(f[1]); break;
                case "man word": ManWords.Add(f[1]); break;
                case "model":
                    if (f[3].Split(',').Length != 6) throw new Exception("a model needs six colours");
                    Models.Add(new Model { Path = f[1], Name = f[2], Colours = f[3] });
                    break;
                case "installed mod": InstalledMods.Add(new Installed { Name = f[1], File = f[2], Skins = f[3], Variants = f[4].Split('|') }); break;
                case "installed model": InstalledMods.Single(m => m.Name == f[1]).Sizes.Add(new Size { Name = f[2], Path = f[3], Id = f[4] }); break;
                case "limit": limits[f[1]] = float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture); break;
            }
        }
    }

    // Independent calculations on several threads, behind the game in priority. The results keep the order of the items.
    public static class Work
    {
        // The game and the rest of the computer keep at least half. More than eight gain next to nothing.
        public static int Threads = Math.Max(1, Math.Min(8, Environment.ProcessorCount / 2));
        // Stays set until the next scan: one bad mod must not stop the scan, so many places catch every error, this one as well.
        // Reading any file then fails, so the scan runs out quickly. Before it writes something it checks once more.
        public static volatile bool IsCancelled;
        // What the menu shows as progress.
        public static volatile string Stage = "";
        public static volatile int Current, Total;

        public static void Begin(string stage, int total) { Check(); Current = 0; Total = total; Stage = stage; }

        public static void Check() { if (IsCancelled) throw new OperationCanceledException(); }

        public static R[] Map<T, R>(IList<T> items, Func<T, R> calculate)
        {
            var results = new R[items.Count];
            var errors = new Exception[items.Count];
            int next = -1;
            System.Threading.ThreadStart run = () =>
            {
                for (int i; (i = System.Threading.Interlocked.Increment(ref next)) < results.Length;)
                    try { Check(); results[i] = calculate(items[i]); }
                    catch (Exception e) { errors[i] = e; }
            };
            var threads = Enumerable.Range(0, Math.Min(Threads, results.Length)).Select(_ => new System.Threading.Thread(run)
                { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }).ToList();
            foreach (var thread in threads) thread.Start();
            foreach (var thread in threads) thread.Join();
            Exception first = errors.FirstOrDefault(e => e != null);
            if (first is OperationCanceledException) throw first;
            if (first != null) throw new Exception(first.Message, first);
            return results;
        }
    }

    // The lists have one entry per line, with tabs between its fields. Names come from the files of mods and can contain anything.
    public static class Row
    {
        public static string Of(params object[] fields) { return string.Join("\t", fields.Select(f => Clean(f?.ToString() ?? ""))); }
        public static string Clean(string text) { return text.Any(char.IsControl) ? new string(text.Select(c => char.IsControl(c) ? ' ' : c).ToArray()) : text; }
    }

    // The compression library that ships with the game. It is the copy the game itself uses, with the game's functions for memory. In game
    // 2.5 these stop the game when they are called, so the library always gets all the memory it needs from here.
    public static class Oodle
    {
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string path);
        [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr module, string name);
        delegate long Decompress(byte[] source, long size, byte[] target, long targetSize, int fuzz, int crc, int verbose,
            IntPtr a, long b, IntPtr c, IntPtr d, IntPtr memory, long memorySize, int thread);
        delegate long Compress(int codec, byte[] source, long size, byte[] target, int level, IntPtr a, IntPtr b, IntPtr c, IntPtr memory, long memorySize);
        delegate int MemoryNeeded(int codec, long size);
        static int unpackMemory;
        static Decompress decompress;
        static Compress compress;

        public static void Load(string game)
        {
            string library = Directory.GetFiles(Path.Combine(game, "bin\\x64"), "oo2ext_*_win64.dll").FirstOrDefault();
            IntPtr module = library == null ? IntPtr.Zero : LoadLibrary(library);
            if (module == IntPtr.Zero) throw new Exception("The game's Oodle library was not found in bin\\x64.");
            decompress = (Decompress)Marshal.GetDelegateForFunctionPointer(GetProcAddress(module, "OodleLZ_Decompress"), typeof(Decompress));
            compress = (Compress)Marshal.GetDelegateForFunctionPointer(GetProcAddress(module, "OodleLZ_Compress"), typeof(Compress));
            // For every codec and every size.
            unpackMemory = ((MemoryNeeded)Marshal.GetDelegateForFunctionPointer(GetProcAddress(module, "OodleLZDecoder_MemorySizeNeeded"), typeof(MemoryNeeded)))(-1, -1);
            if (unpackMemory <= 0) throw new Exception("The game's Oodle library does not say how much memory it needs.");
        }

        // The library has no function that tells this. Measured with version 7 and level 4: up to 1 MB, and a table of about four times the
        // size of the data, a power of two and at most 64 MB. With less than it needs, the library would ask the game.
        static long PackMemory(long size) { return (4L << 20) + Math.Min(64L << 20, (long)System.Numerics.BitOperations.RoundUpToPowerOf2((ulong)size * 4)); }

        public static byte[] Unpack(byte[] data, int size)
        {
            if (data.Length == size || data.Length < 8 || BitConverter.ToUInt32(data, 0) != 0x4B52414B) return data;
            var body = new byte[data.Length - 8];
            Buffer.BlockCopy(data, 8, body, 0, body.Length);
            var target = new byte[size + 64];
            IntPtr memory = Marshal.AllocHGlobal(unpackMemory);
            try
            {
                if (decompress(body, body.Length, target, size, 1, 0, 0, IntPtr.Zero, 0, IntPtr.Zero, IntPtr.Zero, memory, unpackMemory, 3) != size)
                    throw new Exception("A file could not be unpacked.");
            }
            finally { Marshal.FreeHGlobal(memory); }
            Array.Resize(ref target, size);
            return target;
        }

        public static byte[] Pack(byte[] data)
        {
            var target = new byte[data.Length + 65536];
            long written, memorySize = PackMemory(data.Length);
            IntPtr memory = Marshal.AllocHGlobal((IntPtr)memorySize);
            try { written = compress(8, data, data.Length, target, 4, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, memory, memorySize); }
            finally { Marshal.FreeHGlobal(memory); }
            if (written <= 0) throw new Exception("A file could not be packed.");
            var result = new byte[written + 8];
            BitConverter.GetBytes(0x4B52414Bu).CopyTo(result, 0);
            BitConverter.GetBytes(data.Length).CopyTo(result, 4);
            Buffer.BlockCopy(target, 0, result, 8, (int)written);
            return result;
        }
    }

    // A part of a file as it is stored, mostly packed. A large part of an archive is only read when it is needed, each time anew:
    // the result has more than a gigabyte of textures, which must not all be in memory while the game runs.
    public class Segment
    {
        const int Large = 65536;
        byte[] data;
        readonly string archive;
        readonly long position;
        readonly int length;
        public int Size;

        public Segment() { }
        public Segment(string archive, Stream source, long position, int length, int size)
        {
            this.archive = archive; this.position = position; this.length = length; Size = size;
            if (position < 0 || length < 0 || position + length > source.Length) throw new Exception("damaged archive");
            if (length <= Large) data = Read(source);
        }

        public int Length { get { return data != null ? data.Length : length; } }

        public byte[] Data
        {
            set { data = value; }
            get
            {
                if (data != null || archive == null) return data;
                using (var source = File.Open(archive, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return Read(source);
            }
        }

        byte[] Read(Stream source)
        {
            var result = new byte[length];
            source.Position = position;
            for (int done = 0; done < length;)
            {
                int read = source.Read(result, done, length - done);
                if (read == 0) throw new Exception("damaged archive");
                done += read;
            }
            return result;
        }
    }

    public class StoredFile { public long Time; public uint Inline; public byte[] Digest; public List<Segment> Segments; }

    public class GameArchive
    {
        public string FilePath, Name;
        readonly Dictionary<ulong, int> positions = new Dictionary<ulong, int>();
        readonly byte[] index;
        readonly int count;
        // The same for every copy of this archive, whatever it is called and wherever it is.
        public string Contents { get { using (var sha = SHA1.Create()) return BitConverter.ToString(sha.ComputeHash(index)); } }
        public ICollection<ulong> Hashes { get { return positions.Keys; } }

        public GameArchive(string path, string name)
        {
            FilePath = path;
            Name = name;
            using (var source = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new BinaryReader(source))
            {
                if (reader.ReadUInt32() != 0x52414452) throw new Exception("not an archive of the game");
                reader.ReadUInt32();
                long position = reader.ReadInt64();
                int size = reader.ReadInt32();
                if (position < 0 || size < 28 || position + size > source.Length) throw new Exception("damaged archive");
                source.Position = position;
                index = reader.ReadBytes(size);
            }
            count = BitConverter.ToInt32(index, 16);
            int segments = BitConverter.ToInt32(index, 20);
            if (count < 0 || segments < 0 || 28L + 56L * count + 16L * segments > index.Length) throw new Exception("damaged archive");
            for (int i = 0; i < count; i++) positions[BitConverter.ToUInt64(index, 28 + 56 * i)] = 28 + 56 * i;
        }

        public bool Has(string path) { return positions.ContainsKey(Hash.Path(path)); }
        public bool Has(ulong hash) { return positions.ContainsKey(hash); }

        // Entries that could be a mesh: a few segments, a header of moderate size. Textures are usually one segment.
        public List<ulong> MeshCandidates()
        {
            var found = new List<ulong>();
            for (int i = 0; i < count; i++)
            {
                int at = 28 + 56 * i;
                int first = BitConverter.ToInt32(index, at + 20), last = BitConverter.ToInt32(index, at + 24);
                if (first < 0 || last < first + 2L || last > first + 8L) continue;
                long segment = 28 + 56L * count + 16L * first;
                if (segment + 16 > index.Length) continue;
                int size = BitConverter.ToInt32(index, (int)segment + 12);
                if (size < 1000 || size > 400000) continue;
                found.Add(BitConverter.ToUInt64(index, at));
            }
            return found;
        }

        // Entries that could describe what an item consists of: small, with at least one more segment.
        public List<ulong> EntityCandidates()
        {
            var found = new List<ulong>();
            for (int i = 0; i < count; i++)
            {
                int at = 28 + 56 * i, first = BitConverter.ToInt32(index, at + 20), last = BitConverter.ToInt32(index, at + 24);
                long segment = 28 + 56L * count + 16L * first;
                if (first < 0 || last < first + 2L || last > first + 4L || segment + 16 > index.Length || BitConverter.ToInt32(index, (int)segment + 12) > 100000) continue;
                found.Add(BitConverter.ToUInt64(index, at));
            }
            return found;
        }

        // What kind of file this is, "CMesh" for example, or null. Only its small first part is read. Mods with 4K textures have
        // thousands of files that could be anything by their size, and unpacking them as a whole takes minutes.
        public string TypeOf(ulong hash)
        {
            Segment main = Read(hash, true).Segments[0];
            byte[] data = Oodle.Unpack(main.Data, main.Size);
            if (data.Length < 160 || BitConverter.ToUInt32(data, 0) != 0x57325243) return null;
            var resource = new Resource(data);
            return resource.ExportCount == 0 ? null : resource.ExportType(0);
        }

        public StoredFile Read(ulong hash, bool onlyFirst = false)
        {
            Work.Check();
            int at = positions[hash];
            var file = new StoredFile { Time = BitConverter.ToInt64(index, at + 8), Inline = BitConverter.ToUInt32(index, at + 16),
                Digest = index.Skip(at + 36).Take(20).ToArray(), Segments = new List<Segment>() };
            int first = BitConverter.ToInt32(index, at + 20), last = BitConverter.ToInt32(index, at + 24);
            if (onlyFirst) last = Math.Min(last, first + 1);
            using (var source = File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                for (int i = first; i < last; i++)
                {
                    int segment = 28 + 56 * count + 16 * i;
                    file.Segments.Add(new Segment(FilePath, source, BitConverter.ToInt64(index, segment), BitConverter.ToInt32(index, segment + 8), BitConverter.ToInt32(index, segment + 12)));
                }
            return file;
        }

        public static void Write(string target, SortedDictionary<ulong, StoredFile> files)
        {
            const int page = 4096;
            using (var output = File.Create(target))
            {
                output.Write(new byte[0xAC], 0, 0xAC);
                var entries = new MemoryStream();
                var segments = new MemoryStream();
                var entry = new BinaryWriter(entries);
                var segment = new BinaryWriter(segments);
                int total = 0;
                // The game looks files up by hash and expects them sorted.
                foreach (var file in files)
                {
                    Work.Check();
                    Work.Current++;
                    entry.Write(file.Key);
                    entry.Write(file.Value.Time);
                    entry.Write(file.Value.Inline);
                    entry.Write(total);
                    total += file.Value.Segments.Count;
                    entry.Write(total);
                    entry.Write(0L);
                    entry.Write(file.Value.Digest);
                    foreach (Segment part in file.Value.Segments)
                    {
                        byte[] data = part.Data;
                        segment.Write(output.Position);
                        segment.Write(data.Length);
                        segment.Write(part.Size);
                        output.Write(data, 0, data.Length);
                    }
                }
                Pad(output, page);
                var counted = new MemoryStream();
                var writer = new BinaryWriter(counted);
                writer.Write(files.Count);
                writer.Write(total);
                writer.Write(0);
                writer.Write(entries.ToArray());
                writer.Write(segments.ToArray());
                byte[] body = counted.ToArray();
                long position = output.Position;
                var final = new BinaryWriter(output);
                final.Write(8);
                final.Write(body.Length + 8);
                final.Write(Hash.Crc64(body));
                final.Write(body);
                int size = (int)(output.Position - position);
                Pad(output, page);
                long length = output.Position;
                output.Position = 0;
                final.Write(0x52414452u);
                final.Write(12);
                final.Write(position);
                final.Write(size);
                final.Write(0L);
                final.Write(0);
                final.Write(length);
            }
        }

        static void Pad(Stream output, int page)
        {
            int missing = (int)((page - output.Position % page) % page);
            output.Write(new byte[missing], 0, missing);
        }
    }

    public static class Hash
    {
        public static ulong Path(string path)
        {
            ulong hash = 0xCBF29CE484222325;
            unchecked { foreach (char c in path) hash = (hash ^ (byte)c) * 0x100000001B3; }
            return hash;
        }

        // The beginning of the paths of copies. It depends on the contents, one part after the other.
        public static string Folder(IEnumerable<byte[]> parts)
        {
            using (var sha = SHA1.Create())
            {
                foreach (byte[] part in parts) sha.TransformBlock(part, 0, part.Length, null, 0);
                sha.TransformFinalBlock(new byte[0], 0, 0);
                return "mnb\\" + BitConverter.ToString(sha.Hash, 0, 8).Replace("-", "").ToLowerInvariant();
            }
        }

        public static ulong Crc64(byte[] data)
        {
            var table = new ulong[256];
            for (ulong i = 0; i < 256; i++)
            {
                ulong value = i;
                for (int bit = 0; bit < 8; bit++) value = (value & 1) != 0 ? (value >> 1) ^ 0xC96C5795D7870F42 : value >> 1;
                table[i] = value;
            }
            ulong crc = ulong.MaxValue;
            foreach (byte b in data) crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
            return ~crc;
        }

        static readonly uint[] table32 = MakeTable32();
        static uint[] MakeTable32()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint value = i;
                for (int bit = 0; bit < 8; bit++) value = (value & 1) != 0 ? (value >> 1) ^ 0xEDB88320 : value >> 1;
                table[i] = value;
            }
            return table;
        }

        public static uint Crc32(byte[] data, int start, int length)
        {
            uint crc = uint.MaxValue;
            for (int i = start; i < start + length; i++) crc = table32[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            return ~crc;
        }
    }

    // The game's resource format, as far as it is needed here.
    public class Resource
    {
        public struct Field { public string Type; public int At; }

        public readonly byte[] Data;
        readonly int strings, exports;
        public readonly int ExportCount;
        readonly string[] names;

        public Resource(byte[] data)
        {
            Data = data;
            strings = Int(40);
            names = new string[Int(56)];
            for (int i = 0; i < names.Length; i++) names[i] = Text(Int(Int(52) + 8 * i));
            exports = Int(88);
            ExportCount = Int(92);
        }

        public int Int(int at) { return BitConverter.ToInt32(Data, at); }
        public float Float(int at) { return BitConverter.ToSingle(Data, at); }
        public string Name(int at) { return names[BitConverter.ToUInt16(Data, at)]; }
        // Paths of other files. References count from 1.
        public string Import(int number)
        {
            if (number < 1 || number > Int(68)) throw new Exception("It refers to a file that is not listed.");
            return Text(Int(Int(64) + 8 * (number - 1)));
        }
        string Text(int at)
        {
            int end = strings + at;
            while (Data[end] != 0) end++;
            return Encoding.UTF8.GetString(Data, strings + at, end - strings - at);
        }

        public string ExportType(int i) { return Name(exports + 24 * i); }
        public Dictionary<string, Field> Export(int i) { int at = Int(exports + 24 * i + 12); return Fields(ref at); }

        public Dictionary<string, Field> Fields(ref int at)
        {
            var fields = new Dictionary<string, Field>();
            at++;
            while (BitConverter.ToUInt16(Data, at) != 0)
            {
                // The size counts its own four bytes. With less, this would never come to an end.
                int size = Int(at + 4);
                if (size < 4) throw new Exception("damaged file");
                fields[Name(at)] = new Field { Type = Name(at + 2), At = at + 8 };
                at += 4 + size;
            }
            at += 2;
            return fields;
        }

        public Dictionary<string, Field> Inner(Dictionary<string, Field> fields, string name) { int at = fields[name].At; return Fields(ref at); }
    }

    public class Chunk { public int Level; public float[][] Vertices; public int Main; public int Cover; }

    public class Mesh
    {
        public readonly List<Chunk> Chunks = new List<Chunk>();
        public readonly List<string> Bones = new List<string>();
        public readonly List<string> Skins = new List<string>();
        // Names like "@context" are only completed by ArchiveXL while the game runs, for V's items.
        public static bool IsRealSkin(string name) { return !name.StartsWith("@") && !name.Contains("{") && !name.Contains(","); }
        // The colours a user can choose from. If there is only one, it may have no name.
        public List<string> Colours()
        {
            if (Skins.Count == 0 && appearances > 0) return new List<string> { "default" };
            return Skins.Where(IsRealSkin).ToList();
        }
        readonly bool isMesh;
        // Without joints it cannot follow a body: such a file only holds materials for others.
        public readonly bool HasJoints;
        readonly int appearances;
        // A morph target also holds points, but the game cannot show it as a mesh. Without an appearance there is no material.
        public bool IsUsable { get { return isMesh && appearances > 0; } }

        public Mesh(StoredFile file)
        {
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            byte[] vertices = Oodle.Unpack(file.Segments[PointSegment(file)].Data, file.Segments[PointSegment(file)].Size);
            byte[] data = resource.Data;
            isMesh = resource.ExportCount > 0 && resource.ExportType(0) == "CMesh";
            for (int i = 0; i < resource.ExportCount; i++)
            {
                string type = resource.ExportType(i);
                if (type != "CMesh" && type != "meshMeshAppearance" && type != "rendRenderMeshBlob") continue;
                var fields = resource.Export(i);
                if (type == "CMesh" && fields.ContainsKey("boneNames"))
                {
                    int at = fields["boneNames"].At;
                    for (int n = 0; n < resource.Int(at); n++) Bones.Add(resource.Name(at + 4 + 2 * n));
                }
                if (type == "meshMeshAppearance") appearances++;
                if (type == "meshMeshAppearance" && fields.ContainsKey("name")) Skins.Add(resource.Name(fields["name"].At));
                if (type != "rendRenderMeshBlob") continue;

                var header = resource.Inner(fields, "header");
                float[] scale = Vector(resource, header, "quantizationScale"), offset = Vector(resource, header, "quantizationOffset");
                int list = header["renderChunkInfos"].At, next = list + 4;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var info = resource.Fields(ref next);
                    var layout = resource.Inner(info, "chunkVertices");
                    int count = BitConverter.ToUInt16(data, info["numVertices"].At);
                    int start = resource.Int(layout["byteOffsets"].At + 4);
                    int stride = data[resource.Inner(layout, "vertexLayout")["slotStrides"].At + 4];
                    int width;
                    if (JointSlots(resource, layout, out width) > 0) HasJoints = true;
                    var chunk = new Chunk { Level = info.ContainsKey("lodMask") ? data[info["lodMask"].At] : 1, Vertices = new float[count][] };
                    for (int v = 0; v < count; v++)
                    {
                        var point = new float[3];
                        for (int axis = 0; axis < 3; axis++)
                            point[axis] = BitConverter.ToInt16(vertices, start + stride * v + 2 * axis) / 32767f * scale[axis] + offset[axis];
                        chunk.Vertices[v] = point;
                    }
                    Chunks.Add(chunk);
                }
            }
        }

        // The largest part that is not a resource of its own. In a small mesh the materials can be larger than the points.
        public static int PointSegment(StoredFile file)
        {
            return Enumerable.Range(1, file.Segments.Count - 1).OrderByDescending(i => file.Segments[i].Size).First(i =>
            {
                byte[] data = Oodle.Unpack(file.Segments[i].Data, file.Segments[i].Size);
                return data.Length < 4 || BitConverter.ToUInt32(data, 0) != 0x57325243;
            });
        }

        // How many joints a point can have. The point takes 8 bytes, then come all joints, then all weights, one byte each.
        public static int JointSlots(Resource resource, Dictionary<string, Resource.Field> layout, out int stride)
        {
            var format = resource.Inner(layout, "vertexLayout");
            stride = resource.Data[format["slotStrides"].At + 4];
            int slots = 0, element = format["elements"].At + 4;
            for (int e = resource.Int(element - 4); e > 0; e--)
            {
                var field = resource.Fields(ref element);
                if (field.ContainsKey("usage") && resource.Name(field["usage"].At) == "PS_SkinIndices") slots += 4;
            }
            return slots;
        }

        // The joints that points really hang on. A mesh can name more than it uses.
        public static HashSet<string> UsedJoints(StoredFile file)
        {
            var bones = new Mesh(file).Bones;
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            int segment = PointSegment(file);
            byte[] points = Oodle.Unpack(file.Segments[segment].Data, file.Segments[segment].Size);
            var used = new HashSet<string>();
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "rendRenderMeshBlob") continue;
                int list = resource.Inner(resource.Export(i), "header")["renderChunkInfos"].At, next = list + 4;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var info = resource.Fields(ref next);
                    var layout = resource.Inner(info, "chunkVertices");
                    int count = BitConverter.ToUInt16(resource.Data, info["numVertices"].At);
                    int start = resource.Int(layout["byteOffsets"].At + 4), stride;
                    int slots = JointSlots(resource, layout, out stride);
                    for (int v = 0; v < count; v++)
                        for (int joint = 0; joint < slots; joint++)
                        {
                            int at = start + stride * v + 8 + joint;
                            if (points[at + slots] == 0) continue;
                            if (points[at] >= bones.Count) throw new Exception("unknown layout of its points");
                            used.Add(bones[points[at]]);
                        }
                }
            }
            return used;
        }

        // V's penis hangs on joints that NPCs do not have. Points on such a joint would lie on the floor between the feet, so
        // they follow the hips instead. Meshes that need no change are returned as they are.
        public static StoredFile OnJointsOf(HashSet<string> npc, StoredFile file)
        {
            var bones = new Mesh(file).Bones;
            int hips = bones.IndexOf("Hips");
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            int segment = PointSegment(file);
            byte[] points = (byte[])Oodle.Unpack(file.Segments[segment].Data, file.Segments[segment].Size).Clone();
            bool changed = false;
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "rendRenderMeshBlob") continue;
                int list = resource.Inner(resource.Export(i), "header")["renderChunkInfos"].At, next = list + 4;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var info = resource.Fields(ref next);
                    var layout = resource.Inner(info, "chunkVertices");
                    int count = BitConverter.ToUInt16(resource.Data, info["numVertices"].At);
                    int start = resource.Int(layout["byteOffsets"].At + 4), stride;
                    int slots = JointSlots(resource, layout, out stride);
                    for (int v = 0; v < count; v++)
                        for (int joint = 0; joint < slots; joint++)
                        {
                            int at = start + stride * v + 8 + joint;
                            if (points[at] >= bones.Count) { if (points[at + slots] > 0) throw new Exception("unknown layout of its points"); continue; }
                            if (npc.Contains(bones[points[at]])) continue;
                            if (hips < 0) throw new Exception("it is not attached to the hips");
                            points[at] = (byte)hips;
                            changed = true;
                        }
                }
            }
            return changed ? Copier.Replace(file, segment, points) : file;
        }

        static float[] Vector(Resource resource, Dictionary<string, Resource.Field> header, string name)
        {
            var fields = resource.Inner(header, name);
            return new[] { "X", "Y", "Z" }.Select(axis => fields.ContainsKey(axis) ? resource.Float(fields[axis].At) : 0f).ToArray();
        }
    }

    // The skin of an NPC around the groin, to tell which points of a penis stick out of it.
    // Triangles by their place seen from the front, so that not all of them have to be looked at for each point.
    public class TriangleGrid
    {
        const float Cell = 0.01f;
        // Entries in all cells together. Real meshes stay far below this.
        public const long Most = 10000000;
        static readonly List<float[][]> None = new List<float[][]>();
        // Nothing is looked up outside of this part around the hips, in cells. A single triangle of a mod can be any size.
        const int Side = 50, Low = 50, High = 150;
        readonly Dictionary<long, List<float[][]>> cells = new Dictionary<long, List<float[][]>>();

        // margin: a triangle is also found from this far beside it.
        public TriangleGrid(IEnumerable<float[][]> triangles, float margin)
        {
            long entries = 0;
            foreach (float[][] t in triangles)
            {
                int left = Number(Math.Min(t[0][0], Math.Min(t[1][0], t[2][0])) - margin), right = Number(Math.Max(t[0][0], Math.Max(t[1][0], t[2][0])) + margin);
                int low = Number(Math.Min(t[0][2], Math.Min(t[1][2], t[2][2])) - margin), high = Number(Math.Max(t[0][2], Math.Max(t[1][2], t[2][2])) + margin);
                left = Math.Max(left, -Side); right = Math.Min(right, Side);
                low = Math.Max(low, Low); high = Math.Min(high, High);
                if (left <= right && low <= high) entries += (long)(right - left + 1) * (high - low + 1);
                if (entries > Most) throw new Exception("its triangles are too large");
                for (int x = left; x <= right; x++)
                    for (int z = low; z <= high; z++)
                    {
                        List<float[][]> cell;
                        if (!cells.TryGetValue(Key(x, z), out cell)) cells[Key(x, z)] = cell = new List<float[][]>();
                        cell.Add(t);
                    }
            }
        }

        static int Number(float at) { return (int)Math.Floor(at / Cell); }
        static long Key(int x, int z) { return ((long)x << 32) ^ (uint)z; }

        public List<float[][]> At(float x, float z)
        {
            List<float[][]> cell;
            return cells.TryGetValue(Key(Number(x), Number(z)), out cell) ? cell : None;
        }
    }

    public class Groin
    {
        // Up to Near metres from the skin a point moves with it, from Far on with the hips only.
        const float Near = 0.004f, Far = 0.02f;
        readonly HashSet<string> joints;
        readonly float[] hips;
        readonly List<float[][]> skin;
        // For looking straight at the skin, and for everything up to Far away.
        readonly TriangleGrid ahead, around;
        // The pose of each joint the body was made in.
        readonly Dictionary<string, float[][]> pose = new Dictionary<string, float[][]>();

        public Groin(StoredFile body)
        {
            var mesh = new Mesh(body);
            joints = new HashSet<string>(mesh.Bones);
            hips = Hips(body, mesh);
            float[][][] poses = Poses(body, mesh);
            for (int b = 0; b < poses.Length; b++) pose[mesh.Bones[b]] = poses[b];
            skin = Triangles(body).Where(t => t.Any(p => Math.Abs(p[0]) < 0.15f && p[1] > -0.15f && p[2] > 0.75f && p[2] < 1.15f)).ToList();
            if (skin.Count == 0) throw new Exception("the skin of the game's body was not found");
            ahead = new TriangleGrid(skin, 0f);
            around = new TriangleGrid(skin, Far + 0.001f);
        }

        // Where the corners of the triangles are listed, for each part of the mesh. Two bytes each, Count of them.
        public class CornerList { public Chunk Chunk; public int Start, Count; }

        public static List<CornerList> Corners(StoredFile file, Mesh mesh)
        {
            var found = new List<CornerList>();
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "rendRenderMeshBlob") continue;
                var header = resource.Inner(resource.Export(i), "header");
                int indices = resource.Int(header["indexBufferOffset"].At), list = header["renderChunkInfos"].At, next = list + 4;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var info = resource.Fields(ref next);
                    var place = resource.Inner(info, "chunkIndices");
                    found.Add(new CornerList { Chunk = mesh.Chunks[found.Count], Count = resource.Int(info["numIndices"].At),
                        Start = indices + (place.ContainsKey("teOffset") ? resource.Int(place["teOffset"].At) : 0) });
                }
            }
            return found;
        }

        // The triangles of the near detail level. parts: gets the number of its part for each one. mask: the parts of the file that are shown.
        public static List<float[][]> Triangles(StoredFile body, List<int> parts = null, ulong mask = ulong.MaxValue)
        {
            var found = new List<float[][]>();
            Segment points = body.Segments[Mesh.PointSegment(body)];
            byte[] data = Oodle.Unpack(points.Data, points.Size);
            int number = -1, chunk = -1;
            foreach (CornerList list in Corners(body, new Mesh(body)))
            {
                chunk++;
                if ((list.Chunk.Level & 1) == 0) continue;
                number++;
                if (chunk < 64 && (mask >> chunk & 1) == 0) continue;
                for (int t = 0; t + 2 < list.Count; t += 3)
                {
                    found.Add(Enumerable.Range(0, 3).Select(i => list.Chunk.Vertices[BitConverter.ToUInt16(data, list.Start + 2 * (t + i))]).ToArray());
                    if (parts != null) parts.Add(number);
                }
            }
            return found;
        }

        // Where the hips are in the pose a mesh was made in.
        static float[] Hips(StoredFile file, Mesh mesh)
        {
            int index = mesh.Bones.IndexOf("Hips");
            if (index < 0) throw new Exception("it is not attached to the hips");
            float[][] rows = Poses(file, mesh)[index];
            return Enumerable.Range(0, 3).Select(r => -Dot(rows[3], rows[r])).ToArray();
        }

        // For every joint the matrix that takes a point of the mesh to the joint: three rows that turn, one that moves.
        static float[][][] Poses(StoredFile file, Mesh mesh)
        {
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "CMesh") continue;
                int at = resource.Export(i)["boneRigMatrices"].At + 4;
                return mesh.Bones.Select(bone =>
                {
                    var matrix = resource.Fields(ref at);
                    return new[] { "X", "Y", "Z", "W" }.Select(row =>
                    {
                        var fields = resource.Inner(matrix, row);
                        return new[] { "X", "Y", "Z" }.Select(axis => fields.ContainsKey(axis) ? resource.Float(fields[axis].At) : 0f).ToArray();
                    }).ToArray();
                }).ToArray();
            }
            throw new Exception("it has no joints");
        }

        // Pubic hair is a thin patch that the game lays 1 mm above the skin of V. On other bodies it would sink in or stand off,
        // and the larger penis models bring skin of their own that bulges. So each combination gets a patch laid on what is there.
        public class Hair
        {
            // Skin counts up to this far in front of the original patch and behind it. Further in front is the penis itself.
            const float Gap = 0.001f, Front = 0.008f, Behind = 0.012f;
            // Where to look for the base of a penis model beside the shaft, and how far in front of the patch at most.
            const float Beside = 0.02f, Most = 0.03f;
            readonly StoredFile file;
            readonly float[] hips;
            readonly float[][] points;
            readonly int[] twins;
            // The places to look at: the points of the patch, then some inside each triangle, as shares of its corners.
            readonly List<KeyValuePair<int[], float[]>> places = new List<KeyValuePair<int[], float[]>>();

            public Hair(Groin groin, StoredFile patch)
            {
                file = Mesh.OnJointsOf(groin.joints, patch);
                var mesh = new Mesh(file);
                if (mesh.Chunks.Count != 1) throw new Exception("the game's pubic hair has another layout than expected");
                hips = Hips(file, mesh);
                points = mesh.Chunks[0].Vertices;
                twins = points.Select(Twin).ToArray();
                for (int v = 0; v < points.Length; v++) places.Add(new KeyValuePair<int[], float[]>(new[] { v, v, v }, new[] { 1f, 0f, 0f }));
                foreach (float[][] t in Triangles(file))
                {
                    var corner = t.Select(p => Twin(p)).ToArray();
                    for (int a = 0; a <= 4; a++)
                        for (int b = 0; a + b <= 4; b++)
                            if (a < 4 && b < 4 && a + b > 0) places.Add(new KeyValuePair<int[], float[]>(corner, new[] { a / 4f, b / 4f, (4 - a - b) / 4f }));
                }
            }

            // The first point at this position. Points are doubled where the texture has a seam, and have to move together.
            int Twin(float[] p) { return Array.FindIndex(points, q => q[0] == p[0] && q[1] == p[1] && q[2] == p[2]); }

            static float Mix(float[] shares, float a, float b, float c) { return shares[0] * a + shares[1] * b + shares[2] * c; }

            // For each place how far forward this mesh reaches there, NaN if there is no skin nearby. Front: what still counted as skin.
            // Hips: how much the skin under each point of the patch follows the hips, only for models that stand out.
            public class Skin { public float[] Heights, Hips; public float Front; }

            public Skin Surface(StoredFile mesh)
            {
                float[] origin = Hips(mesh, new Mesh(mesh));
                float dx = hips[0] - origin[0], dy = hips[1] - origin[1], dz = hips[2] - origin[2];
                var near = new TriangleGrid(Triangles(mesh).Where(t => t.Any(p => Math.Abs(p[0] + dx) < 0.14f && p[1] + dy > 0f && p[2] + dz > 0.8f && p[2] + dz < 1.15f))
                    .Select(t => t.Select(p => new[] { p[0] + dx, p[1] + dy, p[2] + dz }).ToArray()), 0f);
                // Some models stand a centimetre or two in front of the body, together with the skin around their base. The hair has
                // to lie on that. Next to the shaft there is nothing but this skin, so it tells how far out it is.
                var beside = Heights(near, places.Take(points.Length), Most).Select((h, i) => Math.Abs(points[i][0]) < Beside ? float.NaN : h - points[i][1])
                    .Where(h => !float.IsNaN(h)).OrderBy(h => h).ToList();
                bool standsOut = beside.Count > 0 && beside[beside.Count / 2] > Front;
                float front = standsOut ? beside[beside.Count * 3 / 4] + Front : Front;
                var skin = new Skin { Heights = Heights(near, places, front), Front = front };
                if (standsOut) skin.Hips = HipsUnder(skin.Heights, mesh, dx, dy, dz);
                return skin;
            }

            // From the nearest point of the model, NaN where there is none below the patch.
            float[] HipsUnder(float[] heights, StoredFile file, float dx, float dy, float dz)
            {
                var mesh = new Mesh(file);
                int hip = mesh.Bones.IndexOf("Hips");
                var vertices = mesh.Chunks.SelectMany(c => c.Vertices).ToList();
                var shares = new List<float>();
                EachPoint(file, (data, joint, slots) =>
                    shares.Add(Enumerable.Range(0, slots).Where(s => data[joint + s] == hip).Sum(s => data[joint + slots + s]) / 255f));
                return points.Select((p, v) =>
                {
                    if (float.IsNaN(heights[v])) return float.NaN;
                    int best = 0;
                    float least = float.MaxValue;
                    for (int i = 0; i < vertices.Count; i++)
                    {
                        float x = vertices[i][0] + dx - p[0], y = vertices[i][1] + dy - heights[v], z = vertices[i][2] + dz - p[2], d = x * x + y * y + z * z;
                        if (d < least) { least = d; best = i; }
                    }
                    return shares[best];
                }).ToArray();
            }

            // Calls back for every point, in the order of the chunks, with the place of its joints. The weights follow after them.
            public static byte[] EachPoint(StoredFile file, Action<byte[], int, int> action)
            {
                var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
                Segment part = file.Segments[Mesh.PointSegment(file)];
                byte[] data = (byte[])Oodle.Unpack(part.Data, part.Size).Clone();
                for (int i = 0; i < resource.ExportCount; i++)
                {
                    if (resource.ExportType(i) != "rendRenderMeshBlob") continue;
                    int list = resource.Inner(resource.Export(i), "header")["renderChunkInfos"].At, next = list + 4;
                    for (int n = 0; n < resource.Int(list); n++)
                    {
                        var info = resource.Fields(ref next);
                        var layout = resource.Inner(info, "chunkVertices");
                        int start = resource.Int(layout["byteOffsets"].At + 4), stride, slots = Mesh.JointSlots(resource, layout, out stride);
                        for (int v = 0; v < BitConverter.ToUInt16(resource.Data, info["numVertices"].At); v++) action(data, start + stride * v + 8, slots);
                    }
                }
                return data;
            }

            // The hair on a model that stands out has to move like it, or it sinks in when he walks.
            StoredFile Follow(StoredFile hair, float[] shares)
            {
                int hip = new Mesh(hair).Bones.IndexOf("Hips"), v = 0;
                byte[] now = EachPoint(hair, (data, joint, slots) =>
                {
                    float share = shares[twins[v++]];
                    if (float.IsNaN(share)) return;
                    int weight = joint + slots, total = Enumerable.Range(0, slots).Sum(s => data[weight + s]);
                    var others = Enumerable.Range(0, slots).Where(s => data[joint + s] != hip && data[weight + s] > 0).ToList();
                    int slot = Enumerable.Range(0, slots).Where(s => data[joint + s] == hip).DefaultIfEmpty(-1).First();
                    if (others.Count == 0) return;
                    if (slot < 0)
                    {
                        // The place of the joint that matters least.
                        slot = Enumerable.Range(0, slots).OrderBy(s => data[weight + s]).First();
                        others.Remove(slot);
                        data[joint + slot] = (byte)hip;
                    }
                    int before = others.Sum(s => data[weight + s]), left = total;
                    foreach (int s in others)
                    {
                        data[weight + s] = (byte)Math.Min(left, (int)Math.Round(data[weight + s] * total * (1f - share) / before));
                        left -= data[weight + s];
                    }
                    data[weight + slot] = (byte)left;
                });
                return Copier.Replace(hair, Mesh.PointSegment(hair), now);
            }

            float[] Heights(TriangleGrid near, IEnumerable<KeyValuePair<int[], float[]>> where, float front)
            {
                return where.Select(place =>
                {
                    float[] a = points[place.Key[0]], b = points[place.Key[1]], c = points[place.Key[2]], s = place.Value;
                    float x = Mix(s, a[0], b[0], c[0]), y = Mix(s, a[1], b[1], c[1]), z = Mix(s, a[2], b[2], c[2]), best = float.NaN;
                    foreach (float[][] t in near.At(x, z))
                    {
                        float[] p = t[0], q = t[1], r = t[2];
                        if ((p[0] < x && q[0] < x && r[0] < x) || (p[0] > x && q[0] > x && r[0] > x) || (p[2] < z && q[2] < z && r[2] < z) || (p[2] > z && q[2] > z && r[2] > z)) continue;
                        float area = (q[2] - r[2]) * (p[0] - r[0]) + (r[0] - q[0]) * (p[2] - r[2]);
                        if (Math.Abs(area) < 1e-12f) continue;
                        float u = ((q[2] - r[2]) * (x - r[0]) + (r[0] - q[0]) * (z - r[2])) / area, v = ((r[2] - p[2]) * (x - r[0]) + (p[0] - r[0]) * (z - r[2])) / area;
                        if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                        float height = u * p[1] + v * q[1] + (1f - u - v) * r[1];
                        if (height <= y + front && height >= y - Behind && !(height <= best)) best = height;
                    }
                    return best;
                }).ToArray();
            }

            // The patch on the outermost of these surfaces.
            public StoredFile On(params Skin[] surfaces)
            {
                float front = surfaces.Max(s => s.Front);
                var skin = places.Select((_, i) => surfaces.Select(s => s.Heights[i]).Where(h => !float.IsNaN(h)).DefaultIfEmpty(float.NaN).Max()).ToArray();
                var now = points.Select((p, v) => float.IsNaN(skin[v]) ? p[1] : skin[v] + Gap).ToArray();
                // Skin can still bulge through the middle of a triangle. Its corners come forward until it does not, but they must
                // not climb up an erect penis: that goes through the hair.
                for (int round = 0; round < 10; round++)
                    for (int i = points.Length; i < places.Count; i++)
                    {
                        int[] c = places[i].Key;
                        float missing = skin[i] + Gap * 0.8f - Mix(places[i].Value, now[c[0]], now[c[1]], now[c[2]]);
                        if (missing > 1e-6f) foreach (int corner in c) now[corner] = Math.Max(now[corner], Math.Min(now[corner] + missing, points[corner][1] + front + Gap));
                    }
                StoredFile result = Write(twins.Select(t => now[t]).ToArray());
                Skin model = surfaces.FirstOrDefault(s => s.Hips != null);
                return model == null ? result : Follow(result, model.Hips);
            }

            StoredFile Write(float[] depth) { return Placed(file, points.Select((p, v) => new[] { p[0], depth[v], p[2] }).ToList(), 1); }
        }

        // The same mesh with its points in other places. axes: the ones that change, 0 to 2.
        static StoredFile Placed(StoredFile file, List<float[]> points, params int[] axes)
        {
            byte[] main = (byte[])Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size).Clone();
            int segment = Mesh.PointSegment(file);
            byte[] data = (byte[])Oodle.Unpack(file.Segments[segment].Data, file.Segments[segment].Size).Clone();
            var resource = new Resource(main);
            int blob = Enumerable.Range(0, resource.ExportCount).Single(i => resource.ExportType(i) == "rendRenderMeshBlob");
            var header = resource.Inner(resource.Export(blob), "header");
            foreach (int axis in axes)
            {
                // Points are stored as parts of a range, which has to grow with them.
                string name = new[] { "X", "Y", "Z" }[axis];
                float least = points.Min(p => p[axis]), most = points.Max(p => p[axis]), middle = (least + most) / 2f, half = Math.Max(most - middle, 0.001f);
                BitConverter.GetBytes(half).CopyTo(main, resource.Inner(header, "quantizationScale")[name].At);
                BitConverter.GetBytes(middle).CopyTo(main, resource.Inner(header, "quantizationOffset")[name].At);
                int list = header["renderChunkInfos"].At, next = list + 4, v = 0;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var info = resource.Fields(ref next);
                    var layout = resource.Inner(info, "chunkVertices");
                    int start = resource.Int(layout["byteOffsets"].At + 4), stride;
                    Mesh.JointSlots(resource, layout, out stride);
                    for (int i = 0; i < BitConverter.ToUInt16(main, info["numVertices"].At); i++, v++)
                        BitConverter.GetBytes((short)Math.Round(Math.Max(-1f, Math.Min(1f, (points[v][axis] - middle) / half)) * 32767f)).CopyTo(data, start + stride * i + 2 * axis);
                }
            }
            return Copier.Replace(WithMain(file, main), segment, data);
        }

        static StoredFile WithMain(StoredFile file, byte[] main)
        {
            var changed = new StoredFile { Time = file.Time, Inline = file.Inline, Digest = file.Digest, Segments = new List<Segment>(file.Segments) };
            bool packed = file.Segments[0].Length != file.Segments[0].Size;
            changed.Segments[0] = new Segment { Data = packed ? Oodle.Pack(main) : main, Size = main.Length };
            return changed;
        }

        // The same mesh as if it had been made on the skeleton of this body. points: where they are on it.
        public StoredFile Adopt(StoredFile file, List<float[]> points)
        {
            byte[] main = (byte[])Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size).Clone();
            var resource = new Resource(main);
            int mesh = Enumerable.Range(0, resource.ExportCount).Single(i => resource.ExportType(i) == "CMesh");
            var fields = resource.Export(mesh);
            int at = fields["boneRigMatrices"].At + 4;
            var axes = new[] { "X", "Y", "Z" };
            foreach (string bone in new Mesh(file).Bones)
            {
                var matrix = resource.Fields(ref at);
                float[][] rows;
                if (!pose.TryGetValue(bone, out rows)) continue;
                for (int r = 0; r < 4; r++)
                {
                    var row = resource.Inner(matrix, new[] { "X", "Y", "Z", "W" }[r]);
                    for (int a = 0; a < 3; a++)
                    {
                        // A file can leave out values that are 0, and there is no room to add one.
                        if (row.ContainsKey(axes[a])) BitConverter.GetBytes(rows[r][a]).CopyTo(main, row[axes[a]].At);
                        else if (Math.Abs(rows[r][a]) > 1e-5f) throw new Exception("its file has no place for the pose of the joint " + bone);
                    }
                }
            }
            // The space it takes, by which the game decides whether it is in view.
            if (fields.ContainsKey("boundingBox"))
            {
                var box = resource.Inner(fields, "boundingBox");
                foreach (string end in new[] { "Min", "Max" })
                {
                    var corner = resource.Inner(box, end);
                    for (int a = 0; a < 3; a++)
                        if (corner.ContainsKey(axes[a])) BitConverter.GetBytes(end == "Min" ? points.Min(p => p[a]) : points.Max(p => p[a])).CopyTo(main, corner[axes[a]].At);
                }
            }
            return Placed(WithMain(file, main), points, 0, 1, 2);
        }

        // Was this model made on the skeleton of this body?
        public bool IsFor(StoredFile file)
        {
            float[] origin = Hips(file, new Mesh(file));
            return Enumerable.Range(0, 3).All(a => Math.Abs(origin[a] - hips[a]) < 0.005f);
        }

        // Where the game shows the points of a model on a man with this body: each point goes with its joints.
        List<float[]> Shown(StoredFile file)
        {
            var mesh = new Mesh(file);
            float[][][] own = Poses(file, mesh);
            var vertices = mesh.Chunks.SelectMany(c => c.Vertices).ToList();
            var shown = new List<float[]>();
            Hair.EachPoint(file, (data, joint, slots) =>
            {
                float[] p = vertices[shown.Count], now = new float[3];
                float total = 0f;
                for (int s = 0; s < slots; s++)
                {
                    float weight = data[joint + slots + s];
                    if (weight == 0f) continue;
                    float[][] from = own[data[joint + s]], to = pose[mesh.Bones[data[joint + s]]];
                    var local = Enumerable.Range(0, 3).Select(a => p[0] * from[0][a] + p[1] * from[1][a] + p[2] * from[2][a] + from[3][a] - to[3][a]).ToArray();
                    for (int a = 0; a < 3; a++) now[a] += weight * Dot(local, to[a]);
                    total += weight;
                }
                shown.Add(total > 0f ? now.Select(a => a / total).ToArray() : p);
            });
            return shown;
        }

        // How far forward the skin reaches here, NaN if there is none.
        float Front(float x, float z)
        {
            float best = float.NaN;
            foreach (float[][] t in ahead.At(x, z))
            {
                float[] p = t[0], q = t[1], r = t[2];
                if ((p[0] < x && q[0] < x && r[0] < x) || (p[0] > x && q[0] > x && r[0] > x) || (p[2] < z && q[2] < z && r[2] < z) || (p[2] > z && q[2] > z && r[2] > z)) continue;
                float area = (q[2] - r[2]) * (p[0] - r[0]) + (r[0] - q[0]) * (p[2] - r[2]);
                if (Math.Abs(area) < 1e-12f) continue;
                float u = ((q[2] - r[2]) * (x - r[0]) + (r[0] - q[0]) * (z - r[2])) / area, v = ((r[2] - p[2]) * (x - r[0]) + (p[0] - r[0]) * (z - r[2])) / area;
                if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                float y = u * p[1] + v * q[1] + (1f - u - v) * r[1];
                if (!(y <= best)) best = y;
            }
            return best;
        }

        // The skin is this steep at most where Front can be trusted: beside the thighs and below, it jumps.
        const float Steep = 2.5f;
        float Slope(float x, float z)
        {
            const float step = 0.002f;
            return Math.Max(Math.Abs(Front(x + step, z) - Front(x - step, z)), Math.Abs(Front(x, z + step) - Front(x, z - step))) / (2f * step);
        }

        public StoredFile Move(StoredFile file, Groin made, out float gap)
        {
            List<float[]> none;
            return Move(file, made, out gap, out none);
        }

        // The model on a body of another build, before Fit. made: the body it was made for. The joints move it to the right height
        // and width, but the skin of big men is one to three centimetres further forward, and not evenly. So the base is bent to
        // the skin, and what stands out moves as a whole.
        // gap: how much nearer to or further from the skin the base is than on its own body, in metres, for nine of ten points.
        // points: where every point of the model then stands on this body, in the order they are stored.
        public StoredFile Move(StoredFile file, Groin made, out float gap, out List<float[]> points)
        {
            file = Mesh.OnJointsOf(joints, file);
            var verts = new Mesh(file).Chunks.SelectMany(c => c.Vertices).ToList();
            List<float[]> before = made.Shown(file), after = Shown(file);
            var atSkin = Enumerable.Range(0, verts.Count).Where(i => made.Distance(before[i]) < 0.005f).ToList();
            // Some models have thousands of points at the skin. A few hundred tell enough.
            int every = Math.Max(1, atSkin.Count / 300);
            atSkin = atSkin.Where((_, n) => n % every == 0).ToList();
            // Comparisons with NaN are false, so places without skin are left out.
            var anchors = atSkin.Where(i => made.Slope(before[i][0], before[i][2]) < Steep && Slope(after[i][0], after[i][2]) < Steep).ToList();
            var moves = anchors.Select(i => Front(after[i][0], after[i][2]) - after[i][1] - (made.Front(before[i][0], before[i][2]) - before[i][1])).ToList();
            if (anchors.Count < 10) throw new Exception("it does not begin at the skin");
            float all = moves.OrderBy(m => m).ElementAt(moves.Count / 2);

            // Every point follows the anchors around it, the nearer the more. That is smooth, so nothing is torn apart.
            const float reach = 0.01f;
            var move = after.Select(p =>
            {
                double sum = 0.05 * all, weight = 0.05;
                for (int i = 0; i < anchors.Count; i++)
                {
                    float[] anchor = after[anchors[i]];
                    float x = p[0] - anchor[0], y = p[1] - anchor[1], z = p[2] - anchor[2];
                    double share = Math.Exp(-(x * x + y * y + z * z) / (2f * reach * reach));
                    sum += share * moves[i];
                    weight += share;
                }
                return (float)(sum / weight);
            }).ToArray();
            var gaps = atSkin.Select(i => Math.Abs(Distance(new[] { after[i][0], after[i][1] + move[i], after[i][2] }) - made.Distance(before[i]))).OrderBy(g => g).ToList();
            gap = gaps[gaps.Count * 9 / 10];
            points = after.Select((p, i) => new[] { p[0], p[1] + move[i], p[2] }).ToList();
            return Adopt(file, points);
        }

        // A penis made for V, changed so that it moves like a part of this body.
        public StoredFile Fit(StoredFile file) { return Steady(Mesh.OnJointsOf(joints, file)); }

        // Models without joints of their own hang on the thighs up to the tip. V stands still, but a walking man's legs twist
        // them. What sticks out of the skin follows the hips. The base stays as it is, so there is no gap to the body.
        StoredFile Steady(StoredFile file)
        {
            var mesh = new Mesh(file);
            int hip = mesh.Bones.IndexOf("Hips");
            // Some were made for a body of another height. The game moves them by this much.
            float[] origin = Hips(file, mesh);
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            int segment = Mesh.PointSegment(file);
            byte[] points = (byte[])Oodle.Unpack(file.Segments[segment].Data, file.Segments[segment].Size).Clone();
            bool changed = false;
            float before = Crease(resource, points, hip);
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "rendRenderMeshBlob") continue;
                int list = resource.Inner(resource.Export(i), "header")["renderChunkInfos"].At, next = list + 4;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var layout = resource.Inner(resource.Fields(ref next), "chunkVertices");
                    int start = resource.Int(layout["byteOffsets"].At + 4), stride;
                    int slots = Mesh.JointSlots(resource, layout, out stride);
                    float[][] vertices = mesh.Chunks[n].Vertices;
                    for (int v = 0; v < vertices.Length; v++)
                    {
                        int joint = start + stride * v + 8, weight = joint + slots;
                        var others = Enumerable.Range(0, slots).Where(s => points[weight + s] > 0 && points[joint + s] != hip).ToList();
                        if (others.Count == 0) continue;
                        float share = (Distance(Enumerable.Range(0, 3).Select(a => vertices[v][a] - origin[a] + hips[a]).ToArray()) - Near) / (Far - Near);
                        if (share <= 0f) continue;
                        share = Math.Min(share, 1f);
                        share = share * share * (3f - 2f * share);
                        int moved = 0;
                        foreach (int s in others)
                        {
                            int kept = (int)Math.Round(points[weight + s] * (1f - share));
                            moved += points[weight + s] - kept;
                            points[weight + s] = (byte)kept;
                        }
                        if (moved == 0) continue;
                        int slot = Enumerable.Range(0, slots).Where(s => points[joint + s] == hip && points[weight + s] > 0).DefaultIfEmpty(-1).First();
                        if (slot < 0)
                        {
                            // The place of the joint that matters least by now.
                            slot = Enumerable.Range(0, slots).OrderBy(s => points[weight + s]).First();
                            points[joint + slot] = (byte)hip;
                        }
                        points[weight + slot] = (byte)Math.Min(255, points[weight + slot] + moved);
                        changed = true;
                    }
                }
            }
            // A model whose shape does not suit this is better left alone.
            return changed && Crease(resource, points, hip) <= before + 0.05f ? Copier.Replace(file, segment, points) : file;
        }

        // How differently two neighbouring points move at most: the difference of their weights on the hips.
        static float Crease(Resource resource, byte[] points, int hip)
        {
            float worst = 0f;
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "rendRenderMeshBlob") continue;
                var header = resource.Inner(resource.Export(i), "header");
                int indices = resource.Int(header["indexBufferOffset"].At), list = header["renderChunkInfos"].At, next = list + 4;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var info = resource.Fields(ref next);
                    var layout = resource.Inner(info, "chunkVertices");
                    var place = resource.Inner(info, "chunkIndices");
                    int start = resource.Int(layout["byteOffsets"].At + 4), stride;
                    int slots = Mesh.JointSlots(resource, layout, out stride);
                    var weights = new int[BitConverter.ToUInt16(resource.Data, info["numVertices"].At)];
                    for (int v = 0; v < weights.Length; v++)
                        for (int s = 0; s < slots; s++)
                            if (points[start + stride * v + 8 + s] == hip) weights[v] += points[start + stride * v + 8 + slots + s];
                    int first = indices + (place.ContainsKey("teOffset") ? resource.Int(place["teOffset"].At) : 0);
                    for (int t = 0; t < resource.Int(info["numIndices"].At); t++)
                    {
                        int a = BitConverter.ToUInt16(points, first + 2 * t), b = BitConverter.ToUInt16(points, first + 2 * (t % 3 == 2 ? t - 2 : t + 1));
                        worst = Math.Max(worst, Math.Abs(weights[a] - weights[b]) / 255f);
                    }
                }
            }
            return worst;
        }

        static float Dot(float[] a, float[] b) { return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]; }

        // To the nearest triangle of the skin, only exact below Far.
        float Distance(float[] p)
        {
            float best = Far * Far;
            foreach (float[][] t in around.At(p[0], p[2]))
            {
                bool isFar = false;
                for (int a = 0; a < 3 && !isFar; a++)
                    isFar = (p[a] < t[0][a] - Far && p[a] < t[1][a] - Far && p[a] < t[2][a] - Far) || (p[a] > t[0][a] + Far && p[a] > t[1][a] + Far && p[a] > t[2][a] + Far);
                if (!isFar) best = Math.Min(best, Squared(p, t));
            }
            return (float)Math.Sqrt(best);
        }

        // Called millions of times, so it creates no arrays.
        static float Squared(float[] p, float[][] t)
        {
            float[] a = t[0], b = t[1], c = t[2];
            float abx = b[0] - a[0], aby = b[1] - a[1], abz = b[2] - a[2], acx = c[0] - a[0], acy = c[1] - a[1], acz = c[2] - a[2];
            float apx = p[0] - a[0], apy = p[1] - a[1], apz = p[2] - a[2];
            float d00 = abx * abx + aby * aby + abz * abz, d01 = abx * acx + aby * acy + abz * acz, d11 = acx * acx + acy * acy + acz * acz;
            float d20 = apx * abx + apy * aby + apz * abz, d21 = apx * acx + apy * acy + apz * acz, area = d00 * d11 - d01 * d01;
            if (area > 1e-14f)
            {
                float v = (d11 * d20 - d01 * d21) / area, w = (d00 * d21 - d01 * d20) / area;
                if (v >= 0f && w >= 0f && v + w <= 1f)
                {
                    float x = apx - v * abx - w * acx, y = apy - v * aby - w * acy, z = apz - v * abz - w * acz;
                    return x * x + y * y + z * z;
                }
            }
            return Math.Min(ToSide(p, a, b), Math.Min(ToSide(p, b, c), ToSide(p, c, a)));
        }

        static float ToSide(float[] p, float[] a, float[] b)
        {
            float sx = b[0] - a[0], sy = b[1] - a[1], sz = b[2] - a[2], fx = p[0] - a[0], fy = p[1] - a[1], fz = p[2] - a[2];
            float length = sx * sx + sy * sy + sz * sz, at = length > 0f ? Math.Max(0f, Math.Min(1f, (fx * sx + fy * sy + fz * sz) / length)) : 0f;
            float x = fx - at * sx, y = fy - at * sy, z = fz - at * sz;
            return x * x + y * y + z * z;
        }
    }

    // What the chest (the first part) is made of in the plain skin tones: the paths its materials refer to.
    public static class PlainSkin
    {
        public static readonly string[] Tones = { "01_ca_pale", "02_ca_limestone", "03_ca_senna", "04_ca_almond", "05_bl_espresso", "06_bl_dark" };

        public static List<string> References(StoredFile file)
        {
            var mesh = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            var materials = new HashSet<string>();
            Dictionary<string, Resource.Field> main = null;
            for (int i = 0; i < mesh.ExportCount; i++)
            {
                string type = mesh.ExportType(i);
                if (type == "CMesh") main = mesh.Export(i);
                if (type != "meshMeshAppearance") continue;
                var fields = mesh.Export(i);
                if (!fields.ContainsKey("name") || !fields.ContainsKey("chunkMaterials") || !Tones.Contains(mesh.Name(fields["name"].At))) continue;
                int at = fields["chunkMaterials"].At;
                if (mesh.Int(at) > 0) materials.Add(mesh.Name(at + 4));
            }
            var result = new List<string>();
            if (main == null || !main.ContainsKey("materialEntries") || !main.ContainsKey("localMaterialBuffer")) return result;
            int list = main["localMaterialBuffer"].At;
            var buffer = mesh.Fields(ref list);
            if (!buffer.ContainsKey("rawDataHeaders") || file.Segments.Count < 2) return result;
            int next = buffer["rawDataHeaders"].At + 4;
            var places = new List<int[]>();
            for (int n = mesh.Int(next - 4); n > 0; n--)
            {
                var place = mesh.Fields(ref next);
                places.Add(new[] { place.ContainsKey("offset") ? mesh.Int(place["offset"].At) : 0, place.ContainsKey("size") ? mesh.Int(place["size"].At) : 0 });
            }
            byte[] raw = file.Segments.Skip(1).Select(x => Oodle.Unpack(x.Data, x.Size)).First(x => x.Length > 160 && BitConverter.ToUInt32(x, 0) == 0x57325243);
            next = main["materialEntries"].At + 4;
            for (int n = mesh.Int(next - 4); n > 0; n--)
            {
                var entry = mesh.Fields(ref next);
                bool local = entry.ContainsKey("isLocalInstance") && mesh.Data[entry["isLocalInstance"].At] != 0;
                int index = entry.ContainsKey("index") ? BitConverter.ToUInt16(mesh.Data, entry["index"].At) : 0;
                if (!local || !entry.ContainsKey("name") || !materials.Contains(mesh.Name(entry["name"].At)) || index >= places.Count) continue;
                result.AddRange(Copier.ReferencesIn(raw, places[index][0], places[index][1]));
            }
            return result.Distinct().ToList();
        }
    }

    // What {material} stands for in the paths of a mesh. ArchiveXL looks up the material of each part: "black@dynamic" uses the
    // template "@dynamic", or "black" without such an entry the template "@material", both with the name "black".
    public class Materials
    {
        // For each path the names it is used with. Null if the materials could not be read.
        readonly Dictionary<string, HashSet<string>> uses;
        readonly List<string> all = new List<string>();

        public Materials(StoredFile file)
        {
            var mesh = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            Dictionary<string, Resource.Field> main = null;
            var looks = new List<KeyValuePair<string, List<string>>>();
            for (int i = 0; i < mesh.ExportCount; i++)
            {
                string type = mesh.ExportType(i);
                if (type == "CMesh") main = mesh.Export(i);
                if (type != "meshMeshAppearance") continue;
                var fields = mesh.Export(i);
                var parts = new List<string>();
                if (fields.ContainsKey("chunkMaterials"))
                {
                    int at = fields["chunkMaterials"].At;
                    for (int n = 0; n < mesh.Int(at); n++) parts.Add(mesh.Name(at + 4 + 2 * n));
                }
                looks.Add(new KeyValuePair<string, List<string>>(fields.ContainsKey("name") ? mesh.Name(fields["name"].At) : "default", parts));
            }
            List<string> chunks = Chunks(looks);
            all = chunks.Select(NameOf).Where(n => n != "").Distinct().ToList();
            Dictionary<string, List<string>> entries;
            try { entries = Entries(file, mesh, main); }
            catch (Exception) { return; }
            if (entries == null) return;
            uses = new Dictionary<string, HashSet<string>>();
            foreach (string chunk in chunks)
            {
                string name, entry = EntryOf(chunk, entries.Keys, out name);
                if (entry == null) continue;
                foreach (string path in entries[entry])
                {
                    if (!uses.ContainsKey(path)) uses[path] = new HashSet<string>();
                    uses[path].Add(name);
                }
            }
        }

        // The names for this path. None if no visible part uses it, then its templates are never completed.
        public List<string> For(string path)
        {
            if (uses == null) return all;
            HashSet<string> names;
            return uses.TryGetValue(path, out names) ? names.OrderBy(n => n, StringComparer.Ordinal).ToList() : new List<string>();
        }

        static string NameOf(string chunk) { int at = chunk.IndexOf('@'); return at < 0 ? chunk : chunk.Substring(0, at); }

        // The materials of all parts in all real skins. A skin without any gets those of the first one, under its own name.
        public static List<string> Chunks(List<KeyValuePair<string, List<string>>> looks)
        {
            var result = new List<string>();
            foreach (var look in looks.Where(l => Mesh.IsRealSkin(l.Key)))
                result.AddRange(look.Value.Count > 0 ? look.Value : looks[0].Value.Select(c => c.Contains("@") ? look.Key + c.Substring(c.IndexOf('@')) : c == looks[0].Key ? look.Key : c));
            return result.Distinct().ToList();
        }

        // The entry of the mesh that this part gets its material from, null if there is none. name: what {material} is there.
        public static string EntryOf(string chunk, ICollection<string> entries, out string name)
        {
            name = chunk;
            if (!chunk.StartsWith("@") && entries.Contains(chunk)) return chunk;
            name = NameOf(chunk);
            string template = chunk.Contains("@") ? chunk.Substring(chunk.IndexOf('@')) : "@material";
            return entries.Contains(template) ? template : null;
        }

        // The paths in each material of the mesh, null if they are stored in another way.
        static Dictionary<string, List<string>> Entries(StoredFile file, Resource mesh, Dictionary<string, Resource.Field> main)
        {
            if (main == null || !main.ContainsKey("materialEntries")) return null;
            var places = new List<int[]>();
            byte[] raw = null;
            if (main.ContainsKey("localMaterialBuffer"))
            {
                int start = main["localMaterialBuffer"].At;
                var buffer = mesh.Fields(ref start);
                if (buffer.ContainsKey("rawDataHeaders"))
                {
                    int place = buffer["rawDataHeaders"].At + 4;
                    for (int n = mesh.Int(place - 4); n > 0; n--)
                    {
                        var fields = mesh.Fields(ref place);
                        places.Add(new[] { fields.ContainsKey("offset") ? mesh.Int(fields["offset"].At) : 0, fields.ContainsKey("size") ? mesh.Int(fields["size"].At) : 0 });
                    }
                    raw = file.Segments.Skip(1).Select(s => Oodle.Unpack(s.Data, s.Size)).FirstOrDefault(d => d != null && d.Length > 160 && BitConverter.ToUInt32(d, 0) == 0x57325243);
                }
            }
            var result = new Dictionary<string, List<string>>();
            int next = main["materialEntries"].At + 4;
            for (int n = mesh.Int(next - 4); n > 0; n--)
            {
                var entry = mesh.Fields(ref next);
                if (!entry.ContainsKey("name")) return null;
                string name = mesh.Name(entry["name"].At);
                bool local = entry.ContainsKey("isLocalInstance") && mesh.Data[entry["isLocalInstance"].At] != 0;
                int index = entry.ContainsKey("index") ? BitConverter.ToUInt16(mesh.Data, entry["index"].At) : 0;
                if (result.ContainsKey(name)) continue;
                if (local)
                {
                    if (raw == null || index >= places.Count) return null;
                    result[name] = Copier.PathsIn(raw, places[index][0], places[index][1]);
                    continue;
                }
                if (!main.ContainsKey("externalMaterials")) return null;
                int list = main["externalMaterials"].At;
                if (index >= mesh.Int(list)) return null;
                result[name] = new List<string> { mesh.Import(BitConverter.ToUInt16(mesh.Data, list + 4 + 2 * index)).ToLowerInvariant() };
            }
            return result;
        }
    }

    // Follows everything a mesh refers to and copies what a mod changes, under new names of the same length.
    public class Copier
    {
        static readonly Regex Reference = new Regex(@"(?<=\0)[A-Za-z0-9_ \-\\.()#&+]{4,240}\.(?:xbm|mi|mt|mlsetup|mlmask|remt|gradient|hp)(?=\0)", RegexOptions.Compiled);
        // Paths that ArchiveXL completes while the game runs, for each skin of the mesh: "*mod\\d_{material}.xbm".
        static readonly Regex Template = new Regex(@"(?<=\0)\*[A-Za-z0-9_ \-\\.()#&+{}]{4,240}\.(?:xbm|mi|mt|mlsetup|mlmask|remt|gradient|hp)(?=\0)", RegexOptions.Compiled);
        static readonly Encoding Latin = Encoding.GetEncoding(28591);
        static readonly Dictionary<string, KeyValuePair<List<byte[]>, List<string>>> cache = new Dictionary<string, KeyValuePair<List<byte[]>, List<string>>>();

        readonly GameArchive skin, body;
        readonly List<GameArchive> game, helpers;
        // How many files may refer to each other in a row. Real ones have a handful, and without a limit the memory for calls runs out,
        // which ends the game.
        public const int Deepest = 100;
        int depth;
        readonly Dictionary<string, string> renamed = new Dictionary<string, string>();
        public readonly HashSet<string> Missing = new HashSet<string>();
        public readonly Dictionary<ulong, StoredFile> Files = new Dictionary<ulong, StoredFile>();
        public readonly HashSet<GameArchive> Used = new HashSet<GameArchive>();

        public Copier(GameArchive skin, GameArchive body, List<GameArchive> game, List<GameArchive> helpers)
        {
            this.skin = skin; this.body = body; this.game = game; this.helpers = helpers;
        }

        public static IEnumerable<string> ReferencesIn(byte[] data, int start, int length)
        {
            return Reference.Matches(Latin.GetString(data, start, length)).Cast<Match>().Select(m => m.Value.ToLowerInvariant());
        }

        // The same with templates.
        public static List<string> PathsIn(byte[] data, int start, int length)
        {
            string text = Latin.GetString(data, start, length);
            return Reference.Matches(text).Cast<Match>().Concat(Template.Matches(text).Cast<Match>()).Select(m => m.Value.ToLowerInvariant()).Distinct().ToList();
        }

        // Unpacked files are only kept during a scan.
        public static void Forget() { cache.Clear(); }

        // Everything the chest of these bodies uses in the plain skin tones, directly or through other files.
        public HashSet<string> PlainSkinFiles(IEnumerable<string> meshes)
        {
            var all = new HashSet<string>();
            var open = new Stack<string>(meshes.SelectMany(m => PlainSkin.References(Owner(m).Read(Hash.Path(m)))));
            while (open.Count > 0)
            {
                string path = open.Pop();
                if (!all.Add(path) || path.EndsWith(".xbm")) continue;
                GameArchive owner = Owner(path);
                if (owner != null) foreach (string child in References(owner, path).Value) open.Push(child);
            }
            return all;
        }

        // The parts that contain paths, unpacked, and those paths.
        static KeyValuePair<List<byte[]>, List<string>> References(GameArchive owner, string path)
        {
            string key = owner.FilePath + "|" + path;
            KeyValuePair<List<byte[]>, List<string>> known;
            if (cache.TryGetValue(key, out known)) return known;
            // Textures refer to nothing.
            if (path.EndsWith(".xbm")) return new KeyValuePair<List<byte[]>, List<string>>(new List<byte[]>(), new List<string>());
            known = References(owner.Read(Hash.Path(path)));
            cache[key] = known;
            return known;
        }

        static KeyValuePair<List<byte[]>, List<string>> References(StoredFile file)
        {
            var texts = new List<byte[]>();
            var found = new List<string>();
            foreach (Segment segment in file.Segments)
            {
                byte[] data = Oodle.Unpack(segment.Data, segment.Size);
                if (data != null && (data.Length < 160 || BitConverter.ToUInt32(data, 0) != 0x57325243)) data = null;
                texts.Add(data);
                if (data != null) found.AddRange(ReferencesIn(data, 0, data.Length));
            }
            return new KeyValuePair<List<byte[]>, List<string>>(texts, found.Distinct().ToList());
        }

        // V's skin has "naked" textures, dressed NPCs use a set without that word. Both have the same layout, and mods
        // for V often replace only the first. Then it serves for the other one as well.
        //
        // The UV Framework keeps its own versions of the same textures. Bodies made for it (Adonis, Atlas UV) have the game's
        // layout, and their arms that of the arms on an NPC's body, so skins for the game's files fit them.
        public static string PathInSkin(GameArchive skin, string path)
        {
            if (skin == null || !path.EndsWith(".xbm")) return null;
            if (skin.Has(path)) return path;
            foreach (var same in Rules.Current.SameTextures) path = same.Key.Replace(path, same.Value);
            if (skin.Has(path)) return path;
            string naked = path.Replace(".xbm", "_naked.xbm");
            return Rules.Current.IsSkinTexture(path) && skin.Has(naked) ? naked : null;
        }

        GameArchive Owner(string path)
        {
            GameArchive original = game.FirstOrDefault(a => a.Has(path));
            string inSkin = PathInSkin(skin, path);
            if (inSkin != null && (inSkin != path || original == null || !Same(skin, original, path))) return skin;
            if (body != null && body.Has(path) && (original == null || !Same(body, original, path))) return body;
            return original ?? helpers.FirstOrDefault(a => a.Has(path));
        }

        static bool Same(GameArchive a, GameArchive b, string path)
        {
            var parts = new[] { a, b }.Select(x => x.Read(Hash.Path(path)).Segments).ToArray();
            return parts[0].Count == parts[1].Count && Enumerable.Range(0, parts[0].Count).All(i => parts[0][i].Size == parts[1][i].Size
                && Oodle.Unpack(parts[0][i].Data, parts[0][i].Size).SequenceEqual(Oodle.Unpack(parts[1][i].Data, parts[1][i].Size)));
        }

        // Returns the path to use from now on: the game's own if nothing below it changes.
        public string Copy(string path) { return Copy(path, null); }

        // materials: what {material} stands for in templates below this file, null if that is not known. Such templates are left alone.
        string Copy(string path, List<string> materials)
        {
            // The same file can lead to other textures for another mesh.
            string key = Key(path, materials), result;
            if (renamed.TryGetValue(key, out result)) return result;
            renamed[key] = path;
            GameArchive owner = Owner(path);
            if (owner == null) { Missing.Add(path); return path; }
            Used.Add(owner);
            var known = References(owner, path);
            var changes = Changes(known, p => materials);
            // Shaders are compiled for the game's own path.
            if (game.Contains(owner) && (changes.Count == 0 || path.EndsWith(".mt"))) return path;

            StoredFile file = owner.Read(Hash.Path(owner == skin ? PathInSkin(skin, path) : path));
            result = path.EndsWith(".mt") ? path : NewPath(path, file, changes);
            renamed[key] = result;
            ulong hash = Hash.Path(result);
            if (!Files.ContainsKey(hash)) Files[hash] = changes.Count == 0 ? file : Redirect(file, known.Key, changes);
            return result;
        }

        static string Key(string path, List<string> materials) { return materials == null || path.EndsWith(".xbm") && !path.StartsWith("*") ? path : path + "|" + string.Join("|", materials); }

        // The new paths of everything these parts refer to, as far as they change.
        Dictionary<string, string> Changes(KeyValuePair<List<byte[]>, List<string>> known, Func<string, List<string>> materials)
        {
            if (depth >= Deepest) throw new Exception("too many files refer to each other in a row");
            depth++;
            try
            {
                var changes = new Dictionary<string, string>();
                foreach (string child in known.Value) { string to = Copy(child, materials(child)); if (to != child) changes[child] = to; }
                foreach (string template in TemplatesIn(known.Key))
                {
                    List<string> names = materials(template);
                    if (names == null || names.Count == 0) continue;
                    string to = CopyTemplate(template, names);
                    if (to != template) changes[template] = to;
                }
                return changes;
            }
            finally { depth--; }
        }

        // The same for a mesh whose path is not known, only its contents.
        public StoredFile CopyMesh(StoredFile file)
        {
            var known = References(file);
            var changes = Changes(known, new Materials(file).For);
            return changes.Count == 0 ? file : Redirect(file, known.Key, changes);
        }

        static List<string> TemplatesIn(IEnumerable<byte[]> texts)
        {
            return texts.Where(t => t != null).SelectMany(t => Template.Matches(Latin.GetString(t)).Cast<Match>()).Select(m => m.Value.ToLowerInvariant()).Distinct().ToList();
        }
        public static List<string> Templates(StoredFile file) { return TemplatesIn(References(file).Key); }

        // All of them, templates too.
        public static List<string> PathsIn(StoredFile file) { var known = References(file); return known.Value.Concat(TemplatesIn(known.Key)).ToList(); }

        // Some skins only exist once ArchiveXL has completed them: their paths are templates, or their materials have names like
        // "black@dynamic". Without it such a mesh has no material and looks as if it were painted on the body.
        public static bool NeedsArchiveXL(StoredFile file)
        {
            if (Templates(file).Count > 0) return true;
            var mesh = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            for (int i = 0; i < mesh.ExportCount; i++)
            {
                if (mesh.ExportType(i) != "meshMeshAppearance") continue;
                var fields = mesh.Export(i);
                if (!fields.ContainsKey("chunkMaterials")) continue;
                int at = fields["chunkMaterials"].At;
                for (int n = 0; n < mesh.Int(at); n++) if (mesh.Name(at + 4 + 2 * n).Contains("@")) return true;
            }
            return false;
        }

        // The path this template means for one material, or null if it depends on something else, such as V's body.
        public static string Fill(string template, string material)
        {
            string path = template.Substring(1).Replace("{material}", material.ToLowerInvariant());
            return path.Contains("{") || path.Contains("}") ? null : path;
        }

        // Copies the files of all materials. They get the same new beginning, so that the template still leads to each of them.
        string CopyTemplate(string template, List<string> materials)
        {
            string key = Key(template, materials), result;
            if (renamed.TryGetValue(key, out result)) return result;
            renamed[key] = template;
            var files = new SortedDictionary<string, StoredFile>(StringComparer.Ordinal);
            bool isChanged = false;
            foreach (string material in materials)
            {
                string path = Fill(template, material);
                GameArchive owner = path == null ? null : Owner(path);
                if (owner == null) { Missing.Add(path ?? template); return template; }
                if (files.ContainsKey(path)) continue;
                Used.Add(owner);
                var known = References(owner, path);
                var only = new List<string> { material };
                var changes = Changes(known, p => only);
                isChanged |= changes.Count > 0 || !game.Contains(owner);
                StoredFile file = owner.Read(Hash.Path(owner == skin ? PathInSkin(owner, path) : path));
                files[path] = changes.Count == 0 ? file : Redirect(file, known.Key, changes);
            }
            if (!isChanged) return template;
            string id = Hash.Folder(new[] { Encoding.UTF8.GetBytes(template) }.Concat(files.Values.SelectMany(f => f.Segments).Select(s => s.Data)));
            int fixedLength = template.Contains("{") ? template.IndexOf('{') - 1 : template.Length - 9;
            if (fixedLength < id.Length) throw new Exception("The path " + template + " is too short to redirect.");
            foreach (var file in files) Files[Hash.Path(id + file.Key.Substring(id.Length))] = file.Value;
            return renamed[key] = "*" + id + template.Substring(1 + id.Length);
        }

        // The name depends on the contents, so bodies share what is identical.
        static string NewPath(string path, StoredFile file, Dictionary<string, string> changes)
        {
            byte[] rest = Encoding.UTF8.GetBytes(path + "|" + string.Join("|", changes.Values.OrderBy(v => v, StringComparer.Ordinal)));
            string id = Hash.Folder(file.Segments.Select(s => s.Data).Concat(new[] { rest }));
            if (path.Length < id.Length + 8) throw new Exception("The path " + path + " is too short to redirect.");
            return id + path.Substring(id.Length);
        }

        static StoredFile Redirect(StoredFile file, List<byte[]> texts, Dictionary<string, string> changes)
        {
            var result = new StoredFile { Time = file.Time, Inline = file.Inline, Digest = file.Digest, Segments = new List<Segment>(file.Segments) };
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                if (texts[i] == null) continue;
                var data = (byte[])texts[i].Clone();
                bool changed = false;
                string text = Latin.GetString(data);
                foreach (Match match in Reference.Matches(text).Cast<Match>().Concat(Template.Matches(text).Cast<Match>()))
                {
                    string to;
                    if (!changes.TryGetValue(match.Value.ToLowerInvariant(), out to)) continue;
                    Latin.GetBytes(to).CopyTo(data, match.Index);
                    changed = true;
                }
                // The main part lists the packed size and checksum of the others, which are done by now.
                if (i == 0 && UpdateBuffers(data, file.Segments, result.Segments)) changed = true;
                if (!changed) continue;
                UpdateChecksums(data);
                bool packed = file.Segments[i].Length != file.Segments[i].Size;
                result.Segments[i] = new Segment { Data = packed ? Oodle.Pack(data) : data, Size = data.Length };
            }
            return result;
        }

        // The same file with other contents in one part, which is not a resource of its own.
        public static StoredFile Replace(StoredFile file, int segment, byte[] now)
        {
            var result = new StoredFile { Time = file.Time, Inline = file.Inline, Digest = file.Digest, Segments = new List<Segment>(file.Segments) };
            foreach (int i in new[] { segment, 0 })
            {
                byte[] data = i == segment ? now : (byte[])Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size).Clone();
                if (i == 0) { UpdateBuffers(data, file.Segments, result.Segments); UpdateChecksums(data); }
                bool packed = file.Segments[i].Length != file.Segments[i].Size;
                result.Segments[i] = new Segment { Data = packed ? Oodle.Pack(data) : data, Size = data.Length };
            }
            return result;
        }

        static bool UpdateBuffers(byte[] data, List<Segment> before, List<Segment> after)
        {
            int table = BitConverter.ToInt32(data, 40 + 12 * 5), count = BitConverter.ToInt32(data, 44 + 12 * 5);
            if (count == 0) return false;
            int moved = 0;
            for (int i = 0; i < count; i++)
            {
                int at = table + 24 * i;
                int offset = BitConverter.ToInt32(data, at + 8), size = BitConverter.ToInt32(data, at + 12);
                BitConverter.GetBytes(offset + moved).CopyTo(data, at + 8);
                int number = 1 + i;
                if (number >= after.Count || ReferenceEquals(after[number], before[number])) continue;
                byte[] now = after[number].Data;
                BitConverter.GetBytes(now.Length).CopyTo(data, at + 12);
                BitConverter.GetBytes(Hash.Crc32(now, 0, now.Length)).CopyTo(data, at + 20);
                moved += now.Length - size;
            }
            BitConverter.GetBytes(BitConverter.ToInt32(data, 28) + moved).CopyTo(data, 28);
            BitConverter.GetBytes(Hash.Crc32(data, table, 24 * count)).CopyTo(data, 48 + 12 * 5);
            return true;
        }

        // Every resource in the data, nested ones too, has checksums of its text and its header.
        static void UpdateChecksums(byte[] data)
        {
            for (int at = 0; at + 160 <= data.Length; at++)
            {
                if (data[at] != 'C' || BitConverter.ToUInt32(data, at) != 0x57325243) continue;
                int start = BitConverter.ToInt32(data, at + 40), length = BitConverter.ToInt32(data, at + 44);
                if (start != 160 || length < 0 || at + start + (long)length > data.Length) continue;
                BitConverter.GetBytes(Hash.Crc32(data, at + start, length)).CopyTo(data, at + 48);
                BitConverter.GetBytes(0xDEADBEEFu).CopyTo(data, at + 32);
                BitConverter.GetBytes(Hash.Crc32(data, at, 160)).CopyTo(data, at + 32);
            }
        }
    }

    // Trousers, shorts and underwear that mods add for V.
    public static class Pants
    {
        // The meshes an item for V consists of, each with its versions for other bodies. Empty if the file describes no item.
        public static List<string[]> MeshesOf(StoredFile file)
        {
            var found = new List<string[]>();
            var main = Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size);
            if (main.Length < 160 || BitConverter.ToUInt32(main, 0) != 0x57325243) return found;
            var resource = new Resource(main);
            if (resource.ExportCount == 0 || resource.ExportType(0) != "entEntityTemplate") return found;
            foreach (Segment segment in file.Segments.Skip(1))
            {
                byte[] data = Oodle.Unpack(segment.Data, segment.Size);
                if (data.Length < 32 || BitConverter.ToUInt32(data, 0) == 0x57325243) continue;
                foreach (string path in Paths(data)) { var all = Versions(path); if (all.Length > 0) found.Add(all); }
            }
            return found;
        }

        // The files that a compiled entity refers to.
        static List<string> Paths(byte[] data)
        {
            var found = new List<string>();
            if (BitConverter.ToUInt16(data, 2) != 7) return found;
            int from = BitConverter.ToInt32(data, 8), to = BitConverter.ToInt32(data, 12);
            int start = 32 + 4 + 8 * BitConverter.ToUInt16(data, 34);
            for (int at = start + from; at + 4 <= start + to && at + 4 <= data.Length; at += 4)
            {
                uint place = BitConverter.ToUInt32(data, at);
                int text = start + (int)(place & 0x7FFFFF), length = (int)(place >> 23 & 0xFF);
                if (text + length <= data.Length) found.Add(Encoding.GetEncoding(28591).GetString(data, text, length).TrimEnd('\0'));
            }
            return found;
        }

        // Newer mods leave gaps in the path, which ArchiveXL fills for each player.
        public static string[] Versions(string path)
        {
            path = path.TrimStart('*').Replace('/', '\\').ToLowerInvariant().Replace("{gender}", "m");
            if (!path.EndsWith(".mesh") || path.Contains("_pwa_")) return new string[0];
            return Rules.Current.Bodies.Select(b => path.Replace("{body}", b)).Where(v => !v.Contains("{")).Distinct().ToArray();
        }

        public class Kind { public string Id, Label, Name, Bulge, Open; }

        // How the menu lists a model. id: what the settings remember, the same for all editions and for both forms of the front.
        public static Kind Describe(string path, string mod)
        {
            string file = path.Substring(path.LastIndexOf('\\') + 1).Replace(".mesh", "");
            var front = Regex.Match(file, "_?(no_?|has_?)?bulge");
            var kind = new Kind { Bulge = !front.Success ? "" : front.Groups[1].Value.StartsWith("no") ? "0" : "1" };
            string plain = front.Success ? file.Remove(front.Index, front.Length) : file;
            kind.Name = Regex.Replace(Regex.Replace(plain, @"^(l\d_+(\d+_+)?)", ""), @"(^|_)(pma|ma|m)(?=_|$)|_base_body|_\d$", "").Trim('_').Replace("__", "_").Replace('_', ' ');
            // A folder for each type, whatever the edition.
            foreach (Rules.Item item in Rules.Current.Pants)
            {
                Match match = item.Path.Match(path);
                if (!match.Success) continue;
                string type = match.Groups[1].Value;
                kind.Id = item.Id + type;
                kind.Label = char.ToUpperInvariant(type[0]) + type.Substring(1) + " (" + item.Mod + ")";
                return kind;
            }
            kind.Id = path.Substring(0, path.LastIndexOf('\\') + 1) + plain;
            kind.Label = kind.Name.Length == 0 ? mod : char.ToUpperInvariant(kind.Name[0]) + kind.Name.Substring(1) + " (" + mod + ")";
            return kind;
        }

        // The skin of a body from the ankles to the belly, to measure clothes on it.
        public class Surface
        {
            const int Count = 24000;
            readonly float[][] points = new float[Count][], normals = new float[Count][];

            public Surface(StoredFile body)
            {
                var all = Groin.Triangles(body).Where(t => t.All(p => p[2] > 0.03f && p[2] < 1.25f && Math.Abs(p[0]) < 0.32f)).ToList();
                if (all.Count == 0) throw new Exception("this body has no legs");
                var across = all.Select(Across).ToArray();
                // Some meshes list their corners the other way round. Seen from the middle of a leg, the skin faces outwards.
                double outwards = 0;
                foreach (int side in new[] { -1, 1 })
                {
                    var leg = Enumerable.Range(0, all.Count).Where(i => all[i][0][0] * side > 0 && all[i][0][2] < 0.8f).ToList();
                    if (leg.Count == 0) continue;
                    float x = leg.Average(i => all[i][0][0]), y = leg.Average(i => all[i][0][1]);
                    outwards += leg.Sum(i => (double)((all[i][0][0] - x) * across[i][0] + (all[i][0][1] - y) * across[i][1]));
                }
                float sign = outwards < 0 ? -1 : 1;
                var sums = new double[all.Count];
                double sum = 0;
                for (int i = 0; i < all.Count; i++) sums[i] = sum += Length(across[i]);
                // Always the same points, so that a new scan gives the same result.
                var random = new Random(1);
                for (int n = 0; n < Count; n++)
                {
                    int i = Array.BinarySearch(sums, random.NextDouble() * sum);
                    if (i < 0) i = Math.Min(~i, all.Count - 1);
                    float a = (float)random.NextDouble(), b = (float)random.NextDouble(), length = Length(across[i]);
                    if (a + b > 1) { a = 1 - a; b = 1 - b; }
                    var t = all[i];
                    points[n] = Enumerable.Range(0, 3).Select(k => t[0][k] + a * (t[1][k] - t[0][k]) + b * (t[2][k] - t[0][k])).ToArray();
                    normals[n] = across[i].Select(v => length > 0 ? sign * v / length : 0).ToArray();
                }
            }

            static float[] Across(float[][] t)
            {
                float ax = t[1][0] - t[0][0], ay = t[1][1] - t[0][1], az = t[1][2] - t[0][2], bx = t[2][0] - t[0][0], by = t[2][1] - t[0][1], bz = t[2][2] - t[0][2];
                return new[] { ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx };
            }
            static float Length(float[] v) { return (float)Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]); }

            // Millimetres. depth: how far the cloth is inside the body at the worst places, without the last hundredth, which is
            // mostly seams. gap: how far it usually is from the skin.
            public void Measure(List<float[]> cloth, out float depth, out float gap)
            {
                var distances = new float[cloth.Count];
                const int share = 100;
                Work.Map(Enumerable.Range(0, (cloth.Count + share - 1) / share).ToList(), part => {
                for (int c = part * share; c < Math.Min(cloth.Count, (part + 1) * share); c++)
                {
                    float x = cloth[c][0], y = cloth[c][1], z = cloth[c][2], least = float.MaxValue;
                    int best = 0;
                    for (int i = 0; i < Count; i++)
                    {
                        float[] p = points[i];
                        float dx = p[0] - x, dy = p[1] - y, dz = p[2] - z, d = dx * dx + dy * dy + dz * dz;
                        if (d < least) { least = d; best = i; }
                    }
                    distances[c] = 1000 * ((x - points[best][0]) * normals[best][0] + (y - points[best][1]) * normals[best][1] + (z - points[best][2]) * normals[best][2]);
                }
                return 0; });
                Array.Sort(distances);
                depth = -distances[distances.Length / 100];
                gap = distances[distances.Length / 2];
            }
        }

        // Measured with the refits of PinkyDude's Undies: on their own body they sink in up to 0.7 mm, on others mostly 2 to 15.
        const float Clean = 0.9f, Closer = 0.5f;

        // Of the versions that stay outside the body the closest one, else the one that sinks in least. usual: the version for the
        // game's body, which is only replaced by one that is clearly closer, or -1.
        public static int Best(float[] depths, float[] gaps, int usual)
        {
            var clean = Enumerable.Range(0, depths.Length).Where(i => depths[i] < Clean).ToList();
            if (clean.Count == 0) return Enumerable.Range(0, depths.Length).OrderBy(i => depths[i]).First();
            int closest = clean.OrderBy(i => gaps[i]).First();
            return clean.Contains(usual) && gaps[usual] - gaps[closest] < Closer ? usual : closest;
        }

        // Goes around the hips and ends at the waist: the waistband crosses the middle of the front. Tops, belts and
        // single straps do not. Returns the front of the hips (which can be a negative number), or null when these
        // are not worn at the waist.
        private static float? Waistband(List<float[]> all)
        {
            if (all.Count == 0 || all.Max(p => p[2]) > 1.25f) return null;
            var hips = all.Where(p => p[2] > 0.85f && p[2] < 1.1f).ToList();
            if (hips.Count == 0 || hips.Max(p => p[0]) < 0.12f || hips.Min(p => p[0]) > -0.12f || hips.Max(p => p[1]) - hips.Min(p => p[1]) < 0.12f) return null;
            float middle = (hips.Max(p => p[1]) + hips.Min(p => p[1])) / 2;
            return all.Any(p => p[1] > middle && Math.Abs(p[0]) < 0.04f && p[2] > 0.95f) ? middle : (float?)null;
        }

        // Where the cloth crosses the middle of the body: a few points on the line through each triangle that does. A coarse mesh
        // can cover the groin without having a point of its own there.
        public static List<float[]> MiddleLine(IEnumerable<float[][]> triangles)
        {
            var found = new List<float[]>();
            foreach (float[][] t in triangles)
            {
                var cuts = new List<float[]>();
                for (int i = 0; i < 3; i++)
                {
                    float[] a = t[i], b = t[(i + 1) % 3];
                    if (a[0] == 0f) cuts.Add(a);
                    if (a[0] * b[0] >= 0f) continue;
                    float share = a[0] / (a[0] - b[0]);
                    cuts.Add(new[] { 0f, a[1] + share * (b[1] - a[1]), a[2] + share * (b[2] - a[2]) });
                }
                for (int i = 1; i < cuts.Count; i++)
                    for (int step = 0; step <= 20; step++)
                        found.Add(new[] { 0f, cuts[i - 1][1] + step / 20f * (cuts[i][1] - cuts[i - 1][1]), cuts[i - 1][2] + step / 20f * (cuts[i][2] - cuts[i - 1][2]) });
            }
            return found;
        }

        // The cloth covers the groin in front: it crosses the middle just below the waistband. The back band of the
        // pants also crosses the middle, so only points in front of the hips count.
        private static bool CoversTheGroin(IEnumerable<float[]> all, float middle)
        {
            return all.Any(p => p[1] > middle && Math.Abs(p[0]) < 0.015f && p[2] > 0.88f && p[2] < 0.94f);
        }

        // Closed pants: men who wear them get no penis. Nor are trousers that are lowered in front, where the opening
        // is at the top rather than at the groin. line: from MiddleLine.
        public static bool AreWorn(IEnumerable<float[]> points, IEnumerable<float[]> line)
        {
            var all = points.ToList();
            float? middle = Waistband(all);
            return middle != null && CoversTheGroin(all.Concat(line), middle.Value);
        }

        // Pants with an open fly: the waistband is there, but nothing crosses the middle at the groin, while cloth
        // borders the opening on both sides. These are offered as NSFW and the man does get a penis.
        public static bool IsOpen(IEnumerable<float[]> points, IEnumerable<float[]> line)
        {
            var all = points.ToList();
            float? middle = Waistband(all);
            if (middle == null || CoversTheGroin(all.Concat(line), middle.Value)) return false;
            return new[] { -1, 1 }.All(side => all.Any(p => p[1] > middle.Value && p[2] > 0.85f && p[2] < 0.94f && p[0] * side > 0.02f && p[0] * side < 0.12f));
        }
    }

    public partial class Finder
    {
        const string Player = "base\\characters\\common\\player_base_bodies\\player_man_average\\";
        const string Body = Player + "t0_000_pma_base__full.mesh";
        const string Npc = "base\\characters\\common\\base_bodies\\";
        static readonly string[] Arms = { Player + "arms_hq\\a0_000_pma_base_hq__l.mesh", Player + "arms_hq\\a0_000_pma_base_hq__r.mesh" };
        // The bodies average and big men have. Keep in step with IsBody and IsBigBody in BodyTweaks.reds.
        static readonly string[] Average = { Npc + "man_average\\t0_000_ma_base__full.mesh", Npc + "man_average\\t0_002_ma_muscular__full.mesh",
            Npc + "man_average\\t0_000_ma_base__full_lc.mesh", Npc + "man_average\\t0_000_ma_base__full_hql.mesh" };
        static readonly string[] Big = { Npc + "man_big\\t0_000_mb_base__full.mesh", Npc + "man_big\\t0_003_mb_boxer__full.mesh" };
        static readonly string[] BigNames = { "ordinary body", "boxer body" };
        const int NpcParts = 11;
        // How far a body may bulge beyond the NPC's and still count as the same part, in metres.
        const float Reach = 0.06f;

        readonly Action<string> log;
        readonly List<string> list = new List<string>();
        readonly SortedDictionary<ulong, StoredFile> output = new SortedDictionary<ulong, StoredFile>();
        List<GameArchive> game;
        string[] active;
        bool hasArchiveXL;
        // Penis models the game loads from the mod itself, by the name the menu remembers them with.
        readonly Dictionary<string, StoredFile> direct = new Dictionary<string, StoredFile>();

        // For the log: what each archive was good for, or why not.
        readonly Dictionary<GameArchive, List<string>> notes = new Dictionary<GameArchive, List<string>>();
        // Why IsGenitalPart refused a mesh, if that is worth telling.
        string refused;

        Finder(Action<string> log) { this.log = log; }

        void Note(GameArchive mod, string text)
        {
            List<string> all;
            if (!notes.TryGetValue(mod, out all)) notes[mod] = all = new List<string>();
            if (!all.Contains(text)) all.Add(text);
        }

        // active: the folders with the archives that the game loads. hasArchiveXL: whether the game loads that plugin.
        // chosen: the clothes to copy. targetClothes: the list of all clothes.
        public static int Run(string gamePath, string[] active, string[] archives, string[] names, Chosen chosen, string targetArchive, string targetList, string targetClothes, Action<string> log,
            bool rescanGame, bool hasArchiveXL)
        {
            // What fails after the user has cancelled says nothing about the mods.
            Action<string> write = line => { if (!Work.IsCancelled) log(line); };
            try { return new Finder(write) { active = active, hasArchiveXL = hasArchiveXL }.Find(gamePath, archives, names, chosen, targetArchive, targetList, targetClothes, rescanGame); }
            finally { Copier.Forget(); }
        }

        // Opens the archives of the game, and those of the mods, which are returned.
        List<GameArchive> Open(string gamePath, string[] archives, string[] names)
        {
            Oodle.Load(gamePath);
            game = new[] { "content", "ep1" }.Select(f => Path.Combine(gamePath, "archive\\pc", f)).Where(Directory.Exists)
                .SelectMany(f => Directory.GetFiles(f, "*.archive").OrderBy(x => x, StringComparer.Ordinal)).Select(f => new GameArchive(f, "game")).ToList();
            if (!game.Any(a => a.Has(Average[0]))) throw new Exception("The game's files were not found in " + gamePath);

            var mods = new List<GameArchive>();
            for (int i = 0; i < archives.Length; i++)
            {
                try { mods.Add(new GameArchive(archives[i], names[i])); }
                catch (Exception e) { log("  Skipped " + names[i] + ": " + e.Message); }
            }
            return mods;
        }

        int Find(string gamePath, string[] archives, string[] names, Chosen chosen, string targetArchive, string targetList, string targetClothes, bool rescanGame)
        {
            List<GameArchive> mods = Open(gamePath, archives, names);
            var bodies = mods.Where(m => m.Has(Body)).ToList();
            // The largest first: a framework is more likely to be complete than a mod that carries a part of it.
            var helpers = mods.OrderByDescending(m => m.Hashes.Count).ToList();
            var original = new Copier(null, null, game, new List<GameArchive>());
            foreach (string path in Average.Concat(Big).Concat(Arms).Concat(new[] { Body })) original.Copy(path);

            var done = new HashSet<string>();
            var bones = new HashSet<string>(Average.Take(1).Concat(Arms).Concat(new[] { Body }).SelectMany(p => ReadGame(p).Bones));
            Mesh npc = ReadGame(Average[0]);
            var skins = new Dictionary<GameArchive, bool>();
            int found = 0;
            // Bodies of the same shape with the same skin would look alike. The one that uses the game's files comes first.
            var looks = new HashSet<string>();
            var later = new List<Action>();

            Work.Begin("Bodies and skins", bodies.Count);
            foreach (GameArchive mod in bodies)
            {
                Work.Current++;
                Note(mod, "a body for V");
                try
                {
                    var before = new Copier(null, mod, game, helpers);
                    if (AddBody(mod.Name, before, null, mod, npc, bones, original.Missing, done)) found++;
                    if (before.Missing.Except(original.Missing).Any()) continue;
                    HashSet<string> plain = before.PlainSkinFiles(new[] { Body });
                    plain.ExceptWith(original.Missing);
                    // A body with textures of its own only inherits the game's as defaults, which are not visible.
                    if (plain.Any(p => p.EndsWith(".xbm") && !game.Any(a => a.Has(p)))) plain.RemoveWhere(p => game.Any(a => a.Has(p)));
                    string shape = Shape(mod);
                    foreach (GameArchive one in mods.Where(m => IsSkin(m, plain, skins)))
                    {
                        GameArchive skin = one, body = mod;
                        string look = shape + skin.Contents;
                        Action add = () =>
                        {
                            if (looks.Contains(look)) { Note(skin, "with " + body.Name + " it looks like an entry that is listed already"); return; }
                            if (!AddBody(body.Name + " + " + skin.Name, new Copier(skin, body, game, helpers), skin, body, npc, bones, original.Missing, done)) return;
                            looks.Add(look);
                            found++;
                        };
                        if (!plain.Any(p => p.EndsWith(".xbm") && skin.Has(p))) { later.Add(add); continue; }
                        // One skin that cannot be read must not cost the body its other ones.
                        try { add(); }
                        catch (Exception e) { log("  Skipped " + body.Name + " + " + skin.Name + ": " + e.Message); }
                    }
                }
                catch (Exception e) { log("  Skipped " + mod.Name + ": " + e.Message); }
            }
            foreach (Action add in later)
            {
                try { add(); }
                catch (Exception e) { log("  Skipped: " + e.Message); }
            }
            HashSet<string> plainNpc = original.PlainSkinFiles(Average.Concat(Big));
            plainNpc.ExceptWith(original.Missing);
            foreach (GameArchive skin in mods.Where(m => IsSkin(m, plainNpc, skins)))
            {
                var copier = new Copier(skin, null, game, helpers);
                List<string> lines;
                try { lines = Redirections(copier, Average.Concat(Big)); }
                catch (Exception e) { log("  Skipped " + skin.Name + ": " + e.Message); continue; }
                if (lines.Count == 0) { Note(skin, "changes nothing on the game's own bodies"); continue; }
                if (!done.Add(string.Join("|", lines))) { Note(skin, "the same skin for the game's own bodies is listed already"); continue; }
                Keep(copier);
                list.Add("S\t" + skin.Name);
                list.AddRange(lines);
                log("  Skin: " + skin.Name + (lines.Any(l => l.EndsWith("\t1")) ? "  (average and big men)" : "  (average men)"));
                found++;
            }

            DistinctNames();

            Work.Begin("Penis models", game.Count + mods.Count);
            Genitals(mods, targetList, rescanGame);
            Work.Begin("Pants", 0);
            try { AddPants(mods, helpers, original.Missing); }
            catch (Exception e) { log("  No pants: " + e.Message); }
            Work.Begin("Pubic hair", 0);
            try { PubicHair(); }
            catch (Exception e) { log("  No pubic hair: " + e.Message); }

            // Last, so that the rest of the archive does not depend on it.
            List<string> clothes = null;
            try { clothes = DoClothes(mods, helpers, original.Missing, chosen); }
            catch (Exception e) { log("  No clothes: " + e.Message); }

            Work.Check();
            if (clothes != null) File.WriteAllLines(targetClothes, clothes, new UTF8Encoding(false));
            log("");
            log("Files that were searched, and what they were good for:");
            foreach (GameArchive mod in mods)
            {
                List<string> all;
                log("  " + mod.Name + "  [" + mod.FilePath + ", " + mod.Hashes.Count + " files]: " + (notes.TryGetValue(mod, out all) ? string.Join("; ", all) : "nothing for men in it"));
            }
            if (found == 0 && output.Count == 0) return 0;
            string temporary = targetArchive + ".new";
            // A game without any mods does not have this folder.
            Directory.CreateDirectory(Path.GetDirectoryName(targetArchive));
            Work.Begin("Writing the archive", output.Count);
            GameArchive.Write(temporary, output);
            if (File.Exists(targetArchive)) File.Delete(targetArchive);
            File.Move(temporary, targetArchive);
            // Last, so the menu never lists a body that is not there.
            File.WriteAllLines(targetList, list, new UTF8Encoding(false));
            log("");
            log(output.Count + " files, " + new FileInfo(targetArchive).Length / 1000000 + " MB: " + targetArchive);
            return found;
        }

        // The menu remembers bodies by name, but two versions of a mod have the same one: the others are numbered.
        void DistinctNames()
        {
            var used = new HashSet<string>(list.Where(l => l.StartsWith("B\t") || l.StartsWith("S\t")).Select(l => l.Substring(2)));
            var seen = new HashSet<string>();
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i].StartsWith("B\t") && !list[i].StartsWith("S\t")) continue;
                string name = list[i].Substring(2);
                if (seen.Add(name)) continue;
                int number = 2;
                while (!used.Add(name + " (" + number + ")")) number++;
                list[i] = list[i].Substring(0, 2) + name + " (" + number + ")";
                log("  Two different ones are called " + name + ". One is listed as " + list[i].Substring(2) + ".");
            }
        }

        // Several mods can ship the same model. The digest in a mod archive is not always the content of one
        // entry, so the shape is compared instead: the points of every piece of the mesh, hashed.
        static string MeshShape(StoredFile file)
        {
            var mesh = new Mesh(file);
            byte[] all = new byte[mesh.Chunks.Sum(c => c.Vertices.Length * 12)];
            int at = 0;
            foreach (var chunk in mesh.Chunks)
                foreach (float[] point in chunk.Vertices)
                    for (int axis = 0; axis < 3; axis++)
                    {
                        BitConverter.GetBytes(point[axis]).CopyTo(all, at);
                        at += 4;
                    }
            using (var sha = SHA1.Create()) return BitConverter.ToString(sha.ComputeHash(all));
        }

        // The menu remembers a choice by this path, so it must not depend on which other mods the run found.
        static string Target(string shape) { return "mnb\\genitals\\" + shape.Replace("-", "").Substring(0, 16).ToLowerInvariant() + ".mesh"; }

        void CheckArchiveXL(StoredFile file)
        {
            if (!hasArchiveXL && Copier.NeedsArchiveXL(file)) throw new Exception("it needs ArchiveXL, which is not installed");
        }

        // The original of Bag of Dicks, before the mods with copies of it. ArchiveXL joins its skins to the models while the game
        // runs, by the paths in its .xl file. A copy of ours would have none, so the game gets the mod's own paths. That only
        // works with the mod installed; one that is just downloaded is left to the copies.
        void AddInstalled(List<GameArchive> mods, HashSet<string> known)
        {
            foreach (Rules.Installed one in Rules.Current.InstalledMods)
            {
                string installed = active.FirstOrDefault(f => File.Exists(Path.Combine(f, one.File)));
                if (installed == null) continue;
                GameArchive mod = mods.FirstOrDefault(m => m.Has(one.Skins) && File.Exists(Path.Combine(installed, Path.GetFileName(m.FilePath))));
                if (mod == null) continue;
                if (!hasArchiveXL) { log("  Skipped the skins of " + one.Name + ": they need ArchiveXL, which is not installed."); continue; }
                foreach (Rules.Size size in one.Sizes)
                {
                    try
                    {
                        if (!mod.Has(size.Path)) continue;
                        StoredFile file = mod.Read(Hash.Path(size.Path));
                        string shape = MeshShape(file);
                        Note(mod, "penis models");
                        if (!known.Add(shape)) continue;
                        direct[Target(shape)] = file;
                        list.AddRange(Lines(one.Name + " (" + size.Name + ")", Target(shape), new Mesh(file).Chunks.Sum(c => c.Vertices.Length), "", file, mod.Read(Hash.Path(one.Skins)), size.Path));
                        log("Genitals: " + one.Name + ", " + size.Name + ", from the installed mod itself.");
                    }
                    catch (Exception e) { log("  Skipped a model in " + mod.Name + ": " + e.Message); }
                }
            }
        }

        // Mods whose files never say what they are, so IsGenitalPart cannot know them. They are found by their paths, only the
        // models made for a man with the game's body. Their skins have names of their own. Colours: which one comes closest to
        // each of the six plain tones, in the order of PlainSkin.Tones (measured from the textures and the game's tints).
        void AddNamed(List<GameArchive> mods, List<GameArchive> helpers, HashSet<string> known, Groin groin, List<string> modLines)
        {
            var copiers = new Dictionary<GameArchive, Copier>();
            foreach (Rules.Model model in Rules.Current.Models)
            {
                GameArchive archive = mods.FirstOrDefault(m => m.Has(model.Path));
                if (archive == null) continue;
                try
                {
                    StoredFile file = archive.Read(Hash.Path(model.Path));
                    var mesh = new Mesh(file);
                    // Another version of the mod may have other skins.
                    if (!mesh.IsUsable || model.Colours.Split(',').Except(mesh.Skins).Any()) throw new Exception(model.Name + " is not the version this was made for");
                    string shape = MeshShape(file);
                    Note(archive, "penis models");
                    if (known.Contains(shape)) continue;
                    CheckArchiveXL(file);
                    if (!copiers.ContainsKey(archive)) copiers[archive] = new Copier(null, archive, game, helpers);
                    StoredFile whole = copiers[archive].CopyMesh(file), copy = groin.Fit(whole);
                    known.Add(shape);
                    string target = Target(shape);
                    output[Hash.Path(target)] = copy;
                    int vertices = mesh.Chunks.Sum(c => c.Vertices.Length);
                    string box = string.Join("x", Enumerable.Range(0, 3).Select(a => (int)Math.Round((mesh.Chunks.Max(c => c.Vertices.Max(p => p[a])) - mesh.Chunks.Min(c => c.Vertices.Min(p => p[a]))) * 100)));
                    list.AddRange(Lines(model.Name, target, vertices, box, file, null, "", "", model.Colours));
                    AddBig(whole, target, model.Name);
                    modLines.Add("M\t" + archive.Name + "\t" + Hash.Path(model.Path) + "\t" + model.Name + "\t" + vertices + "\t" + box);
                    log("Genitals: " + model.Name + ", " + vertices + " vertices, " + box + " cm.");
                }
                catch (Exception e) { log("  Skipped a model in " + archive.Name + ": " + e.Message); }
            }
            foreach (Copier copier in copiers.Values) Keep(copier);
        }

        // The last field of a G line: 1 if the model lacks some of the plain skin tones, so it matches only a few men.
        // The next field is that tone if there is only one and it is known, because it is built in.
        static string FewTones(StoredFile file)
        {
            if (!PlainSkin.Tones.Except(new Mesh(file).Skins).Any()) return "\t0\t";
            string text = Encoding.GetEncoding(28591).GetString(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            var tones = Regex.Matches(text, @"\\male_(0\d_[a-z]+_[a-z]+)\.mi").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            return "\t1\t" + (tones.Count == 1 && PlainSkin.Tones.Contains(tones[0]) ? tones[0] : "");
        }

        // The lines for the menu. Some models hold several variants in the same place, of which only one may be shown: parts
        // of the same detail level with nearly the same number of points. The last field is the bit of that part, 0 for all.
        // skins: the file that has them, if it is another one. direct: the path to use in the game instead of a copy of ours.
        // dangle: the path of the copy that keeps the joints, for models that can jiggle.
        // colours: its skins for the six plain tones, for models that call them something else.
        static List<string> Lines(string name, string target, int vertices, string box, StoredFile file, StoredFile skins = null, string direct = "", string dangle = "", string colours = "")
        {
            var chunks = new Mesh(file).Chunks;
            string tones = colours != "" ? "\t0\t" : FewTones(skins ?? file), end = "\t" + direct + "\t" + dangle + "\t" + colours;
            int most = chunks.Max(c => c.Vertices.Length), least = chunks.Min(c => c.Vertices.Length);
            if (chunks.Count < 2 || least < 400 || most - least > most / 100 || chunks.Any(c => c.Level != chunks[0].Level))
                return new List<string> { "G\t" + name + "\t" + target + "\t" + vertices + "\t" + box + tones + "\t0" + end };
            string id = Path.GetFileNameWithoutExtension(target.Substring(target.LastIndexOf('\\') + 1));
            // Other mods contain copies of these models. The menu remembers them by the original's name.
            Rules.Installed known = Rules.Current.InstalledMods.FirstOrDefault(m => m.Variants.Length == chunks.Count && m.Sizes.Any(s => s.Id == id));
            return chunks.Select((chunk, i) =>
            {
                string measure = string.Join("x", Enumerable.Range(0, 3).Select(a => (int)Math.Round((chunk.Vertices.Max(p => p[a]) - chunk.Vertices.Min(p => p[a])) * 100)));
                string shown = known != null ? known.Name + " (" + known.Sizes.First(s => s.Id == id).Name + ", " + known.Variants[i] + ")" : name + ", variant " + (i + 1);
                return "G\t" + shown + "\t" + target + "\t" + chunk.Vertices.Length + "\t" + measure + tones + "\t" + (1 << i) + end;
            }).ToList();
        }

        class Version { public StoredFile File; public GameArchive From; public List<float[]> Points; }
        class Model { public Pants.Kind Kind; public string Path; public string Colours; public List<Version> Versions = new List<Version>(); }

        // W lines: pants from a mod for the menu: what the settings remember, label, name of the model, path, front (0 flat, 1 with a
        // bulge, empty if there is only one), colours, open fly (1 if it is open in front, empty otherwise). V lines: that path, a body,
        // and the path of the version that fits this body better.
        void AddPants(List<GameArchive> mods, List<GameArchive> helpers, HashSet<string> knownMissing)
        {
            var joints = new HashSet<string>(ReadGame(Average[0]).Bones);
            var models = new List<Model>();
            var seen = new HashSet<string>();
            foreach (GameArchive mod in mods)
            {
                foreach (ulong hash in mod.EntityCandidates())
                {
                    List<string[]> items;
                    try { if (mod.TypeOf(hash) != "entEntityTemplate") continue; items = Pants.MeshesOf(mod.Read(hash)); }
                    catch (Exception e) { Note(mod, "an item could not be read: " + e.Message); continue; }
                    foreach (string[] paths in items)
                    {
                        // The game's own files are in the menu anyway.
                        if (!paths.Any(p => mod.Has(p)) || paths.Any(p => game.Any(g => g.Has(p))) || !seen.Add(paths[0])) continue;
                        try
                        {
                            Model model = ReadPants(mod, mods, paths, joints);
                            if (model != null) { models.Add(model); Note(mod, "pants"); }
                            else Note(mod, "clothes that are no pants, or do not cover a man's groin");
                        }
                        catch (Exception e) { log("  Skipped " + paths[0].Substring(paths[0].LastIndexOf('\\') + 1) + " in " + mod.Name + ": " + e.Message); }
                    }
                }
            }
            if (models.Count == 0) return;
            foreach (var pair in models.GroupBy(m => m.Kind.Id + "|" + m.Kind.Name)) if (pair.Select(m => m.Kind.Bulge).Distinct().Count() < 2) foreach (Model m in pair) m.Kind.Bulge = "";

            // The bodies men can have, those of one shape together. The first one is the game's usual body.
            var bodies = new List<KeyValuePair<string, List<string>>>();
            var files = new List<StoredFile>();
            var labels = new List<string>();
            Action<string, string, StoredFile> addBody = (path, label, file) =>
            {
                string shape = MeshShape(file);
                int at = bodies.FindIndex(b => b.Key == shape);
                if (at >= 0) { bodies[at].Value.Add(path); return; }
                bodies.Add(new KeyValuePair<string, List<string>>(shape, new List<string> { path }));
                files.Add(file);
                labels.Add(label);
            };
            foreach (string path in Average) if (game.Any(a => a.Has(path))) addBody(path, path.Contains("muscular") ? "the game's muscular body" : "the game's body", game.First(a => a.Has(path)).Read(Hash.Path(path)));
            for (int i = 1; i < list.Count; i++)
                if (list[i].StartsWith("P\t") && list[i - 1].StartsWith("B\t")) addBody(list[i].Substring(2), list[i - 1].Substring(2), output[Hash.Path(list[i].Substring(2))]);
            var surfaces = files.Select(f => new Pants.Surface(f)).ToList();

            foreach (Model model in models.OrderBy(m => m.Kind.Label, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Kind.Name, StringComparer.Ordinal))
            {
                try
                {
                    var best = new int[surfaces.Count];
                    var remarks = new List<string>();
                    for (int b = 0; b < surfaces.Count; b++)
                    {
                        var depths = new float[model.Versions.Count];
                        var gaps = new float[model.Versions.Count];
                        for (int v = 0; v < depths.Length; v++) surfaces[b].Measure(model.Versions[v].Points, out depths[v], out gaps[v]);
                        best[b] = Pants.Best(depths, gaps, b == 0 ? -1 : best[0]);
                        if (b == 0 && depths[best[0]] > Rules.Current.Limit("pants too deep")) throw new Exception("it does not fit a man");
                        if (best[b] != best[0]) remarks.Add(labels[b] + " gets the version of " + model.Versions[best[b]].From.Name);
                        else if (depths[best[b]] > Rules.Current.Limit("pants noticeable")) remarks.Add("sinks into " + labels[b] + " in places, a refit for that body may help");
                    }
                    var targets = new Dictionary<int, string>();
                    var copies = new Dictionary<string, StoredFile>();
                    var copiers = new List<Copier>();
                    foreach (int v in best.Distinct())
                    {
                        var copier = new Copier(null, model.Versions[v].From, game, helpers);
                        StoredFile copy = copier.CopyMesh(model.Versions[v].File);
                        var missing = copier.Missing.Except(knownMissing).ToList();
                        if (missing.Count > 0) throw new Exception("it needs another mod that was not found, for " + missing[0]);
                        copiers.Add(copier);
                        // Editions can have the same shape in other colours, so the path counts too.
                        using (var sha = SHA1.Create())
                            targets[v] = "mnb\\garments\\" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(model.Path + "|" + MeshShape(copy))), 0, 8).Replace("-", "").ToLowerInvariant() + ".mesh";
                        copies[targets[v]] = copy;
                    }
                    foreach (Copier copier in copiers) Keep(copier);
                    foreach (var copy in copies) output[Hash.Path(copy.Key)] = copy.Value;
                    list.Add(Row.Of("W", model.Kind.Id, model.Kind.Label, model.Kind.Name, targets[best[0]], model.Kind.Bulge, model.Colours, model.Kind.Open));
                    for (int b = 1; b < best.Length; b++)
                        if (targets[best[b]] != targets[best[0]]) foreach (string path in bodies[b].Value) list.Add("V\t" + targets[best[0]] + "\t" + path + "\t" + targets[best[b]]);
                    log("Pants: " + model.Kind.Label + ", " + model.Kind.Name + (model.Kind.Bulge == "1" ? " with a bulge" : "") + (model.Kind.Open == "1" ? ", open in front" : "") + ", " + model.Colours.Split(',').Length + " colours"
                        + (remarks.Count > 0 ? "; " + string.Join("; ", remarks.Distinct()) : "") + ".");
                }
                catch (Exception e) { log("  Skipped the pants " + model.Kind.Label + ", " + model.Kind.Name + ": " + e.Message); }
            }
        }

        // Null if it is something else than pants.
        Model ReadPants(GameArchive mod, List<GameArchive> mods, string[] paths, HashSet<string> joints)
        {
            Model model = null;
            var shapes = new HashSet<string>();
            // The mod itself first. Refits are other archives with the same path.
            foreach (string path in paths)
                foreach (GameArchive from in new[] { mod }.Concat(mods.Where(m => m != mod)))
                {
                    if (!from.Has(path)) continue;
                    try
                    {
                        StoredFile file = from.Read(Hash.Path(path));
                        var mesh = new Mesh(file);
                        if (!mesh.IsUsable || !mesh.HasJoints) continue;
                        var points = mesh.Chunks.Where(c => (c.Level & 1) != 0).SelectMany(c => c.Vertices).ToArray();
                        if (model == null)
                        {
                            var line = Pants.MiddleLine(Groin.Triangles(file));
                            bool closed = Pants.AreWorn(points, line), open = !closed && Pants.IsOpen(points, line);
                            if (!closed && !open) return null;
                            List<string> colours = mesh.Skins.Where(Mesh.IsRealSkin).ToList();
                            if (colours.Count == 0 || IsDynamic(file)) throw new Exception("its colours only exist while the game runs");
                            model = new Model { Kind = Pants.Describe(path, mod.Name), Path = path, Colours = string.Join(",", colours) };
                            model.Kind.Open = open ? "1" : "";
                        }
                        CheckArchiveXL(file);
                        var foreign = Mesh.UsedJoints(file).Except(joints).ToList();
                        if (foreign.Count > 0)
                        {
                            if (model.Versions.Count == 0) throw new Exception("it uses joints NPCs do not have, such as " + foreign[0]);
                            Note(from, "its version of " + model.Kind.Label + " uses joints NPCs do not have, such as " + foreign[0]);
                            continue;
                        }
                        if (model.Colours.Split(',').Except(mesh.Skins).Any()) { Note(from, "its version of " + model.Kind.Label + " lacks some of the colours"); continue; }
                        if (!shapes.Add(MeshShape(file))) { Note(from, "its version of " + model.Kind.Label + " has the same shape as another one"); continue; }
                        if (from != mod) Note(from, "a version of " + model.Kind.Label + " for other bodies");
                        model.Versions.Add(new Version { File = file, From = from, Points = Sample(points, 1500) });
                    }
                    catch (Exception e)
                    {
                        // One refit that cannot be read must not cost the original and the other refits.
                        if (model == null || model.Versions.Count == 0) throw;
                        log("  Skipped the version of " + model.Kind.Label + " in " + from.Name + ": " + e.Message);
                    }
                }
            return model;
        }

        // The game's own patch of pubic hair for V, laid on every body with every penis model. All shapes and colours are skins of
        // this one mesh. Mods only ship it adjusted to their bodies, and better textures from mods replace the game's by themselves.
        // H lines: the path of a body, and how the names of its patches begin. The name of the penis file follows, or "none.mesh".
        void PubicHair()
        {
            const string patch = Player + "genitals\\i0_000_pma_base__penis_hairstyle_01.mesh";
            GameArchive owner = game.FirstOrDefault(a => a.Has(patch));
            if (owner == null) throw new Exception("the game's mesh for it was not found");
            var hair = new Groin.Hair(new Groin(game.First(a => a.Has(Average[0])).Read(Hash.Path(Average[0]))), owner.Read(Hash.Path(patch)));

            var bodies = new List<KeyValuePair<string, StoredFile>>();
            foreach (string path in Average) if (game.Any(a => a.Has(path))) bodies.Add(new KeyValuePair<string, StoredFile>(path, game.First(a => a.Has(path)).Read(Hash.Path(path))));
            // The first mesh of an entry is the body, the others are arms.
            for (int i = 1; i < list.Count; i++)
                if (list[i].StartsWith("P\t") && list[i - 1].StartsWith("B\t")) bodies.Add(new KeyValuePair<string, StoredFile>(list[i].Substring(2), output[Hash.Path(list[i].Substring(2))]));

            var penises = new Dictionary<string, Groin.Hair.Skin> { { "none.mesh", null } };
            var models = list.Where(l => l.StartsWith("G\t")).Select(l => l.Split('\t')[2]).Distinct().ToList();
            var surfaces = Work.Map(models, target =>
            {
                StoredFile file;
                return hair.Surface(output.TryGetValue(Hash.Path(target), out file) ? file : direct[target]);
            });
            for (int i = 0; i < models.Count; i++) penises[models[i].Substring(models[i].LastIndexOf('\\') + 1)] = surfaces[i];

            var done = new HashSet<string>();
            var lines = new List<string>();
            foreach (var body in bodies)
            {
                string shape = MeshShape(body.Value).Replace("-", "").Substring(0, 16).ToLowerInvariant();
                string start = "mnb\\pubic\\" + shape + "_";
                lines.Add("H\t" + body.Key + "\t" + start);
                if (!done.Add(shape)) continue;
                Groin.Hair.Skin skin = hair.Surface(body.Value);
                var laid = Work.Map(penises.ToList(), penis => penis.Value == null ? hair.On(skin) : hair.On(skin, penis.Value));
                int n = 0;
                foreach (var penis in penises) output[Hash.Path(start + penis.Key)] = laid[n++];
            }
            // Big men: the patch is moved to their skin first, like the models, and only laid on the models that fit them.
            for (int i = 0; bigGroins != null && i < Big.Length; i++)
            {
                try
                {
                    float gap;
                    var own = new Groin.Hair(bigGroins[i], bigGroins[i].Move(owner.Read(Hash.Path(patch)), average, out gap));
                    StoredFile body = ReadGameFile(Big[i]);
                    string start = "mnb\\pubic\\" + MeshShape(body).Replace("-", "").Substring(0, 16).ToLowerInvariant() + "_";
                    Groin.Hair.Skin skin = own.Surface(body);
                    output[Hash.Path(start + "none.mesh")] = own.On(skin);
                    var targets = list.Where(l => l.StartsWith("K\t") && l.Contains("\t" + Big[i] + "\t")).Select(l => l.Split('\t')[1]).ToList();
                    int which = i;
                    var laid = Work.Map(targets, target => own.On(skin, own.Surface(output[Hash.Path(BigPath(target, which))])));
                    for (int n = 0; n < targets.Count; n++) output[Hash.Path(start + targets[n].Substring(targets[n].LastIndexOf('\\') + 1))] = laid[n];
                    lines.Add("H\t" + Big[i] + "\t" + start);
                    done.Add(start);
                }
                catch (Exception e) { log("  No pubic hair for big men: " + e.Message); }
            }
            list.AddRange(lines);
            log("Pubic hair: fitted to " + done.Count + " body shapes and " + (penises.Count - 1) + " penis models.");
        }

        static string Shape(GameArchive mod)
        {
            byte[] vertices = mod.Read(Hash.Path(Body)).Segments.Skip(1).Select(s => Oodle.Unpack(s.Data, s.Size)).OrderByDescending(b => b.Length).First();
            using (var sha = SHA1.Create()) return BitConverter.ToString(sha.ComputeHash(vertices)) + "|";
        }

        static List<string> Redirections(Copier copier, IEnumerable<string> paths)
        {
            return paths.Select(p => new[] { p, copier.Copy(p) }).Where(p => p[0] != p[1])
                .Select(p => "R\t" + p[0] + "\t" + p[1] + "\t" + (Big.Contains(p[0]) ? 1 : 0)).ToList();
        }

        void Keep(Copier copier) { foreach (var file in copier.Files) output[file.Key] = file.Value; }

        // A part of the game found in this run, kept so the sizes can be compared with the other parts of the
        // same model before the names are written.
        class GamePart
        {
            public StoredFile File; public string Key; public ulong HashValue; public int Vertices;
            public string Box; public string Type; public string Size;
        }

        // The game names its sizes "small", "big" and the plain name for the default size, but every mesh lists
        // all three in its text. So the size comes from the models themselves: of one model, parts that are more
        // than 15 % bigger than the one before them are a size of their own. The smallest group is small, the
        // largest is big, what is in between is the default size. When all the parts are alike, nothing is claimed.
        static void Sizes(List<GamePart> parts)
        {
            Func<GamePart, long> volume = p =>
            {
                string[] dims = p.Box.Split('x');
                return dims.Length == 3 ? long.Parse(dims[0]) * long.Parse(dims[1]) * long.Parse(dims[2]) : 0L;
            };
            foreach (var group in parts.GroupBy(p => p.Type))
            {
                var kinds = new List<List<GamePart>>();
                long last = 0;
                foreach (GamePart part in group.OrderBy(volume))
                {
                    long now = volume(part);
                    if (kinds.Count > 0 && now <= last * 115 / 100) kinds[kinds.Count - 1].Add(part);
                    else kinds.Add(new List<GamePart> { part });
                    last = now;
                }
                if (kinds.Count < 2) continue;
                for (int i = 0; i < kinds.Count; i++)
                {
                    string word = i == 0 ? "small" : i == kinds.Count - 1 ? "big" : "default";
                    foreach (GamePart part in kinds[i]) part.Size = word;
                }
            }
        }

        // Every mod can be a source for genitals: the game has them for V only, so we copy any part we can find
        // into our own archive and let the player choose in the menu which ones to use.
        // The meshes from the mods change with the mods, so they are written to mod_parts.txt with every run.
        // The game's own meshes hardly ever change, so they come with the mod in game_parts.txt and are only
        // checked here against the archives. Only tools/update_game_parts.py reads the game files again, for
        // development or the rare case that the game itself has changed.
        void Genitals(List<GameArchive> mods, string targetList, bool rescanGame)
        {
            var known = new HashSet<string>();
            int number = 0;
            CopyDangleParts();
            var groin = new Groin(game.First(a => a.Has(Average[0])).Read(Hash.Path(Average[0])));
            string folder = Path.Combine(Path.GetDirectoryName(targetList), "mod_scanner");
            string fixedFile = Path.Combine(folder, "game_parts.txt");
            string dynamicFile = Path.Combine(folder, "mod_parts.txt");

            // The fixed list: M lines name a mesh in an archive, A lines an archive checked and found empty.
            var parts = new Dictionary<string, List<string[]>>();
            var empty = new HashSet<string>();
            if (File.Exists(fixedFile))
                foreach (string line in File.ReadAllLines(fixedFile))
                {
                    string[] fields = line.Split('\t');
                    if (fields.Length < 2) continue;
                    if (fields[0] == "M")
                    {
                        if (!parts.ContainsKey(fields[1])) parts[fields[1]] = new List<string[]>();
                        parts[fields[1]].Add(fields);
                    }
                    else if (fields[0] == "A") empty.Add(fields[1]);
                }

            var gameLines = new List<string>();
            gameLines.Add("# The game's own meshes, kept with the mod. A: an archive checked and found empty. M: a mesh in it.");
            gameLines.Add("# Made with tools/update_game_parts.py.");
            var modLines = new List<string>();
            modLines.Add("# What this run found in the mod archives. The fixed game_parts.txt is joined with it in bodies.txt.");

            // The game first: a mod that ships an exact copy of a game mesh must not turn it into a model of its own.
            foreach (GameArchive archive in game)
            {
                Work.Current++;
                string key = Path.GetFileName(archive.FilePath);
                List<string[]> listed;
                bool found = parts.TryGetValue(key, out listed);
                bool trust = !rescanGame && (found || empty.Contains(key));
                if (trust && listed != null)
                    foreach (string[] f in listed)
                    {
                        ulong h;
                        if (!ulong.TryParse(f[2], out h) || !archive.Has(h)) { trust = false; break; }
                    }
                if (trust)
                {
                    // The meshes in the fixed list are copied straight from the game. Only their bytes are read.
                    if (listed != null)
                        foreach (string[] f in listed)
                        {
                            try
                            {
                                StoredFile file = archive.Read(ulong.Parse(f[2]));
                                // Older lists contain a morph target, which cannot be shown as a mesh.
                                if (!new Mesh(file).IsUsable) continue;
                                // Keep the line even when the model also came from a mod: if that mod is gone
                                // later, the mesh is still known and does not have to be searched for again.
                                gameLines.Add("M\t" + key + "\t" + f[2] + "\t" + f[3] + "\t" + f[4] + "\t" + f[5]);
                                string shape = MeshShape(file);
                                if (!known.Add(shape)) continue;
                                number++;
                                string target = Target(shape);
                                output[Hash.Path(target)] = groin.Fit(file);
                                list.AddRange(Lines(f[3], target, int.Parse(f[4]), f[5], file, null, "", AddDangle(file, target)));
                                AddBig(file, target, f[3]);
                                log("Genitals " + number + ": " + f[3] + ", " + f[4] + " vertices, " + f[5] + " cm (from the fixed list).");
                            }
                            catch (Exception e) { log("  Skipped " + f[3] + ", " + f[4] + " vertices: " + e.Message); }
                        }
                    gameLines.Add("A\t" + key);
                    continue;
                }
                log("  " + key + ": " + (rescanGame ? "reading the game files as asked." : "no longer matches the fixed list, reading it again."));
                var here = new List<GamePart>();
                foreach (ulong hash in archive.MeshCandidates())
                {
                    try
                    {
                        if (archive.TypeOf(hash) != "CMesh") continue;
                        StoredFile file = archive.Read(hash);
                        int vertices; string box; string type;
                        if (!IsGenitalPart(file, out vertices, out box, out type, false)) continue;
                        here.Add(new GamePart { File = file, Key = key, HashValue = hash, Vertices = vertices, Box = box, Type = type });
                    }
                    catch { }
                }
                Sizes(here);
                foreach (GamePart part in here)
                {
                    string hint = part.Type + (part.Size == null ? "" : ", " + part.Size);
                    string name = "the game's own" + (hint == "" ? "" : " (" + hint + ")");
                    // Record it even when a mod ships the same model: the fixed list says what the game has,
                    // so it stays complete when that mod is removed later.
                    gameLines.Add("M\t" + part.Key + "\t" + part.HashValue + "\t" + name + "\t" + part.Vertices + "\t" + part.Box);
                    string shape = MeshShape(part.File);
                    if (!known.Add(shape)) continue;
                    number++;
                    string target = Target(shape);
                    output[Hash.Path(target)] = groin.Fit(part.File);
                    list.AddRange(Lines(name, target, part.Vertices, part.Box, part.File, null, "", AddDangle(part.File, target)));
                    AddBig(part.File, target, name);
                    log("Genitals " + number + ": " + name + ", " + part.Vertices + " vertices, " + part.Box + " cm.");
                }
                gameLines.Add("A\t" + key);
            }
            // A list of only a part of the game would hide the rest from every later scan.
            Work.Check();
            // Normally nothing has changed. After an update of the game, this saves the next scans from reading its files again.
            try { if (!File.Exists(fixedFile) || !File.ReadAllLines(fixedFile).SequenceEqual(gameLines)) File.WriteAllLines(fixedFile, gameLines); } catch { }

            AddInstalled(mods, known);
            var helpers = mods.OrderByDescending(m => m.Hashes.Count).ToList();
            AddNamed(mods, helpers, known, groin, modLines);
            foreach (GameArchive archive in mods)
            {
                Work.Current++;
                int models = 0;
                var copier = new Copier(null, archive, game, helpers);
                foreach (ulong hash in archive.MeshCandidates())
                {
                    try
                    {
                        if (!IsMesh(archive, hash)) continue;
                        StoredFile file = archive.Read(hash);
                        int vertices; string box; string hint;
                        if (!IsGenitalPart(file, out vertices, out box, out hint, true)) { if (refused != null) Note(archive, refused); continue; }
                        string shape = MeshShape(file);
                        if (known.Contains(shape)) { Note(archive, "a penis model that is listed already"); continue; }
                        CheckArchiveXL(file);
                        // The materials and textures only this mod has come along, under names of their own.
                        StoredFile original = copier.CopyMesh(file);
                        StoredFile copy = groin.Fit(original);
                        known.Add(shape);
                        Note(archive, "penis models");
                        models++;
                        number++;
                        // A mod that names its model the way the game does ("penis_big") is shown with the same words,
                        // but not twice: if the mod already says it in its own name, nothing is added.
                        string called = archive.Name.ToLowerInvariant();
                        string shown = "";
                        foreach (string part in hint.Split(','))
                        {
                            string word = part.Trim();
                            if (word == "" || called.Contains(word)) continue;
                            shown += (shown == "" ? " (" : ", ") + word;
                        }
                        string name = archive.Name + (models > 1 ? " " + models : "") + (shown == "" ? "" : shown + ")");
                        string target = Target(shape);
                        output[Hash.Path(target)] = copy;
                        list.AddRange(Lines(name, target, vertices, box, file, null, "", AddDangle(original, target)));
                        AddBig(original, target, name);
                        modLines.Add("M\t" + archive.Name + "\t" + hash + "\t" + name + "\t" + vertices + "\t" + box);
                        log("Genitals " + number + ": " + name + ", " + vertices + " vertices, " + box + " cm.");
                    }
                    catch (Exception e) { log("  Skipped a model in " + archive.Name + ": " + e.Message); }
                }
                Keep(copier);
            }
            Work.Check();
            try { File.WriteAllLines(dynamicFile, modLines); } catch { }
        }

        // Big men have two bodies of the game. Every model gets a copy for each, made to begin at the skin there. K lines: the
        // model, the body, and the copy. A model without them is never used on big men.
        Groin average;
        List<Groin> bigGroins;
        static string BigPath(string target, int body) { return target.Substring(0, target.Length - ".mesh".Length) + (body == 0 ? "_big.mesh" : "_boxer.mesh"); }

        void AddBig(StoredFile file, string target, string name)
        {
            if (bigGroins == null)
            {
                average = new Groin(ReadGameFile(Average[0]));
                bigGroins = Big.Select(path => new Groin(ReadGameFile(path))).ToList();
            }
            bool dangles = HasDangle(file);
            for (int i = 0; i < bigGroins.Count; i++)
            {
                // A model can fit one of the two bodies and not the other.
                try
                {
                    Groin groin = bigGroins[i];
                    float gap; List<float[]> points;
                    // A few were made for big men in the first place.
                    StoredFile moved = groin.Move(file, bigGroins[0].IsFor(file) ? bigGroins[0] : average, out gap, out points);
                    if (gap > Rules.Current.Limit("big men gap")) throw new Exception("its base would be " + Math.Round(gap * 1000) + " mm off");
                    StoredFile fitted = groin.Fit(moved), hanging = null;
                    // The copy that jiggles keeps its own joints, but its points must stand where the skin is here.
                    try { if (dangles) hanging = groin.Adopt(file, points); }
                    catch (Exception e) { log("  Does not jiggle on big men (" + BigNames[i] + "): " + name + ": " + e.Message); }
                    string copy = BigPath(target, i), hang = hanging == null ? "" : DanglePath(copy);
                    output[Hash.Path(copy)] = fitted;
                    if (hang != "") output[Hash.Path(hang)] = hanging;
                    list.Add("K\t" + target + "\t" + Big[i] + "\t" + copy + (hang == "" ? "" : "\t" + hang));
                }
                catch (Exception e) { log("  Not for big men (" + BigNames[i] + "): " + name + ": " + e.Message); }
            }
        }

        StoredFile ReadGameFile(string path) { return game.First(a => a.Has(path)).Read(Hash.Path(path)); }

        // The jiggle test: the game's own small skeleton for the penis and the graph that drives it live (found in
        // basegame_4_appearance.archive, read from the files of V). Both are copied as they are. Only models that
        // still have the joints can hang on them, so every such model also gets a copy that keeps its original weights.
        static readonly ulong DangleRig = 12661467482085150846UL, DangleGraph = 9501667324507253641UL;
        bool CopyDangleParts()
        {
            bool found = false;
            foreach (GameArchive archive in game)
            {
                if (archive.Has(DangleRig)) { output[Hash.Path("mnb\\dangle\\penis_dangles.rig")] = archive.Read(DangleRig); found = true; }
                if (archive.Has(DangleGraph)) { output[Hash.Path("mnb\\dangle\\penis_dangles.animgraph")] = archive.Read(DangleGraph); found = true; }
            }
            if (found) log("Copied the game's skeleton and graph for the jiggle test.");
            else log("  The game's dangle parts were not found, so nothing can jiggle.");
            return found;
        }

        // The penis joints of the small skeleton. River's model hangs on others (dyng_penis_shaft_01, dyng_penis_sack_02),
        // which it does not have.
        static readonly string[] DangleJoints = { "dyng_penis_01", "dyng_penis_02", "dyng_penis_03", "dyng_penis_04" };

        // used: the joints that points hang on. Without any penis joint nothing would move. Other joints do not count: even the
        // game's own models use some at the buttocks that the small skeleton lacks.
        public static bool CanDangle(IEnumerable<string> used)
        {
            var penis = used.Where(j => j.StartsWith("dyng_penis", StringComparison.OrdinalIgnoreCase)).ToList();
            return penis.Count > 0 && penis.All(j => DangleJoints.Contains(j, StringComparer.OrdinalIgnoreCase));
        }

        static bool HasDangle(StoredFile file)
        {
            try { return CanDangle(Mesh.UsedJoints(file)); }
            catch { return false; }
        }

        static string DanglePath(string target) { return target.Substring(0, target.Length - ".mesh".Length) + "_d.mesh"; }

        // The same model with its joints unchanged: the small skeleton needs them. Returns the path, or empty
        // when the model does not use them.
        string AddDangle(StoredFile raw, string target)
        {
            if (!HasDangle(raw)) return "";
            string path = DanglePath(target);
            output[Hash.Path(path)] = raw;
            return path;
        }

        static bool IsMesh(GameArchive archive, ulong hash)
        {
            // A file that cannot be read is none, as for IsGenitalPart.
            try { return archive.TypeOf(hash) == "CMesh"; }
            catch { return false; }
        }

        // Is this mesh a penis part? First the shape: few pieces, a small box at hip height, enough points. A whole
        // body is dozens of pieces and two metres tall. Then the name. The game names its own parts ("basepenis",
        // with circumcised and uncircumcised, and small/big in the name), so a game mesh has to say that. A mesh
        // from a mod is taken when its bones or its materials say so. Being bound to the groin is not enough:
        // belts and underwear are as well. The words in the name are what the menu shows, so the different models
        // can be told apart.
        bool IsGenitalPart(StoredFile file, out int vertices, out string box, out string hint, bool modMesh)
        {
            vertices = 0; box = ""; hint = ""; refused = null;
            Rules rules = Rules.Current;
            float most = rules.Limit("penis size");
            try
            {
                var mesh = new Mesh(file);
                if (!mesh.IsUsable || mesh.Chunks.Count == 0) return false;
                // Most meshes are something else and need no word in the log, but these have the joints of a penis.
                bool namedBone = modMesh && mesh.Bones.Any(b => rules.JointWords.Any(b.ToLowerInvariant().Contains));
                if (mesh.Chunks.Count > rules.Limit("penis pieces"))
                {
                    if (namedBone) refused = "a mesh with joints of a penis has too many parts to be only that (" + mesh.Chunks.Count + ")";
                    return false;
                }
                float x0 = 9f, x1 = -9f, y0 = 9f, y1 = -9f, z0 = 9f, z1 = -9f;
                foreach (var chunk in mesh.Chunks)
                    foreach (float[] point in chunk.Vertices)
                    {
                        if (point[0] < x0) x0 = point[0];
                        if (point[0] > x1) x1 = point[0];
                        if (point[1] < y0) y0 = point[1];
                        if (point[1] > y1) y1 = point[1];
                        if (point[2] < z0) z0 = point[2];
                        if (point[2] > z1) z1 = point[2];
                    }
                box = (int)Math.Round((x1 - x0) * 100) + "x" + (int)Math.Round((y1 - y0) * 100) + "x" + (int)Math.Round((z1 - z0) * 100);
                if (x1 - x0 > most || y1 - y0 > most || z1 - z0 > most || z1 < rules.Limit("penis lowest top") || z0 > rules.Limit("penis highest base"))
                {
                    if (namedBone) refused = "a mesh with joints of a penis is too big or not at the hips (" + box + " cm)";
                    return false;
                }
                // Bag of Dicks has a file that only holds the skins, and models for women, which sit 7 cm too high for a man.
                if (modMesh && (!mesh.HasJoints || z0 > rules.Limit("penis highest base in mods")))
                {
                    if (namedBone) refused = "a penis model sits too high for a man, probably one for women";
                    return false;
                }
                vertices = mesh.Chunks.Sum(c => c.Vertices.Length);
                if (vertices < rules.Limit("penis points"))
                {
                    if (namedBone) refused = "a mesh with joints of a penis has only " + vertices + " points";
                    return false;
                }
                string text = "";
                foreach (Segment segment in file.Segments)
                    text += Encoding.GetEncoding(28591).GetString(Oodle.Unpack(segment.Data, segment.Size));
                text = text.ToLowerInvariant();
                // The game names its own parts: "i0_000_pma_c__basepenis_circumcised_n01", "i0_000_ma_c__basepenis_mat".
                // A part of the game is taken only when it is named like this: the shape test alone would also find
                // flat patches of skin and other small pieces of a body. The woman's parts are named the same way but
                // start with "pwa_" instead of "pma_", and "female_penis" contains the word "male_penis", so the
                // female ones have to be sent away before the male names are looked for. Pubic hair is no penis either.
                if (!modMesh)
                {
                    if (!text.Contains("basepenis")) return false;
                    if (text.Contains("pwa_") || text.Contains("female_penis")) return false;
                    if (!text.Contains("male_penis") && !text.Contains("pma_") && !text.Contains("ma_c__")) return false;
                    if (text.Contains("hairstyle")) return false;
                    hint = text.Contains("circumcised") ? "circumcised" : "uncircumcised";
                    return true;
                }
                // A part from a mod is recognised by its bones or by the words in its materials. The parts for a
                // woman's body are not wanted from mods either.
                bool isNamed = namedBone || rules.FileWords.Any(text.Contains);
                if (rules.WomanWords.Any(text.Contains) && !rules.ManWords.Any(text.Contains))
                {
                    if (isNamed) refused = "a penis model for women";
                    return false;
                }
                if (!isNamed)
                {
                    refused = "a mesh with the size and place of a penis, but nothing in the file says that it is one";
                    return false;
                }
                // Only the kind is taken from a mod's own words. "small" and "big" are not: a mod that copies the
                // game's meshes carries all three size names in its text, so those words say nothing here. The menu
                // shows the size of every mesh in centimetres, so one can see it.
                foreach (string word in new string[] { "uncircumcised", "circumcised" })
                    if (text.Contains("penis_" + word) && !hint.Contains(word)) hint += (hint == "" ? "" : ", ") + word;
                return true;
            }
            catch { return false; }
        }

        Mesh ReadGame(string path) { return new Mesh(game.First(a => a.Has(path)).Read(Hash.Path(path))); }

        // Only textures, and at least one of the body's own skin. Tattoos, mud, fabrics and cyberware do not count.
        bool IsSkin(GameArchive mod, ICollection<string> used, Dictionary<GameArchive, bool> known)
        {
            if (!used.Any(p => Copier.PathInSkin(mod, p) != null && (Rules.Current.IsSkinTexture(p) || !game.Any(a => a.Has(p))))) return false;
            if (mod.Hashes.Count > Rules.Current.Limit("skin files")) { Note(mod, "has skin textures, but too many other files to be a skin mod"); return false; }
            bool result;
            if (known.TryGetValue(mod, out result)) return result;
            try
            {
                result = mod.Hashes.All(hash =>
                {
                    Segment main = mod.Read(hash, true).Segments[0];
                    byte[] data = Oodle.Unpack(main.Data, main.Size);
                    if (data.Length < 160 || BitConverter.ToUInt32(data, 0) != 0x57325243) return false;
                    var resource = new Resource(data);
                    return resource.ExportCount > 0 && resource.ExportType(0) == "CBitmapTexture";
                });
            }
            catch (Exception e) { result = false; log("  Skipped " + mod.Name + ": " + e.Message); }
            known[mod] = result;
            Note(mod, result ? "a skin" : "has skin textures, but also files that are no textures, so it is no skin mod");
            return result;
        }

        bool AddBody(string name, Copier copier, GameArchive skin, GameArchive mod, Mesh npc, HashSet<string> bones, HashSet<string> known, HashSet<string> done)
        {
            var paths = new List<string> { Body };
            if (Arms.All(mod.Has)) paths.AddRange(Arms);
            var copies = paths.Select(copier.Copy).ToList();
            if (copies[0] == Body) { log("  Skipped " + name + ": its body is the game's own."); return false; }
            var missing = copier.Missing.Except(known).ToList();
            if (missing.Count > 0)
            {
                log("  Skipped " + name + ": it needs another mod that was not found, " + missing.Count + " files are missing, such as");
                log("      " + missing[0]);
                return false;
            }
            if (!done.Add(string.Join("|", copies))) { Note(skin ?? mod, name + " is the same as an entry that is listed already"); return false; }
            var meshes = paths.Select(p => new Mesh((mod.Has(p) ? mod : game.First(a => a.Has(p))).Read(Hash.Path(p)))).ToList();
            var unknown = meshes.SelectMany(m => m.Bones).Except(bones).ToList();
            if (unknown.Count > 0) { log("  Skipped " + name + ": it uses joints NPCs do not have, such as " + unknown[0]); return false; }
            if (meshes.Any(m => m.Chunks.Count == 0 || m.Chunks.Count > 64)) { log("  Skipped " + name + ": unusual number of parts."); return false; }
            Match(npc, meshes);
            // Parts the NPC keeps, such as his arms, get the same skin. Copied before anything is listed: if it fails, the menu
            // would offer a body without files.
            List<string> redirections = skin != null ? Redirections(copier, Average) : new List<string>();

            list.Add("B\t" + name);
            for (int i = 0; i < meshes.Count; i++)
            {
                list.Add("P\t" + copies[i]);
                foreach (Chunk chunk in meshes[i].Chunks) list.Add("C\t" + chunk.Main + "\t" + chunk.Cover);
            }
            list.AddRange(redirections);
            var helping = copier.Used.Where(a => a != mod && a != skin && !game.Contains(a)).ToList();
            foreach (GameArchive one in helping) Note(one, "files that " + mod.Name + " needs");
            var others = helping.Select(a => a.Name).Distinct().ToList();
            log("  Body: " + name + (paths.Count > 1 ? "  (with its own arms)" : "") + (others.Count > 0 ? "  (uses " + string.Join(", ", others) + ")" : ""));
            Keep(copier);
            if (paths.Count == 1)
            {
                float gap = ShoulderGap(npc, meshes[0]);
                if (gap > 0.004f) log("      Has no arms of its own. The shoulders may show a gap of " + Math.Round(gap * 1000) + " mm.");
            }
            return true;
        }

        // Which of the NPC's parts does each part of the new body replace? Main is the one it mostly consists of.
        static void Match(Mesh npc, List<Mesh> meshes)
        {
            var reference = npc.Chunks.Take(NpcParts).ToList();
            foreach (int level in meshes.SelectMany(m => m.Chunks).Select(c => c.Level).Distinct().ToList())
            {
                var chunks = meshes.SelectMany(m => m.Chunks).Where(c => c.Level == level).ToList();
                foreach (Chunk chunk in chunks)
                {
                    var hits = new int[NpcParts];
                    foreach (float[] point in Sample(chunk.Vertices, 100)) { float d; hits[Nearest(point, reference, out d)]++; }
                    chunk.Main = Array.IndexOf(hits, hits.Max());
                    chunk.Cover = 0;
                }
                for (int part = 0; part < NpcParts; part++)
                {
                    var hits = new int[chunks.Count];
                    var points = Sample(reference[part].Vertices, 100);
                    foreach (float[] point in points) { float d; int nearest = Nearest(point, chunks, out d); if (d < Reach) hits[nearest]++; }
                    // Otherwise the NPC's own part stays.
                    if (hits.Sum() * 2 < points.Count) continue;
                    // A part of its own counts alone. Only without one is it merged into a neighbour, like the neck into the chest.
                    bool own = Enumerable.Range(0, chunks.Count).Where(i => chunks[i].Main == part).Sum(i => hits[i]) * 2 >= hits.Sum();
                    for (int i = 0; i < chunks.Count; i++)
                        if (hits[i] > 0 && (own ? chunks[i].Main == part : hits[i] * 5 >= hits.Sum())) chunks[i].Cover |= 1 << part;
                }
            }
        }

        static float ShoulderGap(Mesh npc, Mesh body)
        {
            var torso = npc.Chunks.Take(1).ToList();
            var edge = npc.Chunks[8].Vertices.Where(v => { float d; Nearest(v, torso, out d); return d < 0.0005f; }).ToList();
            if (edge.Count == 0) return 0;
            return edge.Select(v => { float d; Nearest(v, body.Chunks, out d); return d; }).OrderBy(d => d).ElementAt(edge.Count / 2);
        }

        static List<float[]> Sample(float[][] points, int count)
        {
            return points.Length <= count ? points.ToList() : Enumerable.Range(0, count).Select(i => points[(int)((long)i * points.Length / count)]).ToList();
        }

        static int Nearest(float[] point, List<Chunk> chunks, out float distance)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < chunks.Count; i++)
                foreach (float[] other in chunks[i].Vertices)
                {
                    float x = other[0] - point[0], y = other[1] - point[1], z = other[2] - point[2], d = x * x + y * y + z * z;
                    if (d < least) { least = d; best = i; }
                }
            distance = (float)Math.Sqrt(least);
            return best;
        }
    }
}
