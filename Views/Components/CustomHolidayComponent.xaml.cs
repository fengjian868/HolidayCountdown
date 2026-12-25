using System;
using System.Collections.Generic;
using System.Linq;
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

        // 组件设置面板增删改节日/显示数量时立即刷新（挂树订阅、离树退订，避免泄漏）
        AttachedToVisualTree += (s, e) => CustomHolidaySettingsEvents.Edited += OnMySettingsEdited;
        DetachedFromVisualTree += (s, e) => CustomHolidaySettingsEvents.Edited -= OnMySettingsEdited;
    }

    void OnSettingsChanged()
    {
        _svc?.LoadSettings();
        Dispatcher.UIThread.Post(Update);
    }

    void OnMySettingsEdited() => Dispatcher.UIThread.Post(Update);

    /// <summary>
    /// 把节日日期滚动到指定年份；2/29 在平年用 2/28 代替。
    /// </summary>
    static DateTime RollToYear(DateTime date, int year)
    {
        if (date.Month == 2 && date.Day == 29 && !DateTime.IsLeapYear(year))
            return new DateTime(year, 2, 28);
        return new DateTime(year, date.Month, date.Day);
    }

    void Update()
    {
        _main.Children.Clear();
        if (_svc == null) return;
        var s = _svc.Settings;
        var now = DateTime.Now;
        // 框架注入的组件实例设置（ComponentsService GetComponent 赋值 SettingsInternal）
        var mySettings = Settings;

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

        // 每年重复的节日滚动到今年；今年日期已过则滚动到明年（否则跨年后永远显示"暂无"）
        var list = source.Select(h =>
        {
            if (!h.RepeatYearly) return new { h.Name, Date = h.Date };
            var d = RollToYear(h.Date, now.Year);
            if (d.Date < now.Date) d = RollToYear(h.Date, now.Year + 1);
            return new { h.Name, Date = d };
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
