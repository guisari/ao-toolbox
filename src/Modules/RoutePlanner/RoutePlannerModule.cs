using System;
using System.Windows;
using AOToolbox.Core;

namespace AOToolbox.Modules.RoutePlanner
{
    public class RoutePlannerModule : IRoutePlannerModule
    {
        public const string ModuleId = "route-planner";
        private RoutePlannerView _view;

        public string Id { get { return ModuleId; } }
        public string Title { get { return "Mapa & Rotas"; } }
        public string IconGlyph { get { return "🗺"; } }
        public string Subtitle { get { return "Mapa Interativo do Continente Real, Subterrâneo de Caerleon, Rotas Seguras e Montarias"; } }
        public string Version { get { return AppVersion.Version; } }

        public FrameworkElement CreateView(AppServices services)
        {
            if (_view == null)
            {
                _view = new RoutePlannerView(services, Id);
            }
            return _view;
        }

        public void OpenRoute(RoutePlanRequest request)
        {
            if (_view != null && request != null)
            {
                _view.ApplyExternalRouteRequest(request);
            }
        }

        public void RefreshModuleData(bool forceLive)
        {
            // Pure offline interactive cartographic module (no live market HTTP fetch needed)
        }

        public void FocusSearchBox()
        {
            if (_view != null)
            {
                _view.FocusSearch();
            }
        }

        public void OnClosing()
        {
            if (_view != null)
            {
                _view.SaveState();
            }
        }
    }
}
