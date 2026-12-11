namespace MesApi.Contracts;

/// <summary>
/// 报工记录。EmployeeName 可为空 —— 设备自动报工时没有操作工。
/// ReportTime 第 7 周接库后要改成 DateTimeOffset（库里是 timestamptz）。
/// </summary>
public record WorkReportDto(
    int Id,
    int WorkOrderId,
    string WorkstationCode,
    string? EmployeeName,
    int GoodQty,
    int DefectQty,
    int? DefectId,
    string Shift,
    DateTime ReportTime)
{
    /// <summary>良率。0 表示本批没有产出，避免除零。</summary>
    public decimal YieldRate =>
        GoodQty + DefectQty == 0 ? 0 : Math.Round((decimal)GoodQty / (GoodQty + DefectQty), 4);
}
