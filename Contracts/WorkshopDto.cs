namespace MesApi.Contracts;

/// <summary>车间。对应库里 base_workshop 的对外投影。</summary>
public record WorkshopDto(int Id, string Code, string Name);
