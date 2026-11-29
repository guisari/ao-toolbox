using System;
using System.Windows;
using AOToolbox.Core;

namespace AOToolbox.Modules.CaerleonAdvisor
{
    public class CaerleonAdvisorModule : IToolboxModule
    {
        private CaerleonAdvisorView _view;

        public string Id { get { return "caerleon-advisor"; } }
        public string Title { get { return "Caerleon Advisor"; } }
        public string IconGlyph { get { return "⚔️"; } }
        public string Subtitle { get { return "Arbitragem de Mercado Negro & Caerleon com Alocação de Orçamento (Americas)"; } }
        public string Version { get { return "1.0.0"; } }

        public FrameworkElement CreateView(AppServices services)
        {
            if (_view == null)
            {
                MarketAnalyzer analyzer = new MarketAnalyzer(services.Catalog, services.Http);
                _view = new CaerleonAdvisorView(services, analyzer, Id);
            }
            return _view;
        }

        public void OnClosing()
        {
            if (_view != null)
            {
                _view.SaveCurrentSettings();
            }
        }
    }
}
