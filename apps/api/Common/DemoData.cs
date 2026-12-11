using MesApi.Contracts;
using System.Globalization;


namespace MesApi.Common;

/// <summary>
/// 第 5 周的假数据。形状完全对齐 mes_practice 库里的真实数据，
/// 第 7 周接入 EF Core 后，把这里的 List 换成数据库查询即可，Controller/Endpoint 不用改。
/// </summary>
public static class DemoData
{
    public static readonly List<WorkshopDto> Workshops =
    [
        new(1, "WS01", "冲压车间"),
        new(2, "WS02", "注塑车间"),
        new(3, "WS03", "总装车间"),
    ];

    public static readonly List<LineDto> Lines =
    [
        new(1, 1, "L01", "生产1线"),
        new(2, 1, "L02", "生产2线"),
        new(3, 1, "L03", "生产3线"),
        new(4, 1, "L04", "生产4线"),
        new(5, 2, "L05", "生产5线"),
        new(6, 2, "L06", "生产6线"),
        new(7, 2, "L07", "生产7线"),
        new(8, 2, "L08", "生产8线"),
        new(9, 3, "L09", "生产9线"),
        new(10, 3, "L10", "生产10线"),
        new(11, 3, "L11", "生产11线"),
        new(12, 3, "L12", "生产12线"),
    ];

    public static readonly List<WorkOrderDto> WorkOrders =
    [
        new(1, "WO20260515-0001", "PN-000001", "齿轮轴", "L01", 200, "已完成",
            DateTime.Parse("2026-05-15T08:00:00",CultureInfo.CurrentCulture), DateTime.Parse("2026-05-15T18:00:00",CultureInfo.CurrentCulture)),
        new(2, "WO20260515-0002", "PN-000002", "外壳", "L09", 500, "已完成",
            DateTime.Parse("2026-05-15T08:00:00",CultureInfo.CurrentCulture), DateTime.Parse("2026-05-16T08:00:00",CultureInfo.CurrentCulture)),
        new(3, "WO20260515-0003", "PN-000003", "连接器", "L05", 100, "已完成",
            DateTime.Parse("2026-05-15T08:00:00",CultureInfo.CurrentCulture), DateTime.Parse("2026-05-15T16:00:00",CultureInfo.CurrentCulture)),
        new(4, "WO20260516-0001", "PN-000004", "散热片", "L07", 50, "生产中",
            DateTime.Parse("2026-05-16T08:00:00",CultureInfo.CurrentCulture), DateTime.Parse("2026-05-16T20:00:00",CultureInfo.CurrentCulture)),
        new(5, "WO20260516-0002", "PN-000005", "支架", "L10", 200, "生产中",
            DateTime.Parse("2026-05-16T08:00:00",CultureInfo.CurrentCulture), DateTime.Parse("2026-05-17T08:00:00",CultureInfo.CurrentCulture)),
        new(6, "WO20260517-0001", "PN-000001", "齿轮轴", "L02", 300, "待生产",
            DateTime.Parse("2026-05-17T08:00:00",CultureInfo.CurrentCulture), null),
        new(7, "WO20260517-0002", "PN-000003", "连接器", "L11", 150, "待生产",
            DateTime.Parse("2026-05-17T08:00:00",CultureInfo.CurrentCulture), null),
        new(8, "WO20260518-0001", "PN-000002", "外壳", "L03", 120, "已关闭",
            DateTime.Parse("2026-05-18T08:00:00",CultureInfo.CurrentCulture), DateTime.Parse("2026-05-18T12:00:00",CultureInfo.CurrentCulture)),
    ];

    public static readonly List<WorkReportDto> Reports =
    [
        new(1, 1, "L01-W1", "张伟", 55, 2, 1, "B", DateTime.Parse("2026-05-15T09:30:00",CultureInfo.CurrentCulture)),
        new(2, 1, "L01-W2", "李娜", 57, 2, 1, "C", DateTime.Parse("2026-05-15T11:00:00",CultureInfo.CurrentCulture)),
        new(3, 1, "L01-W3", "王强", 52, 2, 3, "A", DateTime.Parse("2026-05-15T12:30:00",CultureInfo.CurrentCulture)),
        new(4, 1, "L01-W1", "张伟", 58, 0, null, "B", DateTime.Parse("2026-05-15T14:00:00",CultureInfo.CurrentCulture)),
        new(5, 2, "L09-W1", "赵敏", 131, 0, null, "B", DateTime.Parse("2026-05-15T09:30:00",CultureInfo.CurrentCulture)),
        new(6, 2, "L09-W2", null, 128, 5, 2, "B", DateTime.Parse("2026-05-15T11:00:00",CultureInfo.CurrentCulture)),
        new(7, 3, "L05-W1", "陈晨", 60, 1, 4, "A", DateTime.Parse("2026-05-15T09:30:00",CultureInfo.CurrentCulture)),
        new(8, 4, "L07-W1", "刘洋", 30, 3, 5, "A", DateTime.Parse("2026-05-16T10:00:00",CultureInfo.CurrentCulture)),
    ];
}
