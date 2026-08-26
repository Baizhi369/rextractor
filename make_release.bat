@echo off
REM make_release.bat - 生成 release.zip（会把 dist 内容打包）
SET OUT=release
if exist %OUT% rmdir /s /q %OUT%
mkdir %OUT%
xcopy /E /I /Y dist\* %OUT%\
copy README.md %OUT% 2>nul
copy config.ini %OUT% 2>nul
echo 请手动将 ilspycmd.exe / ghidra 等外部二进制放到 %OUT%\\extern\\ 下（若需要一起打包）
if exist "%ProgramFiles%\7-Zip\7z.exe" (
  "%ProgramFiles%\7-Zip\7z.exe" a release.zip %OUT%\*
) else (
  powershell -Command "Compress-Archive -Path '%OUT%\\*' -DestinationPath release.zip -Force"
)
echo release.zip 已生成
pause
