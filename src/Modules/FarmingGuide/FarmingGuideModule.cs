using System;
using System.Windows;
using AOToolbox.Core;

namespace AOToolbox.Modules.FarmingGuide
{
    public class FarmingGuideModule : IToolboxModule
    {
        private FarmingGuideView _view;

        public string Id { get { return "farming-guide"; } }
        public string Title { get { return "Fazendas & Ilhas"; } }
        public string IconGlyph { get { return "🌾"; } }
        public string Subtitle { get { return "Guias e Calculadoras de Hortas, Ervas, Criação de Animais e Bônus de Ilhas (Americas)"; } }
        public string Version { get { return "1.1.0"; } }

        public FrameworkElement CreateView(AppServices services)
        {
            if (_view == null)
            {
                FarmingEngine engine = new FarmingEngine(services);
                _view = new FarmingGuideView(services, engine, Id);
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
