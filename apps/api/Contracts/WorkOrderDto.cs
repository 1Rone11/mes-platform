namespace MesApi.Contracts;

/// <summary>
/// 工单。注意这里 PartNo/PartName/LineCode 是「拍平」的关联字段，
/// 不是外键 id —— 列表接口就是为了让前端一次拿到能直接渲染的数据。
/// </summary>
public record WorkOrderDto(
    int Id,
    string OrderNo,
    string PartNo,
    string PartName,
    string LineCode,
    int PlanQty,
    string Status,
    DateTime PlanStart,
    DateTime? PlanEnd);
