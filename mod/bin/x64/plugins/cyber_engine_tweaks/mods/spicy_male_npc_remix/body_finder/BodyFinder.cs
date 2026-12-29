// Finds male bodies and skins in body mods and copies them to paths of their own, so NPCs can use them while V stays unchanged.
// Compiled by "Scan Mods.ps1" with the C# 5 compiler that is part of Windows.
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
    // The compression library that ships with the game.
    public static class Oodle
    {
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string path);
        [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr module, string name);
        delegate long Decompress(byte[] source, long size, byte[] target, long targetSize, int fuzz, int crc, int verbose,
            IntPtr a, long b, IntPtr c, IntPtr d, IntPtr e, long f, int thread);
        delegate long Compress(int codec, byte[] source, long size, byte[] target, int level, IntPtr a, IntPtr b, IntPtr c, IntPtr d, long e);
        static Decompress decompress;
        static Compress compress;

        public static void Load(string game)
        {
            string library = Directory.GetFiles(Path.Combine(game, "bin\\x64"), "oo2ext_*_win64.dll").FirstOrDefault();
            IntPtr module = library == null ? IntPtr.Zero : LoadLibrary(library);
            if (module == IntPtr.Zero) throw new Exception("The game's Oodle library was not found in bin\\x64.");
            decompress = (Decompress)Marshal.GetDelegateForFunctionPointer(GetProcAddress(module, "OodleLZ_Decompress"), typeof(Decompress));
            compress = (Compress)Marshal.GetDelegateForFunctionPointer(GetProcAddress(module, "OodleLZ_Compress"), typeof(Compress));
        }

        public static byte[] Unpack(byte[] data, int size)
        {
            if (data.Length == size || data.Length < 8 || BitConverter.ToUInt32(data, 0) != 0x4B52414B) return data;
            var body = new byte[data.Length - 8];
            Buffer.BlockCopy(data, 8, body, 0, body.Length);
            var target = new byte[size + 64];
            if (decompress(body, body.Length, target, size, 1, 0, 0, IntPtr.Zero, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, 3) != size)
                throw new Exception("A file could not be unpacked.");
            Array.Resize(ref target, size);
            return target;
        }

        public static byte[] Pack(byte[] data)
        {
            var target = new byte[data.Length + 65536];
            long written = compress(8, data, data.Length, target, 4, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0);
            if (written <= 0) throw new Exception("A file could not be packed.");
            var result = new byte[written + 8];
            BitConverter.GetBytes(0x4B52414Bu).CopyTo(result, 0);
            BitConverter.GetBytes(data.Length).CopyTo(result, 4);
            Buffer.BlockCopy(target, 0, result, 8, (int)written);
            return result;
        }
    }

    public class Segment { public byte[] Data; public int Size; }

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
                if (last - first < 2 || last - first > 8) continue;
                int segment = 28 + 56 * count + 16 * first;
                if (segment + 16 > index.Length) continue;
                int size = BitConverter.ToInt32(index, segment + 12);
                if (size < 1000 || size > 400000) continue;
                found.Add(BitConverter.ToUInt64(index, at));
            }
            return found;
        }

        public StoredFile Read(ulong hash, bool onlyFirst = false)
        {
            int at = positions[hash];
            var file = new StoredFile { Time = BitConverter.ToInt64(index, at + 8), Inline = BitConverter.ToUInt32(index, at + 16),
                Digest = index.Skip(at + 36).Take(20).ToArray(), Segments = new List<Segment>() };
            int first = BitConverter.ToInt32(index, at + 20), last = BitConverter.ToInt32(index, at + 24);
            if (onlyFirst) last = Math.Min(last, first + 1);
            using (var source = File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                for (int i = first; i < last; i++)
                {
                    int segment = 28 + 56 * count + 16 * i;
                    var data = new byte[BitConverter.ToInt32(index, segment + 8)];
                    source.Position = BitConverter.ToInt64(index, segment);
                    for (int done = 0; done < data.Length;)
                    {
                        int read = source.Read(data, done, data.Length - done);
                        if (read == 0) throw new Exception("damaged archive");
                        done += read;
                    }
                    file.Segments.Add(new Segment { Data = data, Size = BitConverter.ToInt32(index, segment + 12) });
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
                        segment.Write(output.Position);
                        segment.Write(part.Data.Length);
                        segment.Write(part.Size);
                        output.Write(part.Data, 0, part.Data.Length);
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
                fields[Name(at)] = new Field { Type = Name(at + 2), At = at + 8 };
                at += 4 + Int(at + 4);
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
    public class Groin
    {
        // Up to Near metres from the skin a point moves with it, from Far on with the hips only.
        const float Near = 0.004f, Far = 0.02f;
        readonly HashSet<string> joints;
        readonly float[] hips;
        readonly List<float[][]> skin;

        public Groin(StoredFile body)
        {
            var mesh = new Mesh(body);
            joints = new HashSet<string>(mesh.Bones);
            hips = Hips(body, mesh);
            skin = Triangles(body).Where(t => t.Any(p => Math.Abs(p[0]) < 0.15f && p[1] > -0.15f && p[2] > 0.75f && p[2] < 1.15f)).ToList();
            if (skin.Count == 0) throw new Exception("the skin of the game's body was not found");
        }

        // The triangles of the near detail level.
        static List<float[][]> Triangles(StoredFile body)
        {
            var found = new List<float[][]>();
            var mesh = new Mesh(body);
            var resource = new Resource(Oodle.Unpack(body.Segments[0].Data, body.Segments[0].Size));
            Segment part = body.Segments[Mesh.PointSegment(body)];
            byte[] data = Oodle.Unpack(part.Data, part.Size);
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "rendRenderMeshBlob") continue;
                var header = resource.Inner(resource.Export(i), "header");
                int indices = resource.Int(header["indexBufferOffset"].At), list = header["renderChunkInfos"].At, next = list + 4;
                for (int n = 0; n < resource.Int(list); n++)
                {
                    var info = resource.Fields(ref next);
                    var chunk = mesh.Chunks[n];
                    if ((chunk.Level & 1) == 0) continue;
                    var place = resource.Inner(info, "chunkIndices");
                    int start = indices + (place.ContainsKey("teOffset") ? resource.Int(place["teOffset"].At) : 0);
                    for (int t = 0; t + 2 < resource.Int(info["numIndices"].At); t += 3)
                    {
                        found.Add(new[] { chunk.Vertices[BitConverter.ToUInt16(data, start + 2 * t)], chunk.Vertices[BitConverter.ToUInt16(data, start + 2 * t + 2)],
                            chunk.Vertices[BitConverter.ToUInt16(data, start + 2 * t + 4)] });
                    }
                }
            }
            return found;
        }

        // Where the hips are in the pose a mesh was made in.
        static float[] Hips(StoredFile file, Mesh mesh)
        {
            int index = mesh.Bones.IndexOf("Hips");
            if (index < 0) throw new Exception("it is not attached to the hips");
            var resource = new Resource(Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size));
            for (int i = 0; i < resource.ExportCount; i++)
            {
                if (resource.ExportType(i) != "CMesh") continue;
                int at = resource.Export(i)["boneRigMatrices"].At + 4;
                for (int b = 0; b < index; b++) resource.Fields(ref at);
                var matrix = resource.Fields(ref at);
                var rows = new[] { "X", "Y", "Z", "W" }.Select(row =>
                {
                    var fields = resource.Inner(matrix, row);
                    return new[] { "X", "Y", "Z" }.Select(axis => fields.ContainsKey(axis) ? resource.Float(fields[axis].At) : 0f).ToArray();
                }).ToArray();
                return Enumerable.Range(0, 3).Select(r => -Dot(rows[3], rows[r])).ToArray();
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
            readonly List<int[]> corners = new List<int[]>();
            // The places to look at: the points of the patch, then some inside each triangle, as shares of its corners.
            readonly List<KeyValuePair<int[], float[]>> places = new List<KeyValuePair<int[], float[]>>();

            public Hair(Groin groin, StoredFile patch)
            {
                file = Mesh.OnJointsOf(groin.joints, patch);
                var mesh = new Mesh(file);
                if (mesh.Chunks.Count != 1) throw new Exception("the game's pubic hair has another layout than expected");
                hips = Hips(file, mesh);
                points = mesh.Chunks[0].Vertices;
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
                var near = Triangles(mesh).Where(t => t.Any(p => Math.Abs(p[0] + dx) < 0.14f && p[1] + dy > 0f && p[2] + dz > 0.8f && p[2] + dz < 1.15f))
                    .Select(t => t.Select(p => new[] { p[0] + dx, p[1] + dy, p[2] + dz }).ToArray()).ToList();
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
            static byte[] EachPoint(StoredFile file, Action<byte[], int, int> action)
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
                    float share = shares[Twin(points[v++])];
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

            float[] Heights(List<float[][]> near, IEnumerable<KeyValuePair<int[], float[]>> where, float front)
            {
                return where.Select(place =>
                {
                    float[] a = points[place.Key[0]], b = points[place.Key[1]], c = points[place.Key[2]], s = place.Value;
                    float x = Mix(s, a[0], b[0], c[0]), y = Mix(s, a[1], b[1], c[1]), z = Mix(s, a[2], b[2], c[2]), best = float.NaN;
                    foreach (float[][] t in near)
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
                StoredFile result = Write(points.Select(p => now[Twin(p)]).ToArray());
                Skin model = surfaces.FirstOrDefault(s => s.Hips != null);
                return model == null ? result : Follow(result, model.Hips);
            }

            StoredFile Write(float[] depth)
            {
                byte[] main = (byte[])Oodle.Unpack(file.Segments[0].Data, file.Segments[0].Size).Clone();
                int segment = Mesh.PointSegment(file);
                byte[] data = (byte[])Oodle.Unpack(file.Segments[segment].Data, file.Segments[segment].Size).Clone();
                var resource = new Resource(main);
                int blob = Enumerable.Range(0, resource.ExportCount).First(i => resource.ExportType(i) == "rendRenderMeshBlob");
                var header = resource.Inner(resource.Export(blob), "header");
                // Points are stored as parts of a range, which has to grow with the patch.
                float middle = (depth.Min() + depth.Max()) / 2f, half = Math.Max(depth.Max() - middle, 0.001f);
                BitConverter.GetBytes(half).CopyTo(main, resource.Inner(header, "quantizationScale")["Y"].At);
                BitConverter.GetBytes(middle).CopyTo(main, resource.Inner(header, "quantizationOffset")["Y"].At);
                int next = header["renderChunkInfos"].At + 4;
                var layout = resource.Inner(resource.Fields(ref next), "chunkVertices");
                int start = resource.Int(layout["byteOffsets"].At + 4), stride;
                Mesh.JointSlots(resource, layout, out stride);
                for (int v = 0; v < depth.Length; v++)
                    BitConverter.GetBytes((short)Math.Round(Math.Max(-1f, Math.Min(1f, (depth[v] - middle) / half)) * 32767f)).CopyTo(data, start + stride * v + 2);
                var changed = new StoredFile { Time = file.Time, Inline = file.Inline, Digest = file.Digest, Segments = new List<Segment>(file.Segments) };
                bool packed = file.Segments[0].Data.Length != file.Segments[0].Size;
                changed.Segments[0] = new Segment { Data = packed ? Oodle.Pack(main) : main, Size = main.Length };
                return Copier.Replace(changed, segment, data);
            }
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
        static float[] Minus(float[] a, float[] b) { return new[] { a[0] - b[0], a[1] - b[1], a[2] - b[2] }; }

        // To the nearest triangle of the skin, only exact below Far.
        float Distance(float[] p)
        {
            float best = Far * Far;
            foreach (float[][] t in skin)
            {
                bool isFar = false;
                for (int a = 0; a < 3 && !isFar; a++)
                    isFar = (p[a] < t[0][a] - Far && p[a] < t[1][a] - Far && p[a] < t[2][a] - Far) || (p[a] > t[0][a] + Far && p[a] > t[1][a] + Far && p[a] > t[2][a] + Far);
                if (!isFar) best = Math.Min(best, Squared(p, t));
            }
            return (float)Math.Sqrt(best);
        }

        static float Squared(float[] p, float[][] t)
        {
            float[] ab = Minus(t[1], t[0]), ac = Minus(t[2], t[0]), ap = Minus(p, t[0]);
            float d00 = Dot(ab, ab), d01 = Dot(ab, ac), d11 = Dot(ac, ac), d20 = Dot(ap, ab), d21 = Dot(ap, ac), area = d00 * d11 - d01 * d01;
            if (area > 1e-14f)
            {
                float v = (d11 * d20 - d01 * d21) / area, w = (d00 * d21 - d01 * d20) / area;
                if (v >= 0f && w >= 0f && v + w <= 1f)
                {
                    var off = new[] { ap[0] - v * ab[0] - w * ac[0], ap[1] - v * ab[1] - w * ac[1], ap[2] - v * ab[2] - w * ac[2] };
                    return Dot(off, off);
                }
            }
            return Enumerable.Range(0, 3).Min(i =>
            {
                float[] side = Minus(t[(i + 1) % 3], t[i]), from = Minus(p, t[i]);
                float length = Dot(side, side), at = length > 0f ? Math.Max(0f, Math.Min(1f, Dot(from, side) / length)) : 0f;
                var off = new[] { from[0] - at * side[0], from[1] - at * side[1], from[2] - at * side[2] };
                return Dot(off, off);
            });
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

    // Follows everything a mesh refers to and copies what a mod changes, under new names of the same length.
    public class Copier
    {
        static readonly Regex Reference = new Regex(@"(?<=\0)[A-Za-z0-9_ \-\\.()#&+]{4,240}\.(?:xbm|mi|mt|mlsetup|mlmask|remt|gradient|hp)(?=\0)", RegexOptions.Compiled);
        static readonly Encoding Latin = Encoding.GetEncoding(28591);
        static readonly Dictionary<string, KeyValuePair<List<byte[]>, List<string>>> cache = new Dictionary<string, KeyValuePair<List<byte[]>, List<string>>>();

        readonly GameArchive skin, body;
        readonly List<GameArchive> game, helpers;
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
        public static readonly Regex BodyTexture = new Regex(@"^base\\characters\\common\\(player_)?base_bodies\\(player_)?man_(average|big)\\textures\\t0_[^\\]*_[dn]\d\d(_naked)?\.xbm$");

        // The UV Framework keeps its own versions of the same textures. Bodies made for it (Adonis, Atlas UV) have the game's
        // layout, and their arms that of the arms on an NPC's body, so skins for the game's files fit them.
        static readonly Regex Framework = new Regex(@"^base\\4k\\common\\body\\ma\\textures\\([dn]03(?:_naked)?\.xbm)$");

        public static string PathInSkin(GameArchive skin, string path)
        {
            if (skin == null || !path.EndsWith(".xbm")) return null;
            if (skin.Has(path)) return path;
            path = Framework.Replace(path, @"base\characters\common\base_bodies\man_average\textures\t0_000_ma__c_base_$1");
            if (skin.Has(path)) return path;
            string naked = path.Replace(".xbm", "_naked.xbm");
            return BodyTexture.IsMatch(path) && skin.Has(naked) ? naked : null;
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
        public string Copy(string path)
        {
            string result;
            if (renamed.TryGetValue(path, out result)) return result;
            renamed[path] = path;
            GameArchive owner = Owner(path);
            if (owner == null) { Missing.Add(path); return path; }
            Used.Add(owner);
            var known = References(owner, path);
            var changes = new Dictionary<string, string>();
            foreach (string child in known.Value) { string to = Copy(child); if (to != child) changes[child] = to; }
            // Shaders are compiled for the game's own path.
            if (game.Contains(owner) && (changes.Count == 0 || path.EndsWith(".mt"))) return path;

            StoredFile file = owner.Read(Hash.Path(owner == skin ? PathInSkin(skin, path) : path));
            result = path.EndsWith(".mt") ? path : NewPath(path, file, changes);
            renamed[path] = result;
            ulong hash = Hash.Path(result);
            if (!Files.ContainsKey(hash)) Files[hash] = changes.Count == 0 ? file : Redirect(file, known.Key, changes);
            return result;
        }

        // The same for a mesh whose path is not known, only its contents.
        public StoredFile CopyMesh(StoredFile file)
        {
            var known = References(file);
            var changes = new Dictionary<string, string>();
            foreach (string child in known.Value) { string to = Copy(child); if (to != child) changes[child] = to; }
            return changes.Count == 0 ? file : Redirect(file, known.Key, changes);
        }

        // The name depends on the contents, so bodies share what is identical.
        static string NewPath(string path, StoredFile file, Dictionary<string, string> changes)
        {
            using (var sha = SHA1.Create())
            using (var all = new MemoryStream())
            {
                foreach (Segment segment in file.Segments) all.Write(segment.Data, 0, segment.Data.Length);
                byte[] rest = Encoding.UTF8.GetBytes(path + "|" + string.Join("|", changes.Values.OrderBy(v => v, StringComparer.Ordinal)));
                all.Write(rest, 0, rest.Length);
                string id = "mnb\\" + BitConverter.ToString(sha.ComputeHash(all.ToArray()), 0, 8).Replace("-", "").ToLowerInvariant();
                if (path.Length < id.Length + 8) throw new Exception("The path " + path + " is too short to redirect.");
                return id + path.Substring(id.Length);
            }
        }

        static StoredFile Redirect(StoredFile file, List<byte[]> texts, Dictionary<string, string> changes)
        {
            var result = new StoredFile { Time = file.Time, Inline = file.Inline, Digest = file.Digest, Segments = new List<Segment>(file.Segments) };
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                if (texts[i] == null) continue;
                var data = (byte[])texts[i].Clone();
                bool changed = false;
                foreach (Match match in Reference.Matches(Latin.GetString(data)))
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
                bool packed = file.Segments[i].Data.Length != file.Segments[i].Size;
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
                bool packed = file.Segments[i].Data.Length != file.Segments[i].Size;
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

    public class Finder
    {
        const string Player = "base\\characters\\common\\player_base_bodies\\player_man_average\\";
        const string Body = Player + "t0_000_pma_base__full.mesh";
        const string Npc = "base\\characters\\common\\base_bodies\\";
        static readonly string[] Arms = { Player + "arms_hq\\a0_000_pma_base_hq__l.mesh", Player + "arms_hq\\a0_000_pma_base_hq__r.mesh" };
        // The bodies average and big men have. Keep in step with IsBody and IsBigBody in BodyTweaks.reds.
        static readonly string[] Average = { Npc + "man_average\\t0_000_ma_base__full.mesh", Npc + "man_average\\t0_002_ma_muscular__full.mesh",
            Npc + "man_average\\t0_000_ma_base__full_lc.mesh", Npc + "man_average\\t0_000_ma_base__full_hql.mesh" };
        static readonly string[] Big = { Npc + "man_big\\t0_000_mb_base__full.mesh", Npc + "man_big\\t0_003_mb_boxer__full.mesh" };
        const int NpcParts = 11;
        // How far a body may bulge beyond the NPC's and still count as the same part, in metres.
        const float Reach = 0.06f;

        readonly Action<string> log;
        readonly List<string> list = new List<string>();
        readonly SortedDictionary<ulong, StoredFile> output = new SortedDictionary<ulong, StoredFile>();
        List<GameArchive> game;
        string[] active;
        // Penis models the game loads from the mod itself, by the name the menu remembers them with.
        readonly Dictionary<string, StoredFile> direct = new Dictionary<string, StoredFile>();

        Finder(Action<string> log) { this.log = log; }

        // active: the folders with the archives that the game loads.
        public static int Run(string gamePath, string[] active, string[] archives, string[] names, string targetArchive, string targetList, Action<string> log, bool rescanGame)
        {
            return new Finder(log) { active = active }.Find(gamePath, archives, names, targetArchive, targetList, rescanGame);
        }

        int Find(string gamePath, string[] archives, string[] names, string targetArchive, string targetList, bool rescanGame)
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

            foreach (GameArchive mod in bodies)
            {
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
                            if (looks.Contains(look)) return;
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
                if (lines.Count == 0 || !done.Add(string.Join("|", lines))) continue;
                Keep(copier);
                list.Add("S\t" + skin.Name);
                list.AddRange(lines);
                log("  Skin: " + skin.Name + (lines.Any(l => l.EndsWith("\t1")) ? "  (average and big men)" : "  (average men)"));
                found++;
            }

            DistinctNames();

            Genitals(mods, targetList, rescanGame);
            try { PubicHair(); }
            catch (Exception e) { log("  No pubic hair: " + e.Message); }

            if (found == 0 && output.Count == 0) return 0;
            string temporary = targetArchive + ".new";
            // A game without any mods does not have this folder.
            Directory.CreateDirectory(Path.GetDirectoryName(targetArchive));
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

        // The original of Bag of Dicks, before the mods with copies of it. ArchiveXL joins its skins to the models while the game
        // runs, by the paths in its .xl file. A copy of ours would have none, so the game gets the mod's own paths. That only
        // works with the mod installed; one that is just downloaded is left to the copies.
        void AddBag(List<GameArchive> mods, HashSet<string> known)
        {
            const string folder = "dp77\\x_dicks\\";
            string skins = folder + "textures\\00_materials_penis_m.mesh";
            string installed = active.FirstOrDefault(f => File.Exists(Path.Combine(f, "dp77_bagofdicks.xl")));
            if (installed == null) return;
            GameArchive bag = mods.FirstOrDefault(m => m.Has(skins) && File.Exists(Path.Combine(installed, Path.GetFileName(m.FilePath))));
            if (bag == null) return;
            foreach (string size in new[] { "regular", "large", "extra_large" })
            {
                string path = folder + "meshes\\i1_penis_" + size + "_pma.mesh";
                try
                {
                    if (!bag.Has(path)) continue;
                    StoredFile file = bag.Read(Hash.Path(path));
                    string shape = MeshShape(file);
                    if (!known.Add(shape)) continue;
                    direct[Target(shape)] = file;
                    list.AddRange(Lines("Bag of Dicks (" + size.Replace('_', ' ') + ")", Target(shape), new Mesh(file).Chunks.Sum(c => c.Vertices.Length), "", file, bag.Read(Hash.Path(skins)), path));
                    log("Genitals: Bag of Dicks, " + size.Replace('_', ' ') + ", from the installed mod itself.");
                }
                catch (Exception e) { log("  Skipped a model in " + bag.Name + ": " + e.Message); }
            }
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

        // Bag of Dicks comes in three sizes, and other mods contain copies of it. By the name the menu remembers them with.
        static readonly Dictionary<string, string> Bag = new Dictionary<string, string> {
            { "bf13edcb7d1ecc09", "regular" }, { "c2317773364de735", "large" }, { "ae4a5d8aaca1393d", "extra large" } };

        // The lines for the menu. Some models hold several variants in the same place, of which only one may be shown: parts
        // of the same detail level with nearly the same number of points. The last field is the bit of that part, 0 for all.
        // skins: the file that has them, if it is another one. direct: the path to use in the game instead of a copy of ours.
        static List<string> Lines(string name, string target, int vertices, string box, StoredFile file, StoredFile skins = null, string direct = "")
        {
            var chunks = new Mesh(file).Chunks;
            string tones = FewTones(skins ?? file);
            int most = chunks.Max(c => c.Vertices.Length), least = chunks.Min(c => c.Vertices.Length);
            if (chunks.Count < 2 || least < 400 || most - least > most / 100 || chunks.Any(c => c.Level != chunks[0].Level))
                return new List<string> { "G\t" + name + "\t" + target + "\t" + vertices + "\t" + box + tones + "\t0\t" + direct };
            string size, id = Path.GetFileNameWithoutExtension(target.Substring(target.LastIndexOf('\\') + 1));
            bool isBag = Bag.TryGetValue(id, out size) && chunks.Count == 4;
            var kinds = new[] { "uncircumcised", "circumcised", "steep, uncircumcised", "steep, circumcised" };
            return chunks.Select((chunk, i) =>
            {
                string measure = string.Join("x", Enumerable.Range(0, 3).Select(a => (int)Math.Round((chunk.Vertices.Max(p => p[a]) - chunk.Vertices.Min(p => p[a])) * 100)));
                string shown = isBag ? "Bag of Dicks (" + size + ", " + kinds[i] + ")" : name + ", variant " + (i + 1);
                return "G\t" + shown + "\t" + target + "\t" + chunk.Vertices.Length + "\t" + measure + tones + "\t" + (1 << i) + "\t" + direct;
            }).ToList();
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
            foreach (string target in list.Where(l => l.StartsWith("G\t")).Select(l => l.Split('\t')[2]).Distinct())
            {
                StoredFile file;
                if (!output.TryGetValue(Hash.Path(target), out file)) file = direct[target];
                penises[target.Substring(target.LastIndexOf('\\') + 1)] = hair.Surface(file);
            }

            var done = new HashSet<string>();
            var lines = new List<string>();
            foreach (var body in bodies)
            {
                string shape = MeshShape(body.Value).Replace("-", "").Substring(0, 16).ToLowerInvariant();
                string start = "mnb\\pubic\\" + shape + "_";
                lines.Add("H\t" + body.Key + "\t" + start);
                if (!done.Add(shape)) continue;
                Groin.Hair.Skin skin = hair.Surface(body.Value);
                foreach (var penis in penises) output[Hash.Path(start + penis.Key)] = penis.Value == null ? hair.On(skin) : hair.On(skin, penis.Value);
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
        // checked here against the archives. Only "Scan Mods -rescanGame" reads the game files again, for
        // development or the rare case that the game itself has changed.
        void Genitals(List<GameArchive> mods, string targetList, bool rescanGame)
        {
            var known = new HashSet<string>();
            int number = 0;
            var groin = new Groin(game.First(a => a.Has(Average[0])).Read(Hash.Path(Average[0])));
            string folder = Path.Combine(Path.GetDirectoryName(targetList), "body_finder");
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
            gameLines.Add("\"Scan Mods -rescanGame\" reads the game files again and writes this list anew, for example after an update.");
            var modLines = new List<string>();
            modLines.Add("# What this run found in the mod archives. The fixed game_parts.txt is joined with it in bodies.txt.");

            // The game first: a mod that ships an exact copy of a game mesh must not turn it into a model of its own.
            foreach (GameArchive archive in game)
            {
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
                                list.AddRange(Lines(f[3], target, int.Parse(f[4]), f[5], file));
                                log("Genitals " + number + ": " + f[3] + ", " + f[4] + " vertices, " + f[5] + " cm (from the fixed list).");
                            }
                            catch { }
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
                    list.AddRange(Lines(name, target, part.Vertices, part.Box, part.File));
                    log("Genitals " + number + ": " + name + ", " + part.Vertices + " vertices, " + part.Box + " cm.");
                }
                gameLines.Add("A\t" + key);
            }
            try { File.WriteAllLines(fixedFile, gameLines); } catch { }

            AddBag(mods, known);
            var helpers = mods.OrderByDescending(m => m.Hashes.Count).ToList();
            foreach (GameArchive archive in mods)
            {
                int models = 0;
                var copier = new Copier(null, archive, game, helpers);
                foreach (ulong hash in archive.MeshCandidates())
                {
                    try
                    {
                        StoredFile file = archive.Read(hash);
                        int vertices; string box; string hint;
                        if (!IsGenitalPart(file, out vertices, out box, out hint, true)) continue;
                        string shape = MeshShape(file);
                        if (known.Contains(shape)) continue;
                        // The materials and textures only this mod has come along, under names of their own.
                        StoredFile copy = groin.Fit(copier.CopyMesh(file));
                        known.Add(shape);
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
                        list.AddRange(Lines(name, target, vertices, box, file));
                        modLines.Add("M\t" + archive.Name + "\t" + hash + "\t" + name + "\t" + vertices + "\t" + box);
                        log("Genitals " + number + ": " + name + ", " + vertices + " vertices, " + box + " cm.");
                    }
                    catch (Exception e) { log("  Skipped a model in " + archive.Name + ": " + e.Message); }
                }
                Keep(copier);
            }
            try { File.WriteAllLines(dynamicFile, modLines); } catch { }
        }

        // Is this mesh a penis part? First the shape: few pieces, a small box at hip height, enough points. A whole
        // body is dozens of pieces and two metres tall. Then the name. The game names its own parts ("basepenis",
        // with circumcised and uncircumcised, and small/big in the name), so a game mesh has to say that. A mesh
        // from a mod is taken when its bones or its materials say so. Being bound to the groin is not enough:
        // belts and underwear are as well. The words in the name are what the menu shows, so the different models
        // can be told apart.
        bool IsGenitalPart(StoredFile file, out int vertices, out string box, out string hint, bool modMesh)
        {
            vertices = 0; box = ""; hint = "";
            try
            {
                var mesh = new Mesh(file);
                if (!mesh.IsUsable || mesh.Chunks.Count == 0 || mesh.Chunks.Count > 4) return false;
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
                if (x1 - x0 > 0.3f || y1 - y0 > 0.3f || z1 - z0 > 0.3f) return false;
                if (z1 < 0.5f || z0 > 1.5f) return false;
                // Bag of Dicks has a file that only holds the skins, and models for women, which sit 7 cm too high for a man.
                if (modMesh && (!mesh.HasJoints || z0 > 0.895f)) return false;
                vertices = mesh.Chunks.Sum(c => c.Vertices.Length);
                if (vertices < 400) return false;
                box = (int)Math.Round((x1 - x0) * 100) + "x" + (int)Math.Round((y1 - y0) * 100) + "x" + (int)Math.Round((z1 - z0) * 100);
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
                if ((text.Contains("pwa_") || text.Contains("female_penis")) && !text.Contains("pma_")) return false;
                bool namedBone = false;
                foreach (string bone in mesh.Bones)
                {
                    string name = bone.ToLowerInvariant();
                    if (name.Contains("penis") || name.Contains("genital")) namedBone = true;
                }
                if (!namedBone && !text.Contains("penis") && !text.Contains("dick")) return false;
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
            if (mod.Hashes.Count > 1000 || !used.Any(p => Copier.PathInSkin(mod, p) != null && (Copier.BodyTexture.IsMatch(p) || !game.Any(a => a.Has(p))))) return false;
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
            if (!done.Add(string.Join("|", copies))) return false;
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
            var others = copier.Used.Where(a => a != mod && a != skin && !game.Contains(a)).Select(a => a.Name).Distinct().ToList();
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
