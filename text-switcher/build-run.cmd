@echo off
pushd "%~dp0"
"%windir%\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe" Mahou.csproj /nologo /p:Configuration=Debug /p:Platform=AnyCPU
if errorlevel 1 (
    popd
    exit /b 1
)
start "" "bin\Dev_AnyCPU\TextSwitcher.Dev.exe"
popd
