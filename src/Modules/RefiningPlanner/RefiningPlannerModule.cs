using System;
using System.Windows;
using AOToolbox.Core;

namespace AOToolbox.Modules.RefiningPlanner
{
    public class RefiningPlannerModule : IToolboxModule
    {
        private RefiningPlannerView _view;

        public string Id { get { return "refining-planner"; } }
        public string Title { get { return "Planejador de Refino"; } }
        public string IconGlyph { get { return "⛏"; } }
        public string Subtitle { get { return "Calculadora de RRR (36,7% / 53,9%), Prata por Foco e Lista de Compra de Lotes (Americas)"; } }
        public string Version { get { return AppVersion.Version; } }

        public FrameworkElement CreateView(AppServices services)
        {
            if (_view == null)
            {
                RefiningEngine engine = new RefiningEngine(services);
                _view = new RefiningPlannerView(services, engine, Id);
            }
            return _view;
        }

        public void RefreshModuleData(bool forceLive)
        {
            if (_view != null) _view.TriggerScan(forceLive);
        }

        public void FocusSearchBox()
        {
            if (_view != null) _view.FocusSearch();
        }

        public void OnClosing()
        {
            if (_view != null) _view.SaveCurrentSettings();
        }
    }
}
