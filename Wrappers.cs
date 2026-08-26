using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace REXtractor
{
    public class TaskResult
    {
        public string InputPath { get; set; }
        public string OutputDir { get; set; }
        public bool Success { get; set; } = true;
        public string Error { get; set; }
    }

    public static class Wrappers
    {
        private static readonly int DefaultTimeout = 600 * 1000; // ms

        public static TaskResult DetectAndDispatch(string path, Config cfg)
        {
            var t = new TaskResult { InputPath = path };
            string outdir = Path.Combine(cfg.OutputDir, Path.GetFileNameWithoutExtension(path) + "_" + DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Directory.CreateDirectory(outdir);
            t.OutputDir = outdir;

            try
            {
                if (!File.Exists(path))
                    throw new FileNotFoundException(path);

                if (IsPE(path))
                {
                    // detect pyinstaller first by searching known markers
                    if (IsPyInstaller(path))
                    {
                        RunPyinstExtract(path, outdir, cfg);
                        // search for pyc and decompile
                        var pyc = Directory.EnumerateFiles(outdir, "*.pyc", SearchOption.AllDirectories).FirstOrDefault();
                        if (pyc != null)
                        {
                            DecompilePycDir(outdir, cfg);
                        }
                        else
                        {
                            // sometimes extractor outputs folder named 'extracted'
                            var anyPyc = Directory.EnumerateFiles(outdir, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".pyc")).FirstOrDefault();
                            if (anyPyc != null) DecompilePycDir(outdir, cfg);
                        }
                        AnalyzePeBasic(path, outdir);
                    }
                    else if (IsDotNet(path))
                    {
                        RunIlspy(path, outdir, cfg);
                    }
                    else
                    {
                        AnalyzePeBasic(path, outdir);
                        // try run ghidra headless if configured
                        if (!string.IsNullOrWhiteSpace(cfg.GhidraHeadless) && File.Exists(cfg.GhidraHeadless))
                        {
                            RunGhidra(path, outdir, cfg);
                        }
                    }
                }
                else
                {
                    // not PE, skip
                    t.Success = false;
                    t.Error = "非PE文件，当前仅支持PE";
                }
            }
            catch (Exception ex)
            {
                t.Success = false;
                t.Error = ex.ToString();
            }

            return t;
        }

        public static bool IsPE(string path)
        {
            try
            {
                using var fs = File.OpenRead(path);
                Span<byte> header = stackalloc byte[2];
                fs.Read(header);
                return header[0] == (byte)'M' && header[1] == (byte)'Z';
            }
            catch { return false; }
        }

        public static bool IsPyInstaller(string path)
        {
            // heuristic search in first 200KB for 'PYZ', 'pyi', 'PyInstaller'
            try
            {
                using var fs = File.OpenRead(path);
                int len = (int)Math.Min(200 * 1024, fs.Length);
                byte[] buf = new byte[len];
                fs.Read(buf, 0, len);
                string s = Encoding.ASCII.GetString(buf);
                if (s.Contains("PYZ") || s.Contains("pyi") || s.Contains("PyInstaller"))
                    return true;
            }
            catch { }
            return false;
        }

        public static bool IsDotNet(string path)
        {
            // simple heuristic: search for "mscoree.dll" or "CorExeMain" or "CLR Image"
            try
            {
                using var fs = File.OpenRead(path);
                int len = (int)Math.Min(200 * 1024, fs.Length);
                byte[] buf = new byte[len];
                fs.Read(buf, 0, len);
                string s = Encoding.ASCII.GetString(buf);
                if (s.IndexOf("mscoree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    s.IndexOf("CorExeMain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    s.IndexOf(".NET", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            catch { }
            return false;
        }

        private static void RunPyinstExtract(string path, string outdir, Config cfg)
        {
            var cmd = cfg.PyinstCmd;
            // pyinstxtractor typically extracts in current working dir; run with working dir = outdir
            RunProcess(cmd, $"\"{path}\"", outdir, 3 * 60 * 1000);
        }

        private static void DecompilePycDir(string extractedDir, Config cfg)
        {
            // find .pyc files and run decompilers
            var dec1 = cfg.Decompyle3Cmd;
            var dec2 = cfg.Uncompyle6Cmd;
            foreach (var pyc in Directory.EnumerateFiles(extractedDir, "*.pyc", SearchOption.AllDirectories))
            {
                var outpy = Path.Combine(Path.GetDirectoryName(pyc), Path.GetFileNameWithoutExtension(pyc) + ".decompiled.py");
                // try decompyle3
                var r = RunProcess(dec1, $"-o \"{outpy}\" \"{pyc}\"", Path.GetDirectoryName(pyc), 60 * 1000);
                if (r.ExitCode != 0)
                {
                    RunProcess(dec2, $"-o \"{outpy}\" \"{pyc}\"", Path.GetDirectoryName(pyc), 60 * 1000);
                }
            }
        }

        private static void RunIlspy(string path, string outdir, Config cfg)
        {
            var ilspy = cfg.IlspyCmd;
            if (!File.Exists(ilspy))
                throw new FileNotFoundException("ilspycmd 未找到，請在 config.ini 指定 ilspy_cmd 路徑");
            var outproj = Path.Combine(outdir, "ilspy_out");
            Directory.CreateDirectory(outproj);
            RunProcess($"\"{ilspy}\"", $"-o \"{outproj}\" \"{path}\"", ".", 5 * 60 * 1000);
        }

        private static void RunGhidra(string path, string outdir, Config cfg)
        {
            var ghidra = cfg.GhidraHeadless;
            if (!File.Exists(ghidra))
                throw new FileNotFoundException("Ghidra headless 未找到");
            var projdir = Path.Combine(outdir, "ghidra_proj");
            Directory.CreateDirectory(projdir);
            // note: user must have ghidra script present if needed; basic call:
            RunProcess($"\"{ghidra}\"", $"\"{projdir}\" -import \"{path}\" -postScript ghidra_sample_script.py -scriptPath \"{Environment.CurrentDirectory}\" -deleteProject", ".", 15 * 60 * 1000);
        }

        private static void AnalyzePeBasic(string path, string outdir)
        {
            var baseName = Path.GetFileNameWithoutExtension(path);
            var outbase = Path.Combine(outdir, baseName + "_analysis");
            Directory.CreateDirectory(outbase);

            var data = File.ReadAllBytes(path);
            var sb = new StringBuilder();
            for (int i = 0; i < data.Length; i++)
            {
                // extract ascii strings >=4
                int j = i;
                while (j < data.Length && data[j] >= 0x20 && data[j] <= 0x7e) j++;
                if (j - i >= 4)
                {
                    var s = Encoding.ASCII.GetString(data, i, j - i);
                    sb.AppendLine(s);
                    i = j;
                }
            }
            File.WriteAllText(Path.Combine(outbase, "strings.txt"), sb.ToString());
            // exports: skip complex parsing here; user can rely on Ghidra for detailed listing
        }

        private static (int ExitCode, string StdOut, string StdErr) RunProcess(string exe, string args, string workdir, int timeoutMs)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = workdir
                };
                using var p = Process.Start(psi);
                if (p == null) return (-1, "", "start failed");
                var outTask = p.StandardOutput.ReadToEndAsync();
                var errTask = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    return (-1, "", "timeout");
                }
                var sout = outTask.Result;
                var serr = errTask.Result;
                return (p.ExitCode, sout, serr);
            }
            catch (Exception ex)
            {
                return (-999, "", ex.ToString());
            }
        }
    }
}
