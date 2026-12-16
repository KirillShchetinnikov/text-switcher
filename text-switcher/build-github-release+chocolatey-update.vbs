set fso = CreateObject("Scripting.FileSystemObject")
set shell = WScript.CreateObject("WScript.Shell")
dim switcherVersion
dim ver
' Create release
shell.Run "clean.cmd && build.cmd release x86_x64 GITHUB_RELEASE", 1, true
ver = fso.GetFileVersion("bin\Release_x86_x64\TextSwitcher.exe")
dim parts
parts = Split(ver, ".")
ver = parts(0) & "." & parts(1) & "." & parts(2)
switcherVersion =  "TextSwitcher-v" & ver
' Create a local release archive. The Chocolatey installer verifies the GitHub asset digest.
shell.Run "cmd.exe /c " & _
 "cd bin\Release_x86_x64 &&" & _ 
 "7z a " & switcherVersion & ".zip -mx=9 TextSwitcher.exe TextSwitcher.exe.config ..\..\..\LICENSE.md && " & _
 "cd ..\..\..\JKL && " & _
 "make re zip && " & _
 "7z a ..\Mahou\bin\Release_x86_x64\" & switcherVersion & ".zip -mx=9 .\bin\*", 1, true
' Update chocolatey
dim RegEx
set RegEx = new RegExp
RegEx.Global = true
RegEx.Pattern="<version>.*</version>"
nuspec_path = "..\Chocolatey\TextSwitcher.nuspec"
' Replace nuspec version
set nuf = fso.OpenTextFile(nuspec_path, 1)
nuspec = nuf.ReadAll
repl = RegEx.Replace(nuspec, "<version>" & ver & "</version>")
set nuw = fso.CreateTextFile(nuspec_path, true)
nuw.Write(repl)
nuw.close
' Pack Text Switcher for Chocolatey.
shell.Run "cmd.exe /c " & _
"cd ..\Chocolatey && " & _
"cpack", 1, true
