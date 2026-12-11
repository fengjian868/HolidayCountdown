using System.Collections.Generic;

namespace HolidayCountdown.Models.ComponentSettings;

/// <summary>
/// 自定义节日倒计时组件的设置模型（组件实例级独立配置）。
/// 允许每个 CustomHolidayComponent 实例筛选要展示的自定义节日名称列表。
/// <para>
/// SelectedNames 为空或 null 时表示"显示全部自定义节日"（向后兼容）。
/// 只有显式勾选了某些节日的组件才会应用过滤。
/// </para>
/// </summary>
public class CustomHolidaySettings
{
    /// <summary>
    /// 该组件要展示的自定义节日名称列表。空/空串/null 表示显示全部。
    /// </summary>
    public List<string> SelectedNames { get; set; } = new();

    /// <summary>
    /// 每个组件独立的展示数量（覆盖全局 CustomHolidayDisplayCount）。
    /// 0 表示沿用全局设置。
    /// </summary>
    public int DisplayCount { get; set; } = 0;
}
