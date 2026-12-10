@ECHO OFF
move "%~dp0\____commit.cs" "%~dp0\____commit.cs.bak"
echo | set /p="static class ____ { public static string commit=" > "%~dp0\____commit.cs"
<nul set /p =^""" >> "%~dp0\____commit.cs"
for /f "usebackq delims=;" %%i in (`git log -1 --pretty^=^%%h`) do echo | set /p="%%i" >> "%~dp0\____commit.cs"
<nul set /p =^""" >> "%~dp0\____commit.cs"
<nul set /p ="; }" >> "%~dp0\____commit.cs"
call "%~dp0\build.cmd" debug x86_x64
call "%~dp0\build.cmd" release x86_x64
call "%~dp0\build.cmd" release x64
call "%~dp0\build.cmd" debug x64
call "%~dp0\build.cmd" release x86
call "%~dp0\build.cmd" debug x86
move "%~dp0\____commit.cs.bak" "%~dp0\____commit.cs"
rmdir /Q /S "%~dp0\..\BUILD"
mkdir "%~dp0\..\BUILD"
cd "%~dp0\..\JKL\bin\"
::make re zip
7z a "%~dp0\..\BUILD\jkl.zip" -mx=9 "*"
7z a "%~dp0\..\BUILD\Release_x86_x64.zip" -mx=9 "*"
cd "%~dp0\bin\Release_x86_x64"
7z a "%~dp0\..\BUILD\Release_x86_x64.zip" -mx=9 "TextSwitcher.exe" "TextSwitcher.exe.config"
cd "%~dp0\bin\Release_x86\"
7z a "%~dp0\..\BUILD\Release_x86.zip" -mx=9 "TextSwitcher.exe" "TextSwitcher.exe.config"
cd "%~dp0\bin\Release_x64\"
7z a "%~dp0\..\BUILD\Release_x64.zip" -mx=9 "TextSwitcher.exe" "TextSwitcher.exe.config"
cd "%~dp0\bin\Dev_AnyCPU\"
7z a "%~dp0\..\BUILD\Debug_x86_x64.zip" -mx=9 "TextSwitcher.Dev.exe" "TextSwitcher.Dev.exe.config" "AS_dict.txt"
cd "%~dp0\bin\Dev_x86\"
7z a "%~dp0\..\BUILD\Debug_x86.zip" -mx=9 "TextSwitcher.Dev.exe" "TextSwitcher.Dev.exe.config" "AS_dict.txt"
cd "%~dp0\bin\Dev_x64\"
7z a "%~dp0\..\BUILD\Debug_x64.zip" -mx=9 "TextSwitcher.Dev.exe" "TextSwitcher.Dev.exe.config" "AS_dict.txt"
cd "%~dp0\.."
7z a "%~dp0\..\BUILD\AS_dict.zip" -mx=9 "AS_dict.txt"
cd "%~dp0"