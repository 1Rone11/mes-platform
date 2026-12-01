using MesApi.Common;
using MesApi.Contracts;


namespace MesApi.Services;

/// <summary>
/// 第 6 周的临时实现：数据仍来自 DemoData，只是把逻辑从 Controller 搬到 Service。
/// 第 7 周接入 EF Core 时，只需要改这一个文件的内部，Controller 和接口都不用动。
/// </summary>

public class WorkOrderService : IWorkOrderService
{
    public PagedResult<WorkOrderDto> GetList(string? status, string? lineCode, int page, int pageSize)
    {
        var query = DemoData.WorkOrders.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(lineCode))
        {
            query = query.Where(o => o.LineCode == lineCode);
        }

        // 先排序再分页，顺序反了会导致每页数据不稳定
        var sorted = query.OrderByDescending(o => o.PlanStart).ToList();
        var total = sorted.Count;
        var items = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PagedResult<WorkOrderDto>(total, page, pageSize, items);
    }

    public WorkOrderDto? GetById(int id)
    {
        return DemoData.WorkOrders.FirstOrDefault(o => o.Id == id);
    }
}