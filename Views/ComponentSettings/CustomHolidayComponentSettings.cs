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
    public CustomHolidayComponentSettings()
    {
        // 确保 Festivals 不为 null
        if (Settings.Festivals == null) Settings.Festivals = new List<CustomHoliday>();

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

        // 节日列表容器（刷新时重建）
        var listPanel = new StackPanel { Spacing = 0 };

        Control BuildList()
        {
            listPanel.Children.Clear();
            var festivals = Settings.Festivals ?? new List<CustomHoliday>();

            if (festivals.Count == 0)
            {
                listPanel.Children.Add(new TextBlock
                {
                    Text = "（暂无节日，添加一个吧）",
                    Opacity = 0.5
                });
                return listPanel;
            }

            for (int i = 0; i < festivals.Count; i++)
            {
                listPanel.Children.Add(MakeItem(festivals[i], BuildList));
                if (i < festivals.Count - 1)
                    listPanel.Children.Add(new Separator { Margin = new Thickness(0, 4, 0, 4) });
            }
            return listPanel;
        }

        mainPanel.Children.Add(BuildList());

        // 添加按钮
        var addBtn = new Button
        {
            Content = "➕ 添加节日",
            Padding = new Thickness(12, 6),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        addBtn.Click += (s, e) =>
        {
            Settings.Festivals.Add(new CustomHoliday
            {
                Name = "新节日",
                Date = DateTime.Today.AddDays(1),
                RepeatYearly = false
            });
            BuildList();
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
            Value = Settings.DisplayCount,
            Width = 80
        };
        numBox.ValueChanged += (s, e) => Settings.DisplayCount = (int)numBox.Value;
        displayRow.Children.Add(numBox);
        mainPanel.Children.Add(displayRow);

        Content = new ScrollViewer
        {
            Content = mainPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }

    /// <summary>
    /// 单个节日编辑行：名称 + 日期 + 每年重复 + 删除按钮。
    /// </summary>
    static Control MakeItem(CustomHoliday h, Action rebuild)
    {
        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto 100 Auto Auto"),
            Margin = new Thickness(0, 4, 0, 4)
        };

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
            SelectedDate = h.Date,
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
            // 注意：不能直接在遍历时 Remove 然后重建，rebuild 会重新遍历。
            // 这里通过 parent Settings.Festivals 列表移除，然后重建整个面板。
            var parent = FindSettingsInstance(delBtn);
            parent?.Festivals?.Remove(h);
            rebuild();
        };
        Grid.SetColumn(delBtn, 3);

        g.Children.Add(nameTb);
        g.Children.Add(datePicker);
        g.Children.Add(yearlyCb);
        g.Children.Add(delBtn);
        return g;
    }

    /// <summary>
    /// 从按钮向上反射找到 CustomHolidayComponentSettings 实例，
    /// 以便拿到 Settings.Festivals 做删除操作。
    /// </summary>
    static CustomHolidayComponentSettings? FindSettingsInstance(AvaloniaObject? child)
    {
        var el = child;
        while (el != null)
        {
            if (el is CustomHolidayComponentSettings s) return s;
            el = VisualTreeHelper.GetParent(el);
        }
        return null;
    }
}
