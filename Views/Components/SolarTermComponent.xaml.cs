using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using HolidayCountdown.Models;
using HolidayCountdown.Services;

namespace HolidayCountdown.Views.Components;

[ComponentInfo(
    "C3D4E5F6-A7B8-9012-CDEF-345678901234",
    "24节气",
    "\uEA7E",
    "显示当前24节气倒计时"
)]
public class SolarTermComponent : ComponentBase
{
    private DispatcherTimer _timer = null!;
    private StackPanel _panel = null!;
    private HolidayService? _svc;

    public SolarTermComponent()
    {
        _panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        Content = _panel;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) };
        _timer.Tick += (s, e) => Update();
        _timer.Start();
        Dispatcher.UIThread.Post(() =>
        {
            _svc = new HolidayService();
            HolidayService.SettingsChanged += OnSettingsChanged;
            // 先用内置日期表立即显示，再后台联网校准交节日期，完成后重绘
            Update();
            _ = SolarTermData.TryRefreshAsync().ContinueWith(_ => Dispatcher.UIThread.Post(Update));
        });
    }

    void OnSettingsChanged()
    {
        _svc?.LoadSettings();
        Dispatcher.UIThread.Post(Update);
    }

    void Update()
    {
        if (_svc == null) { _panel.Children.Clear(); return; }
        try
        {
            var now = DateTime.Now;
            // 内置 2025-2030 真实日期表（SolarTermData），超出表覆盖年份时按模板估算，
            // 保证跨年后也不会取到过去日期导致天数为负
            var next = SolarTermData.GetNextWithEstimate();
            if (next == null) { _panel.Children.Clear(); return; }

            var days = (next.Date.Date - now.Date).Days;
            var color = _svc.GetTermColor(next.Name);

            _panel.Children.Clear();

            var showProgress = _svc.Settings.SolarTermShowProgressRing;

            if (showProgress && days <= 15 && days >= 0)
            {
                // 进度环：以上一个节气为区间起点
                var prev = SolarTermData.GetPrev();
                var totalDays = prev == null ? 15 : Math.Max(1, (next.Date.Date - prev.Date.Date).Days);
                var progress = 1.0 - (double)days / totalDays;
                _panel.Children.Add(CreateArcRing(days, progress, color));
            }

            // 节气叶子图标
            _panel.Children.Add(new TextBlock { Text = "🌿", FontSize = 13, VerticalAlignment = VerticalAlignment.Center });

            var nameBlock = new TextBlock
            {
                Text = next.Name,
                Foreground = new SolidColorBrush(color),
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _panel.Children.Add(nameBlock);

            var daysBlock = new TextBlock
            {
                Text = days == 0 ? "今天" : $"还有{days}天",
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.8,
            };
            daysBlock.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));
            _panel.Children.Add(daysBlock);

            if (days == 0)
                _panel.Children.Add(new TextBlock { Text = "✨", FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        }
        catch { _panel.Children.Clear(); }
    }

    Control CreateArcRing(int days, double progress, Color color)
    {
        var container = new Border
        {
            Width = 32,
            Height = 32,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = Brushes.Transparent
        };

        var inner = new Grid { Width = 28, Height = 28, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        inner.Children.Add(new Arc { Width = 28, Height = 28, StartAngle = -90, SweepAngle = 360, Stroke = new SolidColorBrush(Color.Parse("#20FFFFFF")), StrokeThickness = 2.5, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        inner.Children.Add(new Arc { Width = 28, Height = 28, StartAngle = -90, SweepAngle = progress * 360, Stroke = new SolidColorBrush(color), StrokeThickness = 2.5, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        inner.Children.Add(new TextBlock { Text = days.ToString(), FontSize = 9, FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(color), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        container.Child = inner;
        return container;
    }
}
