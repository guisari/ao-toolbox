using System;
using System.Windows;
using AOToolbox.Core;

namespace AOToolbox.Modules.CaerleonAdvisor
{
    public class CaerleonAdvisorModule : IToolboxModule
    {
        private CaerleonAdvisorView _view;

        public string Id { get { return "caerleon-advisor"; } }
        public string Title { get { return "Planejador de Marketflip"; } }
        public string IconGlyph { get { return "⚖"; } }
        public string Subtitle { get { return "Arbitragem e Flip de Mercado entre Cidades Reais, Mercado Negro, Caerleon e Brecilien (Americas)"; } }
        public string Version { get { return AppVersion.Version; } }

        public FrameworkElement CreateView(AppServices services)
        {
            if (_view == null)
            {
                MarketAnalyzer analyzer = new MarketAnalyzer(services.Catalog, services.Http);
                _view = new CaerleonAdvisorView(services, analyzer, Id);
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
