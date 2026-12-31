using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Reflection;
using static Study.UI;
namespace Study
{
    internal static partial class UI
    {
        static BitmapSource ReadArt(string name)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                var art = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                art.Freeze();
                return art;
            }
        }
        static readonly Lazy<BitmapSource> sky = new Lazy<BitmapSource>(() => ReadArt("hero"));
        static readonly Lazy<BitmapSource> icons = new Lazy<BitmapSource>(() => ReadArt("strip"));
        public static Image Art(int part, double width)
        {
            var a = icons.Value;
            int w = a.PixelWidth / 3;
            var im = new Image { Source = new CroppedBitmap(a, new Int32Rect(w * part, 0, w, a.PixelHeight)), Width = width, Height = width, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            return im;
        }
        public static FrameworkElement Banner(FrameworkElement child, double height)
        {
            var layer = new LinearGradientBrush();
            layer.StartPoint = new Point(0, 0);
            layer.EndPoint = new Point(1, 0);
            layer.GradientStops.Add(new GradientStop(Color.FromArgb(232, 229, 248, 229), 0));
            layer.GradientStops.Add(new GradientStop(Color.FromArgb(166, 229, 248, 229), .32));
            layer.GradientStops.Add(new GradientStop(Color.FromArgb(0, 229, 248, 229), .58));
            child.VerticalAlignment = VerticalAlignment.Center;
            var wash = Panel(Gap(child, 31, 0, 0, 0), pale, 0, 18, false);
            wash.Background = layer;
            var border = Panel(wash, pale, 0, 18, false);
            border.Height = height;
            border.Background = new ImageBrush(sky.Value) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Right, AlignmentY = AlignmentY.Center };
            border.SizeChanged += (o, e) =>
            {
                var width = border.ActualWidth;
                layer.GradientStops[1].Offset = width < 735 ? .44 : .32;
                layer.GradientStops[2].Offset = width < 735 ? .64 : .58;
            };
            RenderOptions.SetBitmapScalingMode(border, BitmapScalingMode.HighQuality);
            return border;
        }
        public static Border Emblem()
        {
            var canvas = new Canvas { Height = 28, Width = 28 };
            void PathShape(string d, string color)
            {
                canvas.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(d), Fill = C(color) });
            }
            PathShape("M1,22 L11,4 L16,13 L20,8 L28,22 L22,22 L20,18 L16,24 L11,14 L7,22 Z", "#E5FFE9");
            canvas.Children.Add(Gap(new System.Windows.Shapes.Ellipse { Fill = C("#FFBB58"), Width = 6, Height = 6 }, 18, 1));
            return Panel(canvas, accent, 7, 13, false);
        }
        public static Border Empty(int i, string title, string detail, Button action)
        {
            var text = Stack(T(title, 18, ink, true, 7), T(detail, 14, muted, false, 14), Row(action));
            text.VerticalAlignment = VerticalAlignment.Center;
            return Panel(Split(Art(i, 114), text, 140, 0, 25), white, 35, 16);
        }
        static readonly ControlTemplate checkboxTemplate = (ControlTemplate)XamlReader.Parse(@"<ControlTemplate TargetType='CheckBox' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><DockPanel Background='Transparent'>
 <Border x:Name='square' BorderBrush='#96AFA3' BorderThickness='1' CornerRadius='4' Width='17' Height='17' Background='White' VerticalAlignment='Center'><Path Data='M0,4 L4,8 L10,0' Stroke='White' StrokeThickness='2' HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
 <ContentPresenter Margin='7,0,0,0' VerticalAlignment='Center'/></DockPanel><ControlTemplate.Triggers>
 <Trigger Property='IsChecked' Value='True'><Setter TargetName='square' Property='BorderBrush' Value='#116952'/><Setter TargetName='square' Property='Background' Value='#116952'/></Trigger><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='square' Property='BorderBrush' Value='#13AB7B'/></Trigger>
 <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='square' Property='BorderBrush' Value='#EA791D'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
        static readonly ControlTemplate comboTemplate = (ControlTemplate)XamlReader.Parse(@"<ControlTemplate TargetType='ComboBox' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Grid><ToggleButton Focusable='False' x:Name='switcher' IsChecked='{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}' ClickMode='Press'>
 <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='#F4F8F5' BorderBrush='#DFE9E3' BorderThickness='1' CornerRadius='9' x:Name='rim'><Path Data='M 0,0 L 5,5 L 10,0' Stroke='#376753' StrokeThickness='1.6' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,13,0'/></Border>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='rim' Property='BorderBrush' Value='#21967C'/></Trigger></ControlTemplate.Triggers></ControlTemplate></ToggleButton.Template></ToggleButton>
 <ContentPresenter Margin='13,0,34,0' Content='{TemplateBinding SelectionBoxItem}' VerticalAlignment='Center' IsHitTestVisible='False'/>
 <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False'>
 <Border MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' Background='White' BorderBrush='#C7DDD4' BorderThickness='1' CornerRadius='9' Padding='5' Margin='0,2,0,0'><ScrollViewer MaxHeight='284' VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer></Border></Popup></Grid><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='switcher' Property='Opacity' Value='0.67'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.6'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
    }
}
