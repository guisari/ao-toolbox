using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using AOToolbox.Core;
using AOToolbox.Modules.CaerleonAdvisor;
using AOToolbox.Modules.CraftingPlanner;
using AOToolbox.Modules.FarmingGuide;
using AOToolbox.Modules.RefiningPlanner;
using AOToolbox.Modules.RoutePlanner;
using AOToolbox.Shell;

namespace AOToolbox
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            ConfigureNetwork();
            UiControls.InitializeGlobalColumnMenus();

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            DirectoryInfo dirInfo = new DirectoryInfo(exeDir);
            string baseDir = (string.Equals(dirInfo.Name, "bin", StringComparison.OrdinalIgnoreCase) && dirInfo.Parent != null)
                ? dirInfo.Parent.FullName
                : dirInfo.FullName;

            HttpClientHandler handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            HttpClient httpClient = new HttpClient(handler);
            httpClient.Timeout = TimeSpan.FromSeconds(25);
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "AOToolbox/" + AppVersion.Version + " (Americas; OpenSource)");
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");

            bool smokeTest = HasFlag(args, "--smoke-test");

            AmericasMarketClient marketClient = new AmericasMarketClient(httpClient);
            CatalogManager catalog = new CatalogManager(baseDir);
            catalog.Initialize(httpClient, !smokeTest);

            IconCache iconCache = new IconCache(baseDir, httpClient);
            ModuleSettingsStore settingsStore = new ModuleSettingsStore(baseDir);

            AppServices services = new AppServices(baseDir, httpClient, marketClient, catalog, iconCache, settingsStore);

            // Register all AO Toolbox modules (each gets its own isolated top-level tab)
            List<IToolboxModule> modules = new List<IToolboxModule>
            {
                new CaerleonAdvisorModule(),
                new RoutePlannerModule(),
                new RefiningPlannerModule(),
                new CraftingPlannerModule(),
                new FarmingGuideModule()
            };

            if (smokeTest)
            {
                try
                {
                    ShellWindow testShell = new ShellWindow(services, modules);
                    // Force instantiate every registered module view to validate all XAML templates
                    for (int i = 0; i < modules.Count; i++)
                    {
                        FrameworkElement view = modules[i].CreateView(services);
                        if (view == null) throw new InvalidOperationException("Null view for " + modules[i].Id);
                    }

                    // Validate cross-module route link & multi-city pathfinder
                    RoutePlanRequest testRouteReq = new RoutePlanRequest
                    {
                        OriginCity = "Lymhurst",
                        Waypoints = new List<string> { "Bridgewatch", "Martlock" },
                        DestinationCity = "Caerleon",
                        PreferredStrategy = "shortest",
                        CargoValueSilver = 2450000,
                        ExpectedProfitSilver = 520000,
                        CargoUnits = 34,
                        DistinctItems = 7,
                        SourceModuleId = "caerleon-advisor",
                        SourceTitle = "Smoke Test Multi-Cidades"
                    };
                    services.OpenRouteInMap(testRouteReq);

                    RoyalContinentGraph gTest = RoyalContinentGraph.Shared;
                    ComputedRouteResult rFsCaer = gTest.ComputeRoute("Fort Sterling", null, "Caerleon", "shortest", 1500000);
                    ComputedRouteResult rMtCaer = gTest.ComputeRoute("Martlock", null, "Caerleon", "shortest", 1500000);
                    ComputedRouteResult rBwCaer = gTest.ComputeRoute("Bridgewatch", null, "Caerleon", "shortest", 1500000);
                    ComputedRouteResult rLyCaer = gTest.ComputeRoute("Lymhurst", null, "Caerleon", "shortest", 1500000);
                    ComputedRouteResult rThCaer = gTest.ComputeRoute("Thetford", null, "Caerleon", "shortest", 1500000);
                    ComputedRouteResult rThLy = gTest.ComputeRoute("Thetford", null, "Lymhurst", "shortest", 1500000);
                    ComputedRouteResult rSafeRing = gTest.ComputeRoute("Fort Sterling", null, "Lymhurst", "safe_only", 5000000);

                    if (!rFsCaer.Found || rFsCaer.TotalJumps != 6 ||
                        !rMtCaer.Found || rMtCaer.TotalJumps != 6 ||
                        !rBwCaer.Found || rBwCaer.TotalJumps != 7 ||
                        !rLyCaer.Found || rLyCaer.TotalJumps != 7 ||
                        !rThCaer.Found || rThCaer.TotalJumps != 7 ||
                        !rThLy.Found || rThLy.TotalJumps != 10 ||
                        !rSafeRing.Found || rSafeRing.RedZonesCount != 0 || rSafeRing.TotalJumps != 7)
                    {
                        throw new InvalidOperationException("Shortest route jump count validation failed.");
                    }
                    // Ensure Fort Sterling does NOT jump directly to Cairn Fidair
                    if (rFsCaer.Nodes.Count > 1 && string.Equals(rFsCaer.Nodes[1].Name, "Cairn Fidair", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("Invalid direct edge Fort Sterling -> Cairn Fidair detected!");
                    }

                    int oreT5Primary = 0;
                    for (int z = 0; z < gTest.AllNodes.Count; z++)
                    {
                        if (gTest.AllNodes[z].GetResourceAbundanceRank("ORE", 5, true) == 3)
                            oreT5Primary++;
                    }
                    if (oreT5Primary <= 0)
                    {
                        throw new InvalidOperationException("Resource highlight filter validation failed.");
                    }

                    File.WriteAllText(Path.Combine(baseDir, "cache", "smoke_ok.txt"),
                        string.Format("OK | Version={0} | FS={1} | MT={2} | BW={3} | LY={4} | TH={5} | TH_LY={6} | Safe={7}",
                            AppVersion.Version, rFsCaer.TotalJumps, rMtCaer.TotalJumps, rBwCaer.TotalJumps,
                            rLyCaer.TotalJumps, rThCaer.TotalJumps, rThLy.TotalJumps, rSafeRing.TotalJumps));
                    return 0;
                }
                catch (Exception ex)
                {
                    File.WriteAllText(Path.Combine(baseDir, "cache", "smoke_ok.txt"), "ERR: " + ex.ToString());
                    return 2;
                }
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            ShellWindow shellWindow = new ShellWindow(services, modules);
            app.Run(shellWindow);
            return 0;
        }

        private static void ConfigureNetwork()
        {
            ServicePointManager.DefaultConnectionLimit = 20;
            ServicePointManager.Expect100Continue = false;
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
            }
            catch
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            }
        }

        private static bool HasFlag(string[] args, string flag)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
