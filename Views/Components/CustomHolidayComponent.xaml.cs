using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using HolidayCountdown.Models;
using HolidayCountdown.Models.ComponentSettings;
using HolidayCountdown.Services;

namespace HolidayCountdown.Views.Components;

[ComponentInfo(
    "E5F6A7B8-C9D0-1234-EF01-123456789014",
    "自定义节日倒计时",
    "\uE8BD",
    "只显示你添加的自定义节日倒计时"
)]
public class CustomHolidayComponent : ComponentBase<CustomHolidaySettings>
{
    private DispatcherTimer _timer = null!;
    private StackPanel _main = null!;
    private HolidayService? _svc;

    public CustomHolidayComponent()
    {
        _main = new StackPanel { Orientation = Orientation.Vertical, Spacing = 3, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        Content = _main;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) }; _timer.Tick += (s, e) => Update(); _timer.Start();
        Dispatcher.UIThread.Post(() => { _svc = new HolidayService(); HolidayService.SettingsChanged += OnSettingsChanged; Update(); });
    }

    void OnSettingsChanged()
    {
        _svc?.LoadSettings();
        Dispatcher.UIThread.Post(Update);
    }

    /// <summary>
    /// 获取当前组件实例专属的 CustomHolidaySettings。
    /// ClassIsland 会为每个组件实例注入独立的 settings 对象到 SettingsInternal（或 Settings）。
    /// 兜底：通过反射从基类拿到 SettingsInternal（赋值的是注册时的 TSettings 实例）。
    /// </summary>
    CustomHolidaySettings? GetMySettings()
    {
        // 优先使用泛型基类直接暴露的 Settings（如果 ClassIsland 泛型版有）
        var direct = typeof(ComponentBase<CustomHolidaySettings>).GetProperty("Settings",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (direct != null)
        {
            var val = direct.GetValue(this);
            if (val is CustomHolidaySettings cs && (cs.SelectedNames?.Any() == true || cs.DisplayCount > 0))
                return cs;
        }

        // 兜底：SettingsInternal 属性（赋值的可能是 UI 类 CustomHolidayComponentSettings）
        var internalProp = typeof(ComponentBase).GetProperty("SettingsInternal",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (internalProp != null)
        {
            var ui = internalProp.GetValue(this);
            if (ui == null) return null;

            // 尝试从 UI 类里拿 Settings 属性（UI 类继承 ComponentBase<CustomHolidaySettings>）
            var settingsProp = ui.GetType().GetProperty("Settings",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (settingsProp != null && settingsProp.GetValue(ui) is CustomHolidaySettings cs2)
                return cs2;

            // 或者 SettingsInternal 直接就是 POCO
            if (ui is CustomHolidaySettings cs3) return cs3;
        }

        return null;
    }

    void Update()
    {
        _main.Children.Clear();
        if (_svc == null) return;
        var s = _svc.Settings;
        var now = DateTime.Now;
        var mySettings = GetMySettings();

        // 每个组件独立覆盖显示数量
        int displayCount = mySettings?.DisplayCount > 0 ? mySettings.DisplayCount : s.CustomHolidayDisplayCount;

        // 优先用组件自己的节日列表（组件设置里增删改的），空的回退全局 + SelectedNames 过滤
        IEnumerable<CustomHoliday> source;
        if (mySettings?.Festivals != null && mySettings.Festivals.Count > 0)
        {
            source = mySettings.Festivals.AsEnumerable();
        }
        else
        {
            source = s.CustomHolidays.AsEnumerable();
            var selected = mySettings?.SelectedNames?.Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            if (selected != null && selected.Count > 0)
                source = source.Where(h => selected.Contains(h.Name, StringComparer.Ordinal));
        }

        var list = source.Select(h =>
        {
            var d = h.Date;
            if (h.RepeatYearly && d.Year < now.Year) d = new DateTime(now.Year, h.Date.Month, h.Date.Day);
            if (h.RepeatYearly && h.Date.Month == 2 && h.Date.Day == 29 && !DateTime.IsLeapYear(now.Year)) d = new DateTime(now.Year, 2, 28);
            return new { h.Name, Date = d, h.RepeatYearly };
        }).Where(h => h.Date.Date >= now.Date).OrderBy(h => h.Date).Take(displayCount).ToList();

        if (list.Count == 0) { var emptyTb = new TextBlock { Text = "暂无自定义节日", Opacity = 0.5, HorizontalAlignment = HorizontalAlignment.Center }; emptyTb.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush")); _main.Children.Add(emptyTb); return; }

        // 所有节日横向排列
        var container = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        foreach (var h in list)
        {
            var days = (int)(h.Date.Date - now.Date).TotalDays;
            var item = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            if (s.CustomHolidayShowIcon) item.Children.Add(new TextBlock { Text = "🎂", FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
            item.Children.Add(new TextBlock { Text = h.Name, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#E91E63")), VerticalAlignment = VerticalAlignment.Center });
            if (s.CustomHolidayShowDays)
            {
                var daysTb = new TextBlock { Text = days == 0 ? "就是今天！" : $"还有 {days} 天", VerticalAlignment = VerticalAlignment.Center, Opacity = 0.8 };
                daysTb.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));
                item.Children.Add(daysTb);
            }
            container.Children.Add(item);
        }
        _main.Children.Add(container);
    }
}
