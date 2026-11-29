using System;
using System.Net.Http;
using System.Windows;

namespace AOToolbox.Core
{
    public class AppServices
    {
        public string BaseDir { get; private set; }
        public HttpClient Http { get; private set; }
        public AmericasMarketClient Market { get; private set; }
        public CatalogManager Catalog { get; private set; }
        public IconCache Icons { get; private set; }
        public ModuleSettingsStore Settings { get; private set; }
        public Window OwnerWindow { get; set; }
        public Action<string> ToastCallback { get; set; }
        public Action<string> NavigateModuleCallback { get; set; }
        public Action<RoutePlanRequest> OpenRouteInMapCallback { get; set; }

        public AppServices(
            string baseDir,
            HttpClient http,
            AmericasMarketClient market,
            CatalogManager catalog,
            IconCache icons,
            ModuleSettingsStore settings)
        {
            BaseDir = baseDir;
            Http = http;
            Market = market;
            Catalog = catalog;
            Icons = icons;
            Settings = settings;
        }

        public void ShowToast(string message)
        {
            Action<string> cb = ToastCallback;
            if (cb != null)
            {
                cb(message);
            }
        }

        public void NavigateToModule(string moduleId)
        {
            Action<string> cb = NavigateModuleCallback;
            if (cb != null && !string.IsNullOrEmpty(moduleId))
            {
                cb(moduleId);
            }
        }

        public void OpenRouteInMap(RoutePlanRequest request)
        {
            Action<RoutePlanRequest> cb = OpenRouteInMapCallback;
            if (cb != null && request != null)
            {
                cb(request);
            }
        }
    }
}
