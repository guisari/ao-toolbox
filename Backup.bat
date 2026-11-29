@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

set "VER=%~1"
if "%VER%"=="" (
    echo Uso: Backup.bat ^<versao^>
    exit /b 1
)

set "BDIR=backups\v%VER%"
if not exist "%BDIR%" mkdir "%BDIR%"

if exist "AOToolbox.exe" (
    copy /y "AOToolbox.exe" "%BDIR%\AOToolbox_v%VER%.exe" >nul
)

tar.exe -a -c -f "%BDIR%\AO_Toolbox_v%VER%_src.zip" src Compile.bat Backup.bat README.md CHANGELOG.md LICENSE

echo Backup da versao v%VER% salvo em %DATE% %TIME% > "%BDIR%\backup_info.txt"
echo [BACKUP OK] Versao v%VER% arquivada em "%BDIR%"
endlocal
