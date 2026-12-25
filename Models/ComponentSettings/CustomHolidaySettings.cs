using System;
using System.Collections.Generic;
using HolidayCountdown.Models;

namespace HolidayCountdown.Models.ComponentSettings;

/// <summary>
/// 自定义节日倒计时组件的设置模型（组件实例级独立配置）。
/// <para>
/// Festivals 为该组件自己的节日列表（可在组件设置里直接增删改）。
/// 若 Festivals 为空，则回退到全局 PluginSettings.CustomHolidays
/// 再用 SelectedNames 做筛选（向后兼容老用户）。
/// </para>
/// </summary>
public class CustomHolidaySettings
{
    /// <summary>
    /// 该组件自己的节日列表（组件设置里增删改直接写入这里）。
    /// 非空时优先使用；空时回退到全局 CustomHolidays。
    /// </summary>
    public List<CustomHoliday> Festivals { get; set; } = new();

    /// <summary>
    /// 向后兼容：当 Festivals 为空、回退用全局列表时，
    /// 这里存用户在组件设置里勾选的节日名称。空/null 表示显示全部。
    /// </summary>
    public List<string> SelectedNames { get; set; } = new();

    /// <summary>
    /// 每个组件独立的展示数量（覆盖全局 CustomHolidayDisplayCount）。
    /// 0 表示沿用全局设置。
    /// </summary>
    public int DisplayCount { get; set; } = 0;
}

/// <summary>
/// 自定义节日组件实例设置的静态编辑事件。
/// <para>
/// ClassIsland 把同一个 POCO 同时注入组件本体和组件设置控件，
/// 但组件本体不会自动感知设置被编辑。设置控件每次增删改后
/// RaiseEdited()，组件本体订阅 Edited 立即重绘。
/// </para>
/// </summary>
public static class CustomHolidaySettingsEvents
{
    /// <summary>组件实例设置被编辑（添加/删除/修改节日、修改显示数量）时触发。</summary>
    public static event Action? Edited;

    public static void RaiseEdited() => Edited?.Invoke();
}
