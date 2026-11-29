using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace AOToolbox.Core
{
    public static class UiTheme
    {
        public static readonly SolidColorBrush BgDarkBrush = BrushHex("#0D1117");
        public static readonly SolidColorBrush BgShellBarBrush = BrushHex("#090C11");
        public static readonly SolidColorBrush BgPanelBrush = BrushHex("#151B25");
        public static readonly SolidColorBrush BgCardBrush = BrushHex("#1B2331");
        public static readonly SolidColorBrush BgInputBrush = BrushHex("#0F141D");
        public static readonly SolidColorBrush BorderBrush = BrushHex("#2B364B");
        public static readonly SolidColorBrush GoldBrush = BrushHex("#F0B429");
        public static readonly SolidColorBrush GoldDarkBrush = BrushHex("#C98F12");
        public static readonly SolidColorBrush GreenBrush = BrushHex("#34D399");
        public static readonly SolidColorBrush BlueBrush = BrushHex("#60A5FA");
        public static readonly SolidColorBrush WarnBrush = BrushHex("#FBBF24");
        public static readonly SolidColorBrush RedBrush = BrushHex("#F87171");
        public static readonly SolidColorBrush TextMainBrush = BrushHex("#E6EDF3");
        public static readonly SolidColorBrush TextMutedBrush = BrushHex("#94A3B8");

        public static readonly SolidColorBrush BmBadgeBg = BrushHex("#3B181E");
        public static readonly SolidColorBrush BmBadgeFg = BrushHex("#FCA5A5");
        public static readonly SolidColorBrush CaerBadgeBg = BrushHex("#362B12");
        public static readonly SolidColorBrush HighBadgeBg = BrushHex("#123528");
        public static readonly SolidColorBrush MedBadgeBg = BrushHex("#152942");
        public static readonly SolidColorBrush LowBadgeBg = BrushHex("#222B3A");
        public static readonly SolidColorBrush WarnBadgeBg = BrushHex("#3B2A10");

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

    <SolidColorBrush x:Key='BgDark' Color='#0D1117'/>
    <SolidColorBrush x:Key='BgPanel' Color='#151B25'/>
    <SolidColorBrush x:Key='BgCard' Color='#1B2331'/>
    <SolidColorBrush x:Key='BgInput' Color='#0F141D'/>
    <SolidColorBrush x:Key='BorderCol' Color='#2B364B'/>
    <SolidColorBrush x:Key='GoldCol' Color='#F0B429'/>
    <SolidColorBrush x:Key='TextMain' Color='#E6EDF3'/>
    <SolidColorBrush x:Key='TextMuted' Color='#94A3B8'/>

    <Style TargetType='{x:Type TextBox}'>
        <Setter Property='Background' Value='{StaticResource BgInput}'/>
        <Setter Property='Foreground' Value='{StaticResource TextMain}'/>
        <Setter Property='CaretBrush' Value='{StaticResource GoldCol}'/>
        <Setter Property='BorderBrush' Value='{StaticResource BorderCol}'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='Padding' Value='8,6'/>
        <Setter Property='FontSize' Value='13'/>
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

    <Style TargetType='{x:Type CheckBox}'>
        <Setter Property='Foreground' Value='{StaticResource TextMain}'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='VerticalContentAlignment' Value='Center'/>
    </Style>

    <Style TargetType='{x:Type ComboBoxItem}'>
        <Setter Property='Background' Value='#131924'/>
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
                            <Setter TargetName='Bd' Property='Background' Value='#263349'/>
                        </Trigger>
                        <Trigger Property='IsSelected' Value='True'>
                            <Setter TargetName='Bd' Property='Background' Value='#2E3C56'/>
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
                                    <Border x:Name='Border' Background='#0F141D' BorderBrush='#2B364B' BorderThickness='1' CornerRadius='6'>
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='26'/>
                                            </Grid.ColumnDefinitions>
                                            <Path Grid.Column='1' HorizontalAlignment='Center' VerticalAlignment='Center'
                                                  Data='M 0 0 L 4 4 L 8 0 Z' Fill='#94A3B8'/>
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
                            <Border x:Name='DropDownBorder' Background='#131924' BorderBrush='#F0B429' BorderThickness='1'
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

    <Style x:Key='PrimaryButton' TargetType='{x:Type Button}'>
        <Setter Property='Background' Value='#F0B429'/>
        <Setter Property='Foreground' Value='#0E1218'/>
        <Setter Property='FontWeight' Value='Bold'/>
        <Setter Property='FontSize' Value='13.5'/>
        <Setter Property='Padding' Value='14,10'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type Button}'>
                    <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='7' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bd' Property='Background' Value='#F7C648'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Bd' Property='Opacity' Value='0.5'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='SecondaryButton' TargetType='{x:Type Button}'>
        <Setter Property='Background' Value='#212B3D'/>
        <Setter Property='Foreground' Value='#E6EDF3'/>
        <Setter Property='BorderBrush' Value='#33425B'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='FontSize' Value='12'/>
        <Setter Property='Padding' Value='10,6'/>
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
                            <Setter TargetName='Bd' Property='Opacity' Value='0.5'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='MiniButton' TargetType='{x:Type Button}'>
        <Setter Property='Background' Value='#202A3C'/>
        <Setter Property='Foreground' Value='#CBD5E1'/>
        <Setter Property='BorderBrush' Value='#354663'/>
        <Setter Property='FontSize' Value='11'/>
        <Setter Property='Padding' Value='6,2'/>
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

    <Style TargetType='{x:Type TabControl}'>
        <Setter Property='Background' Value='#151B25'/>
        <Setter Property='BorderBrush' Value='#2B364B'/>
        <Setter Property='BorderThickness' Value='1'/>
    </Style>

    <Style TargetType='{x:Type TabItem}'>
        <Setter Property='Foreground' Value='#94A3B8'/>
        <Setter Property='FontSize' Value='13'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='{x:Type TabItem}'>
                    <Border x:Name='Bd' Background='#131822' BorderBrush='#2B364B' BorderThickness='1,1,1,0'
                            CornerRadius='7,7,0,0' Padding='14,8' Margin='0,0,6,0'>
                        <ContentPresenter ContentSource='Header'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsSelected' Value='True'>
                            <Setter TargetName='Bd' Property='Background' Value='#242E42'/>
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

    <Style TargetType='{x:Type DataGrid}'>
        <Setter Property='Background' Value='#121721'/>
        <Setter Property='Foreground' Value='#E6EDF3'/>
        <Setter Property='BorderBrush' Value='#2B364B'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='RowBackground' Value='#151B25'/>
        <Setter Property='AlternatingRowBackground' Value='#18202D'/>
        <Setter Property='HorizontalGridLinesBrush' Value='#232D3F'/>
        <Setter Property='VerticalGridLinesBrush' Value='Transparent'/>
        <Setter Property='GridLinesVisibility' Value='Horizontal'/>
        <Setter Property='HeadersVisibility' Value='Column'/>
        <Setter Property='SelectionMode' Value='Single'/>
        <Setter Property='CanUserAddRows' Value='False'/>
        <Setter Property='CanUserDeleteRows' Value='False'/>
        <Setter Property='AutoGenerateColumns' Value='False'/>
        <Setter Property='RowHeaderWidth' Value='0'/>
    </Style>

    <Style TargetType='{x:Type DataGridColumnHeader}'>
        <Setter Property='Background' Value='#0F141D'/>
        <Setter Property='Foreground' Value='#94A3B8'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='FontSize' Value='11.5'/>
        <Setter Property='Padding' Value='10,9'/>
        <Setter Property='BorderBrush' Value='#2B364B'/>
        <Setter Property='BorderThickness' Value='0,0,0,1'/>
    </Style>

    <Style TargetType='{x:Type DataGridRow}'>
        <Setter Property='Foreground' Value='#E6EDF3'/>
        <Style.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
                <Setter Property='Background' Value='#202A3C'/>
            </Trigger>
            <Trigger Property='IsSelected' Value='True'>
                <Setter Property='Background' Value='#263349'/>
            </Trigger>
        </Style.Triggers>
    </Style>

    <Style TargetType='{x:Type DataGridCell}'>
        <Setter Property='BorderThickness' Value='0'/>
        <Setter Property='Padding' Value='6,4'/>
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
