using MesApi.Common;
using MesApi.Contracts;

namespace MesApi.Services;

/// <summary>
/// 工单查询服务。
/// 注意：这里只出现 DTO，不出现数据库实体 —— 接口层不该知道数据从哪来。
/// 第 7 周把 DemoData 换成 EF Core 时，这个文件一个字都不用改。
/// </summary>
public interface IWorkOrderService
{
    PagedResult<WorkOrderDto> GetList(string? status, string? lineCode, int page, int pageSize);

    WorkOrderDto? GetById(int id);
}