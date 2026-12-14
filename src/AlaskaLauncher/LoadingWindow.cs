using System.Windows.Media.Animation;
using Shape = System.Windows.Shapes.Path;

namespace AlaskaLauncher;

internal sealed class LoadingWindow : Window
{
    internal LoadingWindow(bool startup)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        ShowActivated = startup;
        Width = startup ? 316 : 232;
        Height = startup ? 184 : 128;
        var panel = new Grid();
        Content = panel;
        if (startup)
        {
            panel.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(14,17,28)),
                CornerRadius = new(19), BorderThickness = new(1), BorderBrush = new SolidColorBrush(Color.FromRgb(48,55,78)) });
            panel.Children.Add(new ProgressBar { Height = 3, Margin = new(42,0,42,26), IsIndeterminate = true,
                VerticalAlignment = VerticalAlignment.Bottom, BorderThickness = new(0),
                Background = new SolidColorBrush(Color.FromRgb(37,44,65)), Foreground = Brushes.DeepSkyBlue });
        }
        // Separate vector layers keep the letters still while the blue arc draws across them.
        var mark = new Canvas { Width = 512, Height = 216 };
        mark.Children.Add(new Shape {
            Data = Geometry.Parse("M8,207 L191,23 Q204,10 228,10 H289 Q322,10 308,46 L253,207 H196 L210,162 H134 L105,195 Q95,207 78,207 Z M155,142 L211,142 L235,57 Z M266,207 L338,10 H411 L345,159 H486 L465,193 Q457,207 439,207 Z"),
            Fill = new LinearGradientBrush(Colors.White, Color.FromRgb(210,220,251), 75)
        });
        var reveal = new RectangleGeometry(new Rect(0,0,0,216));
        var stroke = new Shape {
            Data = Geometry.Parse("M7,208 C114,89 396,81 512,127 C368,98 131,124 7,208 Z"),
            Fill = new LinearGradientBrush(new GradientStopCollection {
                new(Colors.Cyan,0), new(Color.FromRgb(36,84,255),.48), new(Color.FromRgb(125,20,255),1) },0),
            Clip = reveal
        };
        mark.Children.Add(stroke);
        var scale = new ScaleTransform();
        var logo = new Viewbox { Child = mark, Width = startup ? 180 : 208,
            Margin = new(0,0,0,startup ? 16 : 0), RenderTransform = scale, RenderTransformOrigin = new(.5,.5) };
        panel.Children.Add(logo);
        Loaded += (_,_) =>
        {
            var pop = new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(440)) {
                EasingFunction = new BackEase { Amplitude = .45, EasingMode = EasingMode.EaseOut } };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,pop);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,pop);
            logo.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(250)));
            var sweep = new RectAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(260),
                Duration = TimeSpan.FromMilliseconds(2400), RepeatBehavior = RepeatBehavior.Forever };
            sweep.KeyFrames.Add(new DiscreteRectKeyFrame(new Rect(0,0,0,216),TimeSpan.Zero));
            sweep.KeyFrames.Add(new EasingRectKeyFrame(new Rect(0,0,512,216),TimeSpan.FromMilliseconds(900),
                new CubicEase { EasingMode = EasingMode.EaseInOut }));
            reveal.BeginAnimation(RectangleGeometry.RectProperty,sweep);
        };
    }
}
