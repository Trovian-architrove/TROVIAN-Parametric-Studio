@echo off
dotnet "%~dp0TrovianSetup.dll" %1
if errorlevel 1 echo Setup failed. See START-HERE.txt for manual instructions.
if not "%1"=="--test" pause
