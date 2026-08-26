@echo off
REM build.bat - 在 Windows 上用 dotnet 构建并发布 single-file self-contained exe
REM 先安装 .NET 6/7 SDK 并把 dotnet 加入 PATH
SETLOCAL

echo 正在恢复并构建项目...
dotnet restore

REM 发布为单文件、self-contained, 目标 win-x64
dotnet publish -c Release -r win-x64 /p:PublishSingleFile=true /p:IncludeAllContentForSelfExtract=true --self-contained true

IF %ERRORLEVEL% NEQ 0 (
  echo 构建失败
  pause
  exit /b 1
)

REM 复制输出到 dist
if exist dist rmdir /s /q dist
mkdir dist
xcopy /E /I /Y bin\Release\net6.0-windows\win-x64\publish\* dist\

echo 构建完成，输出位于 dist\ .
pause
