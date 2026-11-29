using System;
using System.ComponentModel;
using System.Windows.Media;
using AOToolbox.Core;

namespace AOToolbox.Modules.CaerleonAdvisor
{
    public class PlanRowViewModel : INotifyPropertyChanged
    {
        private bool _isBought;
        public bool IsBought
        {
            get { return _isBought; }
            set
            {
                if (_isBought != value)
                {
                    _isBought = value;
                    OnPropertyChanged("IsBought");
                    OnPropertyChanged("RowOpacity");
                }
            }
        }

        public double RowOpacity { get { return _isBought ? 0.42 : 1.0; } }
        public AllocationEntry Entry { get; private set; }
        public OpportunityResult Opp { get { return Entry.Opportunity; } }
        public AsyncItemIcon Icon { get; private set; }

        public string ItemNamePt { get { return Opp.NamePt; } }
        public string SubInfo { get { return string.Format("Qualidade: {0}  •  {1}", Opp.BuyQualityName, Opp.CategoryLabel); } }
        public string SearchNamePt { get { return Opp.SearchNamePt; } }
        public string SearchNameEn { get { return Opp.SearchNameEn; } }

        public string QtyText { get { return Entry.RecommendedQty + "x"; } }
        public string ShareText { get { return string.Format(FormatHelpers.PtBr, "{0:0.0}% da banca", Entry.BudgetSharePercent); } }

        public string OriginTitle { get { return Opp.OriginCity; } }
        public string OriginSub
        {
            get
            {
                return string.Format(FormatHelpers.PtBr, "{0:N0}/un. ({1}) • {2}",
                    Opp.UnitBuyCost,
                    Opp.BuyMethod == "instant" ? "Instantânea" : "Pedido",
                    FormatHelpers.FormatAge(Opp.BuyAgeMinutes));
            }
        }

        public string TotalCostText { get { return Entry.TotalCost.ToString("N0", FormatHelpers.PtBr); } }

        public string DestBadgeText { get { return Opp.DestMarket == "Black Market" ? "Mercado Negro" : "Mercado Caerleon"; } }
        public Brush DestBadgeBg { get { return Opp.DestMarket == "Black Market" ? UiTheme.BmBadgeBg : UiTheme.CaerBadgeBg; } }
        public Brush DestBadgeFg { get { return Opp.DestMarket == "Black Market" ? UiTheme.BmBadgeFg : UiTheme.GoldBrush; } }

        public string DestSub
        {
            get
            {
                return string.Format(FormatHelpers.PtBr, "{0}: {1:N0} ({2})",
                    Opp.SellMethod == "instant" ? "Venda Imediata" : "Pedido Venda",
                    Opp.RawSellPrice,
                    FormatHelpers.FormatAge(Opp.SellAgeMinutes));
            }
        }

        public string ProfitText { get { return "+" + Entry.TotalNetProfit.ToString("N0", FormatHelpers.PtBr); } }
        public string RoiText { get { return string.Format(FormatHelpers.PtBr, "+{0:0.0}% ROI", Opp.RoiPercent); } }

        public string LiquidityText
        {
            get { return Opp.HistoryChecked ? string.Format(FormatHelpers.PtBr, "{0:0.0}/dia", Opp.AvgDailyVolume) : "Sem hist."; }
        }

        public string LiquiditySub
        {
            get { return Opp.HistoryChecked ? string.Format(FormatHelpers.PtBr, "{0:N0} un. / 7d", Opp.TotalUnits7d) : "—"; }
        }

        public PlanRowViewModel(AllocationEntry entry, IconCache iconCache)
        {
            Entry = entry;
            Icon = iconCache.GetIcon(entry.Opportunity.ItemId, entry.Opportunity.BuyQuality, entry.Opportunity.IconUrl);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string prop)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(prop));
        }
    }

    public class OpportunityRowViewModel
    {
        public OpportunityResult Opp { get; private set; }
        public AsyncItemIcon Icon { get; private set; }

        public string ItemNamePt { get { return Opp.NamePt; } }
        public string SubInfo { get { return string.Format("{0}  •  {1}", Opp.BuyQualityName, Opp.CategoryLabel); } }
        public string SearchNamePt { get { return Opp.SearchNamePt; } }
        public string SearchNameEn { get { return Opp.SearchNameEn; } }

        public string OriginTitle { get { return string.Format(FormatHelpers.PtBr, "{0} • {1:N0}", Opp.OriginCity, Opp.UnitBuyCost); } }
        public string OriginSub { get { return string.Format("{0} • {1}", Opp.BuyMethodLabel, FormatHelpers.FormatAge(Opp.BuyAgeMinutes)); } }

        public string DestBadgeText { get { return Opp.DestMarket == "Black Market" ? "Mercado Negro" : "Caerleon"; } }
        public Brush DestBadgeBg { get { return Opp.DestMarket == "Black Market" ? UiTheme.BmBadgeBg : UiTheme.CaerBadgeBg; } }
        public Brush DestBadgeFg { get { return Opp.DestMarket == "Black Market" ? UiTheme.BmBadgeFg : UiTheme.GoldBrush; } }

        public string DestPriceText { get { return Opp.RawSellPrice.ToString("N0", FormatHelpers.PtBr); } }
        public string DestSub
        {
            get
            {
                return string.Format(FormatHelpers.PtBr, "{0} (Líq: {1:N0}) • {2}",
                    Opp.SellMethod == "instant" ? "Imediata" : "Pedido",
                    Opp.UnitNetRevenue,
                    FormatHelpers.FormatAge(Opp.SellAgeMinutes));
            }
        }

        public string UnitProfitText { get { return "+" + Opp.UnitNetProfit.ToString("N0", FormatHelpers.PtBr); } }
        public string RoiText { get { return string.Format(FormatHelpers.PtBr, "+{0:0.0}%", Opp.RoiPercent); } }
        public string MaxUnitsText { get { return string.Format(FormatHelpers.PtBr, "{0:N0} un.", Opp.MaxAffordableUnits); } }

        public string VolumeMain
        {
            get { return Opp.HistoryChecked ? string.Format(FormatHelpers.PtBr, "{0:0.0}/dia", Opp.AvgDailyVolume) : "N/D"; }
        }

        public string VolumeSub
        {
            get
            {
                if (!Opp.HistoryChecked || Opp.AvgPrice7d <= 0) return "—";
                return string.Format(FormatHelpers.PtBr, "Méd 7d: {0:N0}", Opp.AvgPrice7d);
            }
        }

        public string ConfidenceText { get { return Opp.ConfidenceLabel; } }
        public string WarningTooltip
        {
            get
            {
                return string.IsNullOrEmpty(Opp.WarningReason)
                    ? "Índice de oportunidade: " + Opp.Score.ToString("0.0", FormatHelpers.PtBr)
                    : Opp.WarningReason;
            }
        }

        public Brush ConfidenceBg
        {
            get
            {
                switch (Opp.Confidence)
                {
                    case "high": return UiTheme.HighBadgeBg;
                    case "medium": return UiTheme.MedBadgeBg;
                    case "warning": return UiTheme.WarnBadgeBg;
                    default: return UiTheme.LowBadgeBg;
                }
            }
        }

        public Brush ConfidenceFg
        {
            get
            {
                switch (Opp.Confidence)
                {
                    case "high": return UiTheme.GreenBrush;
                    case "medium": return UiTheme.BlueBrush;
                    case "warning": return UiTheme.WarnBrush;
                    default: return UiTheme.TextMutedBrush;
                }
            }
        }

        public OpportunityRowViewModel(OpportunityResult opp, IconCache iconCache)
        {
            Opp = opp;
            Icon = iconCache.GetIcon(opp.ItemId, opp.BuyQuality, opp.IconUrl);
        }
    }
}
