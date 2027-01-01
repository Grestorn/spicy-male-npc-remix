// The three functions RED4ext calls. Only its loader is used, not its SDK, so the plugin does not depend on the game's version.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace SpicyScanner
{
    // Layouts from RED4ext.SDK, include/RED4ext/Api/v1.
    [StructLayout(LayoutKind.Sequential)]
    struct SemVer { public byte Major; public ushort Minor; public uint Patch, PrereleaseType, PrereleaseNumber; }

    [StructLayout(LayoutKind.Sequential)]
    struct FileVer { public ushort Major, Minor, Build, Revision; }

    [StructLayout(LayoutKind.Sequential)]
    struct PluginInfo { public SemVer Sdk; public IntPtr Name, Author; public SemVer Version; public FileVer Runtime; }

    static unsafe class Plugin
    {
        const uint Pin = 1, FromAddress = 4;

        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int GetModuleHandleExW(uint flags, IntPtr address, out IntPtr module);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern uint GetModuleFileNameW(IntPtr module, char* name, uint size);

        static Worker worker;

        // The oldest interface, which all versions of RED4ext know.
        [UnmanagedCallersOnly(EntryPoint = "Supports", CallConvs = new[] { typeof(CallConvCdecl) })]
        static uint Supports() { return 0; }

        [UnmanagedCallersOnly(EntryPoint = "Query", CallConvs = new[] { typeof(CallConvCdecl) })]
        static void Query(PluginInfo* info)
        {
            // RED4ext still reads the names after unloading, so they are never freed.
            info->Name = Marshal.StringToHGlobalUni("Spicy Male NPC Remix Scanner");
            info->Author = Marshal.StringToHGlobalUni("Grestorn");
            info->Sdk = new SemVer { Minor = 5 };
            info->Version = new SemVer { Major = 1, Minor = 1 };
            // "Independent": works with every version of the game.
            info->Runtime = new FileVer { Major = 0xFFFF, Minor = 0xFFFF, Build = 0xFFFF, Revision = 0xFFFF };
        }

        // reason: 0 when loading, 1 when unloading. An exception must never leave this function, it would end the game.
        [UnmanagedCallersOnly(EntryPoint = "Main", CallConvs = new[] { typeof(CallConvCdecl) })]
        static byte Main(IntPtr module, byte reason, IntPtr sdk)
        {
            try
            {
                if (reason == 0)
                {
                    // .NET libraries cannot be unloaded. This keeps the DLL in memory when RED4ext lets go of it.
                    IntPtr pinned;
                    GetModuleHandleExW(Pin | FromAddress, (IntPtr)(delegate* unmanaged[Cdecl]<uint>)&Supports, out pinned);
                    worker = new Worker(GameFolder(module));
                    worker.Start();
                }
                else if (worker != null) worker.Stop();
                return 1;
            }
            catch { return 0; }
        }

        static string GameFolder(IntPtr module)
        {
            string program = Environment.ProcessPath;
            if (Path.GetFileName(program).Equals("Cyberpunk2077.exe", StringComparison.OrdinalIgnoreCase))
                return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(program), "..\\.."));
            // The automatic check runs in another program: <game>\red4ext\plugins\<name>\<name>.dll
            char* name = stackalloc char[1024];
            uint length = GetModuleFileNameW(module, name, 1024);
            return Path.GetFullPath(Path.Combine(new string(name, 0, (int)length), "..\\..\\..\\.."));
        }
    }
}
