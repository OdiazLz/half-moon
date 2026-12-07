@echo off
cd /d "%~dp0"
dotnet publish HalfMoon.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publicado
if not errorlevel 1 start "" explorer "%~dp0publicado"
pause
