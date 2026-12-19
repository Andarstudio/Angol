@echo off
setlocal
echo === restore ===
dotnet restore Angol.sln || exit /b 1
echo === build (Release) ===
dotnet build Angol.sln -c Release --no-restore || exit /b 1
echo === tests on .NET Framework 4.8 (64-bit) ===
dotnet test tests\Angol.Tests -f net48 -c Release --no-build || exit /b 1
echo === example, 32-bit and 64-bit executables ===
dotnet publish examples\ParseAndQuery -f net48 -c Release -p:PlatformTarget=x86 -o artifacts\x86 || exit /b 1
dotnet publish examples\ParseAndQuery -f net48 -c Release -p:PlatformTarget=x64 -o artifacts\x64 || exit /b 1
echo.
echo Run artifacts\x86\ParseAndQuery.exe and artifacts\x64\ParseAndQuery.exe
echo (the first line after the header shows whether it ran as a 32-bit or 64-bit process).
