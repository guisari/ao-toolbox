@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

set "VER=1.4.1"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"

echo [AO Toolbox] Compilando AOToolbox.exe v%VER%...
if not exist "cache" mkdir "cache"
if exist "cache\AOToolbox_prev.bak" del /f /q "cache\AOToolbox_prev.bak" >nul 2>&1
if exist "AOToolbox.exe" move /y "AOToolbox.exe" "cache\AOToolbox_prev.bak" >nul 2>&1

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
    "src\Core\RouteLinkModels.cs" ^
    "src\Core\AmericasMarketClient.cs" ^
    "src\Core\AppServices.cs" ^
    "src\Core\ModuleSettingsStore.cs" ^
    "src\Core\FormatHelpers.cs" ^
    "src\Core\CatalogManager.cs" ^
    "src\Core\IconCache.cs" ^
    "src\Core\UiTheme.cs" ^
    "src\Core\UiControls.cs" ^
    "src\Shell\ShellWindow.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonModels.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonViewModels.cs" ^
    "src\Modules\CaerleonAdvisor\MarketAnalyzer.cs" ^
    "src\Modules\CaerleonAdvisor\SimuladorWindow.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonAdvisorView.cs" ^
    "src\Modules\CaerleonAdvisor\CaerleonAdvisorModule.cs" ^
    "src\Modules\RoutePlanner\RoyalContinentData.cs" ^
    "src\Modules\RoutePlanner\RoyalContinentGraph.cs" ^
    "src\Modules\RoutePlanner\RoyalTerrainRenderer.cs" ^
    "src\Modules\RoutePlanner\InteractiveMapControl.cs" ^
    "src\Modules\RoutePlanner\RoutePlannerView.cs" ^
    "src\Modules\RoutePlanner\RoutePlannerModule.cs" ^
    "src\Modules\RefiningPlanner\RefiningEngine.cs" ^
    "src\Modules\RefiningPlanner\RefiningPlannerView.cs" ^
    "src\Modules\RefiningPlanner\RefiningPlannerModule.cs" ^
    "src\Modules\CraftingPlanner\CraftingEngine.cs" ^
    "src\Modules\CraftingPlanner\CraftingPlannerView.cs" ^
    "src\Modules\CraftingPlanner\CraftingPlannerModule.cs" ^
    "src\Modules\FarmingGuide\FarmingEngine.cs" ^
    "src\Modules\FarmingGuide\FarmingGuideView.cs" ^
    "src\Modules\FarmingGuide\FarmingGuideModule.cs"

if errorlevel 1 (
    echo [ERRO] Falha na compilacao.
    exit /b 1
)

echo [OK] AOToolbox.exe v%VER% compilado com sucesso!
call "%~dp0Backup.bat" "%VER%"
endlocal
