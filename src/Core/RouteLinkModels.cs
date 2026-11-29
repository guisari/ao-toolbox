using System;
using System.Collections.Generic;

namespace AOToolbox.Core
{
    public class RoutePlanRequest
    {
        public string OriginCity { get; set; }
        public List<string> Waypoints { get; set; }
        public string DestinationCity { get; set; }
        public string PreferredStrategy { get; set; }
        public long CargoValueSilver { get; set; }
        public long ExpectedProfitSilver { get; set; }
        public int CargoUnits { get; set; }
        public int DistinctItems { get; set; }
        public string SourceModuleId { get; set; }
        public string SourceTitle { get; set; }

        public RoutePlanRequest()
        {
            OriginCity = "Martlock";
            Waypoints = new List<string>();
            DestinationCity = "Caerleon";
            PreferredStrategy = "underway";
            SourceModuleId = "";
            SourceTitle = "";
        }
    }

    public interface IRoutePlannerModule : IToolboxModule
    {
        void OpenRoute(RoutePlanRequest request);
    }
}
