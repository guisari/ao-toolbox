using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace AOToolbox.Core
{
    public static class UiTheme
    {
        public static readonly SolidColorBrush BgDarkBrush = BrushHex("#0B0F15");
        public static readonly SolidColorBrush BgShellBarBrush = BrushHex("#080B10");
        public static readonly SolidColorBrush BgPanelBrush = BrushHex("#121822");
        public static readonly SolidColorBrush BgCardBrush = BrushHex("#171F2C");
        public static readonly SolidColorBrush BgInputBrush = BrushHex("#0D121B");
        public static readonly SolidColorBrush BorderBrush = BrushHex("#243044");
        public static readonly SolidColorBrush GoldBrush = BrushHex("#F0B429");
        public static readonly SolidColorBrush GoldDarkBrush = BrushHex("#B88412");
        public static readonly SolidColorBrush GreenBrush = BrushHex("#34D399");
        public static readonly SolidColorBrush BlueBrush = BrushHex("#60A5FA");
        public static readonly SolidColorBrush WarnBrush = BrushHex("#FBBF24");
        public static readonly SolidColorBrush RedBrush = BrushHex("#F87171");
        public static readonly SolidColorBrush TextMainBrush = BrushHex("#E6EDF3");
        public static readonly SolidColorBrush TextMutedBrush = BrushHex("#8B9BB4");

        public static readonly SolidColorBrush BmBadgeBg = BrushHex("#38171D");
        public static readonly SolidColorBrush BmBadgeFg = BrushHex("#FCA5A5");
        public static readonly SolidColorBrush CaerBadgeBg = BrushHex("#332811");
        public static readonly SolidColorBrush HighBadgeBg = BrushHex("#113226");
        public static readonly SolidColorBrush MedBadgeBg = BrushHex("#14273E");
        public static readonly SolidColorBrush LowBadgeBg = BrushHex("#1F2837");
        public static readonly SolidColorBrush WarnBadgeBg = BrushHex("#382810");

        public static SolidColorBrush BrushHex(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static ResourceDictionary BuildThemeResources()
        {
            string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

    <SolidColorBrush x:Key='BgDark' Color='#0B0F15'/>
    <SolidColorBrush x:Key='BgPanel' Color='#121822'/>
    <SolidColorBrush x:Key='BgCard' Color='#171F2C'/>
    <SolidColorBrush x:Key='BgInput' Color='#0D121B'/>
    <SolidColorBrush x:Key='BorderCol' Color='#243044'/>
    <SolidColorBrush x:Key='GoldCol' Color='#F0B429'/>
    <SolidColorBrush x:Key='TextMain' Color='#E6EDF3'/>
    <SolidColorBrush x:Key='TextMuted' Color='#8B9BB4'/>

    <!-- Slim Modern Dark ScrollBar -->
    <Style x:Key='ScrollThumbStyle' TargetType='{x:Type Thumb}'>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type Thumb}'>
                    <Border x:Name='ThumbBd' Background='#2A374E' CornerRadius='4' Margin='1'/>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='ThumbBd' Property='Background' Value='#435678'/>
                        </Trigger>
                        <Trigger Property='IsDragging' Value='True'>
                            <Setter TargetName='ThumbBd' Property='Background' Value='#F0B429'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType='{x:Type ScrollBar}'>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='Width' Value='8'/>
        <Setter Property='MinWidth' Value='8'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type ScrollBar}'>
                    <Grid Background='Transparent'>
                        <Track x:Name='PART_Track' IsDirectionReversed='true'>
                            <Track.Thumb>
                                <Thumb Style='{StaticResource ScrollThumbStyle}'/>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Style.Triggers>
            <Trigger Property='Orientation' Value='Horizontal'>
                <Setter Property='Width' Value='Auto'/>
                <Setter Property='Height' Value='8'/>
                <Setter Property='MinHeight' Value='8'/>
                <Setter Property='Template'>
                    <Setter.Value>
                        <ControlTemplate TargetType='{x:Type ScrollBar}'>
                            <Grid Background='Transparent'>
                                <Track x:Name='PART_Track' IsDirectionReversed='False'>
                                    <Track.Thumb>
                                        <Thumb Style='{StaticResource ScrollThumbStyle}'/>
                                    </Track.Thumb>
                                </Track>
                            </Grid>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Trigger>
        </Style.Triggers>
    </Style>

    <!-- Clean TextBox -->
    <Style TargetType='{x:Type TextBox}'>
        <Setter Property='Background' Value='{StaticResource BgInput}'/>
        <Setter Property='Foreground' Value='{StaticResource TextMain}'/>
        <Setter Property='CaretBrush' Value='{StaticResource GoldCol}'/>
        <Setter Property='BorderBrush' Value='{StaticResource BorderCol}'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='Padding' Value='9,6'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type TextBox}'>
                    <Border x:Name='Bd' Background='{TemplateBinding Background}'
                            BorderBrush='{TemplateBinding BorderBrush}'
                            BorderThickness='{TemplateBinding BorderThickness}'
                            CornerRadius='6'>
                        <ScrollViewer x:Name='PART_ContentHost' Margin='0' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsKeyboardFocused' Value='True'>
                            <Setter TargetName='Bd' Property='BorderBrush' Value='{StaticResource GoldCol}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Clean CheckBox -->
    <Style TargetType='{x:Type CheckBox}'>
        <Setter Property='Foreground' Value='{StaticResource TextMain}'/>
        <Setter Property='FontSize' Value='12'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='VerticalContentAlignment' Value='Center'/>
    </Style>

    <!-- Clean Dark Expander -->
    <Style TargetType='{x:Type Expander}'>
        <Setter Property='Foreground' Value='{StaticResource TextMain}'/>
        <Setter Property='Background' Value='{StaticResource BgCard}'/>
        <Setter Property='BorderBrush' Value='{StaticResource BorderCol}'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type Expander}'>
                    <Border Background='{TemplateBinding Background}'
                            BorderBrush='{TemplateBinding BorderBrush}'
                            BorderThickness='{TemplateBinding BorderThickness}'
                            CornerRadius='8'>
                        <StackPanel>
                            <ToggleButton x:Name='ExpanderHeader'
                                          IsChecked='{Binding IsExpanded, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                                          Cursor='Hand'>
                                <ToggleButton.Template>
                                    <ControlTemplate TargetType='{x:Type ToggleButton}'>
                                        <Border x:Name='HdrBd' Background='Transparent' Padding='12,9'>
                                            <Grid>
                                                <Grid.ColumnDefinitions>
                                                    <ColumnDefinition Width='*'/>
                                                    <ColumnDefinition Width='Auto'/>
                                                </Grid.ColumnDefinitions>
                                                <ContentPresenter ContentSource='Content' VerticalAlignment='Center'/>
                                                <TextBlock x:Name='Arrow' Grid.Column='1' Text='▾' FontSize='12' Foreground='#8B9BB4' VerticalAlignment='Center'/>
                                            </Grid>
                                        </Border>
                                        <ControlTemplate.Triggers>
                                            <Trigger Property='IsChecked' Value='True'>
                                                <Setter TargetName='Arrow' Property='Text' Value='▴'/>
                                                <Setter TargetName='Arrow' Property='Foreground' Value='#F0B429'/>
                                            </Trigger>
                                            <Trigger Property='IsMouseOver' Value='True'>
                                                <Setter TargetName='HdrBd' Property='Background' Value='#1D2738'/>
                                            </Trigger>
                                        </ControlTemplate.Triggers>
                                    </ControlTemplate>
                                </ToggleButton.Template>
                                <ContentPresenter ContentSource='Header'/>
                            </ToggleButton>
                            <Border x:Name='ExpandSite' Visibility='Collapsed' BorderBrush='#243044' BorderThickness='0,1,0,0' Padding='12,10,12,11'>
                                <ContentPresenter/>
                            </Border>
                        </StackPanel>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsExpanded' Value='True'>
                            <Setter TargetName='ExpandSite' Property='Visibility' Value='Visible'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- ComboBox & Items -->
    <Style TargetType='{x:Type ComboBoxItem}'>
        <Setter Property='Background' Value='#121824'/>
        <Setter Property='Foreground' Value='{StaticResource TextMain}'/>
        <Setter Property='Padding' Value='10,7'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type ComboBoxItem}'>
                    <Border x:Name='Bd' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsHighlighted' Value='True'>
                            <Setter TargetName='Bd' Property='Background' Value='#222E44'/>
                        </Trigger>
                        <Trigger Property='IsSelected' Value='True'>
                            <Setter TargetName='Bd' Property='Background' Value='#293752'/>
                            <Setter Property='Foreground' Value='{StaticResource GoldCol}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType='{x:Type ComboBox}'>
        <Setter Property='Foreground' Value='{StaticResource TextMain}'/>
        <Setter Property='Background' Value='{StaticResource BgInput}'/>
        <Setter Property='BorderBrush' Value='{StaticResource BorderCol}'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='Padding' Value='10,6'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type ComboBox}'>
                    <Grid>
                        <ToggleButton x:Name='ToggleButton'
                                      Focusable='False'
                                      IsChecked='{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                                      ClickMode='Press'>
                            <ToggleButton.Template>
                                <ControlTemplate TargetType='{x:Type ToggleButton}'>
                                    <Border x:Name='Border' Background='#0D121B' BorderBrush='#243044' BorderThickness='1' CornerRadius='6'>
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='26'/>
                                            </Grid.ColumnDefinitions>
                                            <Path Grid.Column='1' HorizontalAlignment='Center' VerticalAlignment='Center'
                                                  Data='M 0 0 L 4 4 L 8 0 Z' Fill='#8B9BB4'/>
                                        </Grid>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='Border' Property='BorderBrush' Value='#F0B429'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </ToggleButton.Template>
                        </ToggleButton>
                        <ContentPresenter x:Name='ContentSite'
                                          IsHitTestVisible='False'
                                          Content='{TemplateBinding SelectionBoxItem}'
                                          ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                                          ContentStringFormat='{TemplateBinding SelectionBoxItemStringFormat}'
                                          Margin='10,6,28,6'
                                          VerticalAlignment='Center'
                                          HorizontalAlignment='Left'/>
                        <Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
                               AllowsTransparency='True' Focusable='False' PopupAnimation='Slide'>
                            <Border x:Name='DropDownBorder' Background='#121824' BorderBrush='#F0B429' BorderThickness='1'
                                    CornerRadius='6' Margin='0,2,0,0'
                                    MinWidth='{TemplateBinding ActualWidth}' MaxHeight='300'>
                                <ScrollViewer SnapsToDevicePixels='True'>
                                    <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                                </ScrollViewer>
                            </Border>
                        </Popup>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Buttons -->
    <Style x:Key='PrimaryButton' TargetType='{x:Type Button}'>
        <Setter Property='Background' Value='#F0B429'/>
        <Setter Property='Foreground' Value='#0B0F15'/>
        <Setter Property='FontWeight' Value='Bold'/>
        <Setter Property='FontSize' Value='13'/>
        <Setter Property='Padding' Value='14,9'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type Button}'>
                    <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bd' Property='Background' Value='#F7C648'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Bd' Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='SecondaryButton' TargetType='{x:Type Button}'>
        <Setter Property='Background' Value='#1A2333'/>
        <Setter Property='Foreground' Value='#E6EDF3'/>
        <Setter Property='BorderBrush' Value='#2D3C56'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='FontSize' Value='12'/>
        <Setter Property='Padding' Value='11,6'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type Button}'>
                    <Border x:Name='Bd' Background='{TemplateBinding Background}'
                            BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1'
                            CornerRadius='6' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bd' Property='BorderBrush' Value='#F0B429'/>
                            <Setter Property='Foreground' Value='#F0B429'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Bd' Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='MiniButton' TargetType='{x:Type Button}'>
        <Setter Property='Background' Value='#1B2435'/>
        <Setter Property='Foreground' Value='#B6C4D9'/>
        <Setter Property='BorderBrush' Value='#2E3E59'/>
        <Setter Property='FontSize' Value='11'/>
        <Setter Property='Padding' Value='7,2'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type Button}'>
                    <Border x:Name='Bd' Background='{TemplateBinding Background}'
                            BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1'
                            CornerRadius='4' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bd' Property='BorderBrush' Value='#F0B429'/>
                            <Setter Property='Foreground' Value='#F0B429'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Clean Sub-TabControl -->
    <Style TargetType='{x:Type TabControl}'>
        <Setter Property='Background' Value='#121822'/>
        <Setter Property='BorderBrush' Value='#243044'/>
        <Setter Property='BorderThickness' Value='1'/>
    </Style>

    <Style TargetType='{x:Type TabItem}'>
        <Setter Property='Foreground' Value='#8B9BB4'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type TabItem}'>
                    <Border x:Name='Bd' Background='Transparent' BorderBrush='Transparent' BorderThickness='0,0,0,2'
                            Padding='14,8' Margin='0,0,8,0'>
                        <ContentPresenter ContentSource='Header'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsSelected' Value='True'>
                            <Setter TargetName='Bd' Property='BorderBrush' Value='#F0B429'/>
                            <Setter Property='Foreground' Value='#F0B429'/>
                        </Trigger>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter Property='Foreground' Value='#E6EDF3'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Clean Sortable DataGrid -->
    <Style TargetType='{x:Type DataGrid}'>
        <Setter Property='Background' Value='#0F141D'/>
        <Setter Property='Foreground' Value='#E6EDF3'/>
        <Setter Property='BorderBrush' Value='#243044'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='RowBackground' Value='#121822'/>
        <Setter Property='AlternatingRowBackground' Value='#151C28'/>
        <Setter Property='HorizontalGridLinesBrush' Value='#1D2738'/>
        <Setter Property='VerticalGridLinesBrush' Value='Transparent'/>
        <Setter Property='GridLinesVisibility' Value='Horizontal'/>
        <Setter Property='HeadersVisibility' Value='Column'/>
        <Setter Property='SelectionMode' Value='Single'/>
        <Setter Property='CanUserAddRows' Value='False'/>
        <Setter Property='CanUserDeleteRows' Value='False'/>
        <Setter Property='CanUserSortColumns' Value='True'/>
        <Setter Property='AutoGenerateColumns' Value='False'/>
        <Setter Property='RowHeaderWidth' Value='0'/>
    </Style>

    <!-- Sortable & Filterable Column Header with A-Z / Z-A & Value Filter Menu -->
    <Style TargetType='{x:Type DataGridColumnHeader}'>
        <Setter Property='Background' Value='#0C1018'/>
        <Setter Property='Foreground' Value='#94A3B8'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='FontSize' Value='11'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='ToolTip' Value='Clique para abrir opções da coluna: Ordenar A→Z, Ordenar Z→A ou Filtrar por Texto/Valores'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type DataGridColumnHeader}'>
                    <Border x:Name='HdrBd' Background='{TemplateBinding Background}'
                            BorderBrush='#243044' BorderThickness='0,0,1,1' Padding='10,9'>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>
                            <ContentPresenter VerticalAlignment='Center'/>
                            <TextBlock x:Name='SortIcon' Grid.Column='1' Text='▾' FontSize='10.5'
                                       Foreground='#64748B' Margin='6,0,0,0' VerticalAlignment='Center' Opacity='0.8'/>
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='HdrBd' Property='Background' Value='#172030'/>
                            <Setter Property='Foreground' Value='#E6EDF3'/>
                            <Setter TargetName='SortIcon' Property='Opacity' Value='1.0'/>
                            <Setter TargetName='SortIcon' Property='Foreground' Value='#F0B429'/>
                        </Trigger>
                        <Trigger Property='SortDirection' Value='Ascending'>
                            <Setter TargetName='HdrBd' Property='Background' Value='#182234'/>
                            <Setter Property='Foreground' Value='#F0B429'/>
                            <Setter TargetName='SortIcon' Property='Text' Value='▲ ▾'/>
                            <Setter TargetName='SortIcon' Property='Opacity' Value='1.0'/>
                            <Setter TargetName='SortIcon' Property='Foreground' Value='#F0B429'/>
                        </Trigger>
                        <Trigger Property='SortDirection' Value='Descending'>
                            <Setter TargetName='HdrBd' Property='Background' Value='#182234'/>
                            <Setter Property='Foreground' Value='#F0B429'/>
                            <Setter TargetName='SortIcon' Property='Text' Value='▼ ▾'/>
                            <Setter TargetName='SortIcon' Property='Opacity' Value='1.0'/>
                            <Setter TargetName='SortIcon' Property='Foreground' Value='#F0B429'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType='{x:Type DataGridRow}'>
        <Setter Property='Foreground' Value='#E6EDF3'/>
        <Style.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
                <Setter Property='Background' Value='#1B2537'/>
            </Trigger>
            <Trigger Property='IsSelected' Value='True'>
                <Setter Property='Background' Value='#223047'/>
            </Trigger>
        </Style.Triggers>
    </Style>

    <Style TargetType='{x:Type DataGridCell}'>
        <Setter Property='BorderThickness' Value='0'/>
        <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
        <Setter Property='Padding' Value='8,6'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type DataGridCell}'>
                    <Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter VerticalAlignment='Center'/>
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Style.Triggers>
            <Trigger Property='IsSelected' Value='True'>
                <Setter Property='Background' Value='Transparent'/>
                <Setter Property='Foreground' Value='#E6EDF3'/>
            </Trigger>
        </Style.Triggers>
    </Style>
</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        public static ImageSource CreateAppIcon()
        {
            DrawingGroup group = new DrawingGroup();

            GeometryDrawing bg = new GeometryDrawing(
                BrushHex("#172030"),
                new Pen(GoldBrush, 3.0),
                new RectangleGeometry(new Rect(2, 2, 60, 60), 14, 14));
            group.Children.Add(bg);

            GeometryDrawing shield = new GeometryDrawing(
                BrushHex("#8B1E24"),
                new Pen(GoldBrush, 2.0),
                new EllipseGeometry(new Point(32, 32), 20, 20));
            group.Children.Add(shield);

            GeometryDrawing innerCoin = new GeometryDrawing(
                GoldBrush,
                null,
                new EllipseGeometry(new Point(32, 32), 9, 9));
            group.Children.Add(innerCoin);

            DrawingImage img = new DrawingImage(group);
            img.Freeze();
            return img;
        }
    }
}
