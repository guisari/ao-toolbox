using System;
using System.Windows;

namespace AOToolbox.Core
{
    public static class AppVersion
    {
        public const string Name = "AO Toolbox";
        public const string Version = "1.2.0";
        public const string FullTitle = "AO Toolbox v1.2.0 — Albion Online (Americas)";
        public const string LicenseName = "MIT License (Open Source)";
        public const string DefaultServerLabel = "Americas (West - west.albion-online-data.com)";
    }

    public interface IToolboxModule
    {
        string Id { get; }
        string Title { get; }
        string IconGlyph { get; }
        string Subtitle { get; }
        string Version { get; }
        FrameworkElement CreateView(AppServices services);
        void RefreshModuleData(bool forceLive);
        void FocusSearchBox();
        void OnClosing();
    }
}
