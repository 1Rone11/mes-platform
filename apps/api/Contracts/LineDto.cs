namespace MesApi.Contracts;

/// <summary>产线。WorkshopId 是外键，前端靠它判断属于哪个车间。</summary>
public record LineDto(int Id, int WorkshopId, string Code, string Name);
