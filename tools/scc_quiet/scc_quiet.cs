// scc.exe without the error window. It takes the same parameters and calls the same scc_lib.dll, which must be next to it.
// Follows scc/cli of redscript 0.5.x (https://github.com/jac3km4/redscript), where the window cannot be switched off.
// Build: tools/scc_quiet/build.bat
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

static class SccQuiet
{
    const string Bundle = "final.redscripts";
    const string Help = @"Usage: -compile <SCRIPT_PATH> [-customCacheDir <CACHE_DIR>] [-outputCacheFile <OUTPUT_CACHE_FILE>]
       [-compilePathsFile <SCRIPT_PATHS_FILE>] [<CACHE_FILE>] [ignored options]

The same as scc.exe, but errors never open a window. They are printed and written to the log.

    -compile           Compile scripts to blob. Give the r6\scripts folder. Must come first.
    -customCacheDir    A custom cache dir to write the final.redscripts to
    -outputCacheFile   A custom output path to write the final.redscripts to
    -compilePathsFile  File containing a newline-delimited list of redscript paths to compile
    -h, --help         Prints help information

Accepted and ignored, as in scc.exe:
    -optimize  -threads <THREADS>  -W...  -no-testonly  -no-breakpoint  -profile=on|off  -no-exec  -no-debug";

    class UsageException : Exception { public UsageException(string message) : base(message) { } }

    class Options { public string Scripts, CacheDir, CacheFile, Output, PathsFile; }

    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string path);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr module, string name);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Create(byte[] path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void SetPath(IntPtr settings, byte[] path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Act(IntPtr target);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Get(IntPtr target);

    static int Main(string[] arguments)
    {
        Options options;
        try
        {
            List<string> fixedArguments = FixArguments(arguments);
            if (fixedArguments.Contains("--help") || fixedArguments.Contains("-h")) { Console.WriteLine(Help); return 0; }
            options = Parse(fixedArguments);
        }
        catch (UsageException e) { Console.Error.WriteLine(e.Message); return 1; }

        string r6 = Parent(options.Scripts);
        if (r6 == null) { Console.Error.WriteLine("r6/scripts directory must have a parent"); return 101; }
        try { return Compile(options, r6) ? 0 : 1; }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.Message);
            try { File.WriteAllText(Path.Combine(r6, "logs", "scc_rCURRENT.log"), "REDScript compilation could not proceed due to an error: " + e.Message); }
            catch { }
            return 1;
        }
    }

    // The game quotes its arguments in a way that breaks their grouping. The same repair as in scc.exe.
    static List<string> FixArguments(string[] arguments)
    {
        var result = new List<string>();
        bool broken = false;
        foreach (string argument in arguments)
        {
            bool quoted = argument.Contains("\"");
            if (!quoted && !broken) result.Add(argument);
            else if (!broken)
            {
                string[] parts = argument.Replace("\"", "\\\"").Replace("\" ", "\"").Split('"');
                result.Add(parts[0]);
                foreach (string part in parts.Skip(1)) if (part != "") result.AddRange(part.Split(' '));
            }
            else
            {
                string[] parts = (quoted ? argument.Replace("\"", "\\") : argument).Split(' ');
                result[result.Count - 1] += " " + parts[0];
                result.AddRange(parts.Skip(1));
            }
            if (quoted) broken = !broken;
        }
        result.RemoveAll(a => a == "");
        return result;
    }

    static Options Parse(List<string> arguments)
    {
        if (arguments.Count == 0) throw new UsageException("Expected <-compile>, pass --help for usage information");
        if (arguments[0] != "-compile") throw new UsageException("-compile must come first, pass --help for usage information");
        var options = new Options();
        var seen = new HashSet<string>();
        for (int i = 0; i < arguments.Count; i++)
        {
            string name = arguments[i];
            if (name.StartsWith("-W")) continue;
            if (name.StartsWith("-profile="))
            {
                if (name != "-profile=on" && name != "-profile=off") throw new UsageException("Profile option parse error");
                name = "-profile";
            }
            else if (name == "-profile") throw new UsageException("-profile needs a value: -profile=on or -profile=off");
            if (!name.StartsWith("-"))
            {
                if (options.CacheFile != null) throw new UsageException("`" + name + "` is not expected in this context");
                options.CacheFile = name;
                continue;
            }
            if (!seen.Add(name)) throw new UsageException("`" + name + "` was given twice");
            switch (name)
            {
                case "-compile": options.Scripts = Value(arguments, ref i); break;
                case "-customCacheDir": options.CacheDir = Value(arguments, ref i); break;
                case "-outputCacheFile": options.Output = Value(arguments, ref i); break;
                case "-compilePathsFile": options.PathsFile = Value(arguments, ref i); break;
                case "-threads":
                    byte threads;
                    if (!byte.TryParse(Value(arguments, ref i), out threads)) throw new UsageException("-threads needs a number from 0 to 255");
                    break;
                case "-profile": case "-optimize": case "-no-testonly": case "-no-breakpoint": case "-no-exec": case "-no-debug": break;
                default: throw new UsageException("`" + name + "` is not expected in this context");
            }
        }
        return options;
    }

    static string Value(List<string> arguments, ref int i)
    {
        if (i + 1 >= arguments.Count || arguments[i + 1].StartsWith("-")) throw new UsageException("`" + arguments[i] + "` needs a value");
        return arguments[++i];
    }

    // The folder above, without looking at the disk. Null for a drive, empty for a single name.
    static string Parent(string path)
    {
        string trimmed = path.TrimEnd('\\', '/');
        if (trimmed == "" || trimmed.EndsWith(":")) return null;
        int at = trimmed.LastIndexOfAny(new[] { '\\', '/' });
        if (at < 0) return "";
        string parent = trimmed.Substring(0, at);
        return parent == "" || parent.EndsWith(":") ? trimmed.Substring(0, at + 1) : parent;
    }

    static T Function<T>(IntPtr library, string name) where T : class
    {
        IntPtr address = GetProcAddress(library, name);
        if (address == IntPtr.Zero) throw new Exception("scc_lib.dll has no " + name + ". redscript 0.5.28 or later is needed.");
        return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
    }

    static byte[] Utf8(string text) { return Encoding.UTF8.GetBytes(text + "\0"); }

    static bool Compile(Options options, string r6)
    {
        string dll = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scc_lib.dll");
        IntPtr library = LoadLibrary(dll);
        if (library == IntPtr.Zero) throw new Exception("Could not load " + dll + " (error " + Marshal.GetLastWin32Error() + ")");
        // Looked up first, so that a DLL that is too old is reported before anything is written.
        var create = Function<Create>(library, "scc_settings_new");
        var quiet = Function<Act>(library, "scc_settings_disable_error_popup");
        var setCache = Function<SetPath>(library, "scc_settings_set_custom_cache_file");
        var setOutput = Function<SetPath>(library, "scc_settings_set_output_cache_file");
        var addPath = Function<SetPath>(library, "scc_settings_add_script_path");
        var compile = Function<Get>(library, "scc_compile");
        var success = Function<Get>(library, "scc_get_success");
        var free = Function<Act>(library, "scc_free_result");

        IntPtr settings = create(Utf8(r6));
        quiet(settings);
        setCache(settings, Utf8(options.CacheFile ?? Path.Combine(options.CacheDir ?? Path.Combine(r6, "cache"), Bundle)));
        if (options.Output != null) setOutput(settings, Utf8(options.Output));
        // scc.exe ignores a list it cannot read as well.
        string[] more = new string[0];
        if (options.PathsFile != null) try { more = File.ReadAllLines(options.PathsFile); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        foreach (string path in more) addPath(settings, Utf8(path));

        // This takes the settings over, only the result has to be freed.
        IntPtr result = compile(settings);
        bool good = success(result) != IntPtr.Zero;
        free(result);
        return good;
    }
}
