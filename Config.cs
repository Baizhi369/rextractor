using System;
using System.IO;
using System.Collections.Generic;
using System.Text;

namespace REXtractor
{
    public class Config
    {
        public string PyinstCmd { get; set; } = "pyinstxtractor-ng";
        public string Decompyle3Cmd { get; set; } = "decompyle3";
        public string Uncompyle6Cmd { get; set; } = "uncompyle6";
        public string IlspyCmd { get; set; } = @"C:\tools\ilspy\ilspycmd.exe";
        public string GhidraHeadless { get; set; } = @"C:\ghidra\ghidra_10.3_PUBLIC\support\analyzeHeadless.bat";
        public string OutputDir { get; set; } = "output";
        public int Workers { get; set; } = 3;
        public int FileTimeoutSeconds { get; set; } = 600;

        public static Config Load(string path)
        {
            var cfg = new Config();
            if (!File.Exists(path)) { cfg.Save(path); return cfg; }
            var lines = File.ReadAllLines(path);
            foreach (var l in lines)
            {
                var t = l.Trim();
                if (t.StartsWith("#") || t == "" || !t.Contains("=")) continue;
                var parts = t.Split('=', 2);
                var k = parts[0].Trim(); var v = parts[1].Trim();
                switch (k)
                {
                    case "pyinstxtractor_cmd": cfg.PyinstCmd = v; break;
                    case "decompiler_decompyle3": cfg.Decompyle3Cmd = v; break;
                    case "decompiler_uncompyle6": cfg.Uncompyle6Cmd = v; break;
                    case "ilspy_cmd": cfg.IlspyCmd = v; break;
                    case "ghidra_headless": cfg.GhidraHeadless = v; break;
                    case "output_dir": cfg.OutputDir = v; break;
                    case "workers":
                        if (int.TryParse(v, out var w)) cfg.Workers = w; break;
                    case "file_timeout_seconds":
                        if (int.TryParse(v, out var ft)) cfg.FileTimeoutSeconds = ft; break;
                }
            }
            return cfg;
        }

        public void Save(string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# config.ini for REXtractor (simple parser)");
            sb.AppendLine($"pyinstxtractor_cmd = {PyinstCmd}");
            sb.AppendLine($"decompiler_decompyle3 = {Decompyle3Cmd}");
            sb.AppendLine($"decompiler_uncompyle6 = {Uncompyle6Cmd}");
            sb.AppendLine($"ilspy_cmd = {IlspyCmd}");
            sb.AppendLine($"ghidra_headless = {GhidraHeadless}");
            sb.AppendLine($"output_dir = {OutputDir}");
            sb.AppendLine($"workers = {Workers}");
            sb.AppendLine($"file_timeout_seconds = {FileTimeoutSeconds}");
            File.WriteAllText(path, sb.ToString());
        }
    }
}
