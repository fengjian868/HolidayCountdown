using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using HolidayCountdown.Models.ComponentSettings;
using HolidayCountdown.Services;

namespace HolidayCountdown.Views.ComponentSettings;

/// <summary>
/// 自定义节日倒计时组件的原生组件设置入口。
/// 允许每个 CustomHolidayComponent 实例独立筛选要展示的自定义节日，
/// 与全局统一管理面板分离。
/// </summary>
public class CustomHolidayComponentSettings : ComponentBase<CustomHolidaySettings>
{
    public CustomHolidayComponentSettings()
    {
        var svc = new HolidayService();
        svc.LoadSettings();

        var mainPanel = new StackPanel
        {
            Spacing = 10,
            Margin = new Thickness(16, 12)
        };

        mainPanel.Children.Add(new TextBlock
        {
            Text = "组件独立显示配置",
            FontSize = 16,
            FontWeight = FontWeight.Bold
        });

        mainPanel.Children.Add(new TextBlock
        {
            Text = "选择本组件要展示的自定义节日。\n全部取消勾选 = 显示全部节日（默认）。",
            Opacity = 0.75,
            TextWrapping = TextWrapping.Wrap
        });

        var holidays = svc.Settings.CustomHolidays ?? new List<HolidayCountdown.Models.CustomHoliday>();

        if (holidays.Count == 0)
        {
            mainPanel.Children.Add(new TextBlock
            {
                Text = "暂未添加自定义节日，请先在全局设置中添加。",
                Opacity = 0.6
            });
            Content = mainPanel;
            return;
        }

        var checkList = new StackPanel { Spacing = 4 };
        var selected = Settings.SelectedNames ?? new List<string>();
        // 默认 SelectedNames 为空表示"显示全部"，勾选状态全部设为 Checked
        bool showAllByDefault = selected.Count == 0;

        foreach (var h in holidays)
        {
            var cb = new CheckBox
            {
                Content = h.Name,
                IsChecked = showAllByDefault || selected.Contains(h.Name)
            };
            cb.IsCheckedChanged += (s, e) =>
            {
                // 用户显式做了勾选操作 → 把当前勾选状态同步回 Settings.SelectedNames
                // 如果用户全取消勾选，我们解释为"显式要显示全部"（重置回空列表）
                if (Settings.SelectedNames == null) Settings.SelectedNames = new List<string>();

                if (cb.IsChecked == true)
                {
                    if (!Settings.SelectedNames.Contains(h.Name))
                        Settings.SelectedNames.Add(h.Name);
                }
                else
                {
                    Settings.SelectedNames.Remove(h.Name);
                }

                // 如果全部取消勾选 → 重置回空列表（表示显示全部，和默认一致）
                bool allOff = true;
                foreach (var child in checkList.Children)
                {
                    if (child is CheckBox c && c.IsChecked == true) { allOff = false; break; }
                }
                if (allOff) Settings.SelectedNames.Clear();
            };
            checkList.Children.Add(cb);
        }

        var listScroll = new ScrollViewer
        {
            Content = checkList,
            MaxHeight = 320,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        mainPanel.Children.Add(listScroll);

        // 快捷按钮
        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Left };
        var allBtn = new Button { Content = "全选", Width = 70 };
        allBtn.Click += (s, e) =>
        {
            foreach (var child in checkList.Children)
                if (child is CheckBox c) c.IsChecked = true;
        };
        var noneBtn = new Button { Content = "全不选", Width = 70 };
        noneBtn.Click += (s, e) =>
        {
            foreach (var child in checkList.Children)
                if (child is CheckBox c) c.IsChecked = false;
        };
        btnRow.Children.Add(allBtn);
        btnRow.Children.Add(noneBtn);
        mainPanel.Children.Add(btnRow);

        Content = new ScrollViewer
        {
            Content = mainPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }
}
