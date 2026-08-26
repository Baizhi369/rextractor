# REXtractor (C#) — 本地构建说明

前提
- Windows 11 x64
- .NET 6/7 SDK 已安装並在 PATH（下载 https://dotnet.microsoft.com/）
- 你需要预先安装并配置外部工具（pyinstxtractor-ng, decompyle3/uncompyle6, ilspycmd, Ghidra 等）
- 把上述源文件保存为同一目录

使用
1. 编辑 config.ini，修改外部工具路径（ilspy_cmd, ghidra_headless）以及 output_dir、workers。
2. 双击 build.bat（或在命令行运行）来构建并发布为单文件 exe，输出到 dist\ 下。
3. 运行 dist\REXtractor.exe（或 dist\REXtractor），程序提供 GUI，支持拖放多个文件进行处理。
4. 运行 make_release.bat 可以生成 release.zip（你可手动把第三方二进制放到 release\\extern\\ 下，再打包）。

说明
- 程序仅为“调度器/包装器”，会调用你系统上安装的开源工具进行提取/反编译/分析。
- .pyd/.dll 是原生模块，不能还原為 Python 源，只能提取字符串/接口或交给 Ghidra 做深度分析。
- 若需我把 ilspycmd.exe 等第三方二进制也自动下載并放入 release，請明确授权并注意第三方许可（我不會自动下載并上传这些二進制，但可在脚本中加入“如果未發現则自动下载”的逻辑供你审阅）。

法律合规
- 请仅对你有授权的样本使用本工具。对任何第三方受版权保护软件进行未经授权的逆向在许多司法���区是违法的.
