@echo off
setlocal
set "DUKE3D_RADAR_EXE=%~dp0Duke3DRadar.exe"
if exist "%DUKE3D_RADAR_EXE%" goto run
set "DUKE3D_RADAR_EXE=%~dp0bin\Duke3DRadar.exe"
if exist "%DUKE3D_RADAR_EXE%" goto run
echo Duke3DRadar.exe not found.
pause
exit /b 1
:run
start "" "%DUKE3D_RADAR_EXE%"