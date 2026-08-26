using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace REXtractor
{
    public partial class MainForm : Form
    {
        private readonly string ConfigFile = "config.ini";
        private Config cfg;

        public MainForm()
        {
            InitializeComponent();
            LoadConfig();
            listBoxFiles.AllowDrop = true;
            listBoxFiles.DragEnter += ListBoxFiles_DragEnter;
            listBoxFiles.DragDrop += ListBoxFiles_DragDrop;
            txtLog.Multiline = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            numWorkers.Value = cfg.Workers;
            txtOutputDir.Text = cfg.OutputDir;
        }

        private void LoadConfig()
        {
            cfg = Config.Load(ConfigFile);
        }

        private void ListBoxFiles_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void ListBoxFiles_DragDrop(object sender, DragEventArgs e)
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            foreach (var f in files)
            {
                if (!listBoxFiles.Items.Contains(f))
                    listBoxFiles.Items.Add(f);
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Multiselect = true;
            ofd.Filter = "EXE/DLL/PYD|*.exe;*.dll;*.pyd|All files|*.*";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                foreach (var f in ofd.FileNames)
                    if (!listBoxFiles.Items.Contains(f))
                        listBoxFiles.Items.Add(f);
            }
        }

        private void btnClear_Click(object sender, EventArgs e) => listBoxFiles.Items.Clear();

        private async void btnStart_Click(object sender, EventArgs e)
        {
            if (listBoxFiles.Items.Count == 0)
            {
                MessageBox.Show("请先添加文件或目录。");
                return;
            }
            btnStart.Enabled = false;
            int workers = (int)numWorkers.Value;
            cfg.OutputDir = txtOutputDir.Text;
            cfg.Workers = workers;
            cfg.Save(ConfigFile);

            var items = listBoxFiles.Items.Cast<string>().ToList();
            Log($"开始处理 {items.Count} 个项目，线程数={workers}");
            var cts = new ConcurrentBag<TaskResult>();
            var sw = Stopwatch.StartNew();

            var tasks = Partitioner.Create(items).GetPartitions(workers)
                .Select(part => Task.Run(async () =>
                {
                    using (part)
                    {
                        while (part.MoveNext())
                        {
                            string path = part.Current;
                            Log($"处理: {path}");
                            try
                            {
                                var r = await Task.Run(() => Wrappers.DetectAndDispatch(path, cfg));
                                cts.Add(r);
                                Log($"完成: {path} -> {r.OutputDir}");
                            }
                            catch (Exception ex)
                            {
                                Log($"错误: {path} : {ex.Message}");
                            }
                        }
                    }
                })).ToArray();

            await Task.WhenAll(tasks);
            sw.Stop();
            Log($"全部完成，耗时 {sw.Elapsed.TotalSeconds:F1}s");
            btnStart.Enabled = true;
            MessageBox.Show("处理已完成。");
        }

        private void Log(string msg)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => Log(msg)));
                return;
            }
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}{Environment.NewLine}");
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            var sel = listBoxFiles.SelectedItems.Cast<object>().ToArray();
            foreach (var s in sel) listBoxFiles.Items.Remove(s);
        }

        private void btnBrowseOutput_Click(object sender, EventArgs e)
        {
            using var fbd = new FolderBrowserDialog();
            if (fbd.ShowDialog() == DialogResult.OK)
            {
                txtOutputDir.Text = fbd.SelectedPath;
            }
        }

        private void btnExit_Click(object sender, EventArgs e) => Close();
    }
}
