using System;
using System.Windows;
using AOToolbox.Core;

namespace AOToolbox.Modules.CraftingPlanner
{
    public class CraftingPlannerModule : IToolboxModule
    {
        private CraftingPlannerView _view;

        public string Id { get { return "crafting-planner"; } }
        public string Title { get { return "Planejador de Crafting"; } }
        public string IconGlyph { get { return "🔨"; } }
        public string Subtitle { get { return "Calculadora de Receitas, Bônus por Cidade (24,8% / 47,9% / Hideout) e Venda Reais vs. Black Market"; } }
        public string Version { get { return "1.1.0"; } }

        public FrameworkElement CreateView(AppServices services)
        {
            if (_view == null)
            {
                CraftingEngine engine = new CraftingEngine(services);
                _view = new CraftingPlannerView(services, engine, Id);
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
