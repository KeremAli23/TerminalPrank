@echo off
title Terminal Prank - EXE Builder
echo Building the harmless visual simulation...
dotnet publish TerminalPrank.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
if errorlevel 1 (
  echo.
  echo Build failed. Install the .NET 8 SDK and try again.
  pause
  exit /b 1
)
echo.
echo Finished. EXE location:
echo bin\Release\net8.0-windows\win-x64\publish\TerminalPrank.exe
pause
