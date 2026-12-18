@echo off
dotnet "%~dp0TrovianSetup.dll" --remove
if errorlevel 1 echo Removal failed. See START-HERE.txt.
pause
