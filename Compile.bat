@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"

echo [AO Toolbox] Compilando AOToolbox.exe v1.0.0...
"%FW%\csc.exe" /nologo /optimize+ /target:winexe /out:"AOToolbox.exe" ^
    /r:"%FW%\System.dll" ^
    /r:"%FW%\System.Core.dll" ^
    /r:"%FW%\System.Net.Http.dll" ^
    /r:"%FW%\System.Web.Extensions.dll" ^
    /r:"%FW%\System.Xaml.dll" ^
    /r:"%FW%\WPF\WindowsBase.dll" ^
    /r:"%FW%\WPF\PresentationCore.dll" ^
    /r:"%FW%\WPF\PresentationFramework.dll" ^
    "src\AssemblyInfo.cs" ^
    "src\Program.cs" ^
    "src\Core\IToolboxModule.cs" ^
    "src\Core\AppServices.cs" ^
    "src\Core\ModuleSettingsStore.cs" ^
    "src\Core\FormatHelpers.cs" ^
    "src\Core\CatalogManager.cs" ^
    "src\Core\IconCache.cs" ^
    "src\Core\UiTheme.cs" ^
    "src\Shell\ShellWindow.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonModels.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonViewModels.cs" ^
    "src\Modules\CaerleonAdvisor\MarketAnalyzer.cs" ^
    "src\Modules\CaerleonAdvisor\SimuladorWindow.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonAdvisorView.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonAdvisorModule.cs"

if errorlevel 1 (
    echo [ERRO] Falha na compilacao.
    exit /b 1
)

echo [OK] AOToolbox.exe compilado com sucesso!
endlocal
