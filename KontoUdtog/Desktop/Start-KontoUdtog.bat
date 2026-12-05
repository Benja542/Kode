@echo off
setlocal
set "PROJECT=%~dp0KontoUdtogDesktop.csproj"
set "OUTPUT=%~dp0app"

dotnet publish "%PROJECT%" -c Release -r win-x64 --self-contained true -o "%OUTPUT%"
if errorlevel 1 exit /b %errorlevel%

start "" "%OUTPUT%\KontoUdtogDesktop.exe" --data-directory "%~dp0.." --import-directory "%~dp0..\Kontoudskrifter"
