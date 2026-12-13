using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using HolidayCountdown.Models;
using HolidayCountdown.Models.ComponentSettings;

namespace HolidayCountdown.Views.ComponentSettings;

/// <summary>
/// 自定义节日倒计时组件的原生组件设置入口。
/// 允许每个组件实例独立添加、编辑、删除自己的节日列表。
/// </summary>
public class CustomHolidayComponentSettings : ComponentBase<CustomHolidaySettings>
{
    private StackPanel _listPanel = null!;

    public CustomHolidayComponentSettings()
    {
        var mainPanel = new StackPanel
        {
            Spacing = 10,
            Margin = new Thickness(16, 12)
        };

        mainPanel.Children.Add(new TextBlock
        {
            Text = "🎂 本组件独立节日列表",
            FontSize = 16,
            FontWeight = FontWeight.Bold
        });

        mainPanel.Children.Add(new TextBlock
        {
            Text = "这里添加的节日仅在本组件显示。列表为空时回退用全局节日。",
            Opacity = 0.75,
            TextWrapping = TextWrapping.Wrap
        });

        _listPanel = new StackPanel { Spacing = 0 };
        // 先放占位，等 Loaded 再 RebuildList（那时 Settings 已注入）
        _listPanel.Children.Add(new TextBlock
        {
            Text = "加载中...",
            Opacity = 0.6
        });
        mainPanel.Children.Add(_listPanel);

        // 添加按钮
        var addBtn = new Button
        {
            Content = "➕ 添加节日",
            Padding = new Thickness(12, 6),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        addBtn.Click += (s, e) =>
        {
            SafeSettings.Festivals.Add(new CustomHoliday
            {
                Name = "新节日",
                Date = DateTime.Today.AddDays(1),
                RepeatYearly = false
            });
            RebuildList();
        };
        mainPanel.Children.Add(addBtn);

        // 分隔
        mainPanel.Children.Add(new Border
        {
            Height = 1,
            Background = Brushes.Gray,
            Opacity = 0.2,
            Margin = new Thickness(0, 12, 0, 8)
        });

        // 显示数量（组件独立覆盖）
        var displayRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        displayRow.Children.Add(new TextBlock { Text = "显示数量（0=沿用全局）" });
        var numBox = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 20,
            Width = 80
        };
        numBox.ValueChanged += (s, e) => SafeSettings.DisplayCount = (int)numBox.Value;
        displayRow.Children.Add(numBox);
        mainPanel.Children.Add(displayRow);

        Content = new ScrollViewer
        {
            Content = mainPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        // 关键: Settings 在构造函数后才由 ClassIsland 框架注入
        // 用 Loaded 事件确保 Settings 不为 null 再初始化
        Loaded += (s, e) =>
        {
            try
            {
                var settings = SafeSettings;
                numBox.Value = settings.DisplayCount;
                RebuildList();
            }
            catch (Exception ex)
            {
                _listPanel.Children.Clear();
                _listPanel.Children.Add(new TextBlock
                {
                    Text = $"⚠ 加载失败: {ex.Message}",
                    Foreground = Brushes.Red
                });
            }
        };
    }

    /// <summary>
    /// 安全访问 Settings，若为 null 则构造默认实例。
    /// </summary>
    CustomHolidaySettings SafeSettings
    {
        get
        {
            var s = Settings ?? new CustomHolidaySettings();
            if (s.Festivals == null) s.Festivals = new List<CustomHoliday>();
            return s;
        }
    }

    /// <summary>
    /// 重建整个节日列表面板。
    /// </summary>
    void RebuildList()
    {
        _listPanel.Children.Clear();
        var festivals = SafeSettings.Festivals;

        if (festivals.Count == 0)
        {
            _listPanel.Children.Add(new TextBlock
            {
                Text = "（暂无节日，添加一个吧）",
                Opacity = 0.5
            });
            return;
        }

        for (int i = 0; i < festivals.Count; i++)
        {
            _listPanel.Children.Add(MakeItem(festivals[i]));
            if (i < festivals.Count - 1)
                _listPanel.Children.Add(new Separator { Margin = new Thickness(0, 4, 0, 4) });
        }
    }

    /// <summary>
    /// 单个节日编辑行。
    /// </summary>
    Control MakeItem(CustomHoliday h)
    {
        var g = new Grid
        {
            Margin = new Thickness(0, 4, 0, 4)
        };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // 名称
        var nameTb = new TextBox
        {
            Text = h.Name,
            Width = 120,
            Margin = new Thickness(0, 0, 8, 0)
        };
        nameTb.TextChanged += (a, b) => h.Name = nameTb.Text ?? "";
        Grid.SetColumn(nameTb, 0);

        // 日期
        var datePicker = new DatePicker
        {
            SelectedDate = new DateTimeOffset(h.Date),
            Margin = new Thickness(0, 0, 8, 0),
            Width = 120
        };
        datePicker.SelectedDateChanged += (a, b) =>
        {
            if (datePicker.SelectedDate.HasValue)
                h.Date = datePicker.SelectedDate.Value.DateTime;
        };
        Grid.SetColumn(datePicker, 1);

        // 每年重复
        var yearlyCb = new CheckBox
        {
            Content = "每年",
            IsChecked = h.RepeatYearly,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        yearlyCb.IsCheckedChanged += (a, b) => h.RepeatYearly = yearlyCb.IsChecked == true;
        Grid.SetColumn(yearlyCb, 2);

        // 删除
        var delBtn = new Button { Content = "🗑", Width = 36 };
        delBtn.Click += (a, b) =>
        {
            SafeSettings.Festivals.Remove(h);
            RebuildList();
        };
        Grid.SetColumn(delBtn, 3);

        g.Children.Add(nameTb);
        g.Children.Add(datePicker);
        g.Children.Add(yearlyCb);
        g.Children.Add(delBtn);
        return g;
    }
}
