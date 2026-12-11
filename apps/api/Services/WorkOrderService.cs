using MesApi.Common;
using MesApi.Contracts;
using MesApi.Data;
using Microsoft.EntityFrameworkCore;

namespace MesApi.Services;

/// <summary>
/// 第 6 周的临时实现：数据仍来自 DemoData，只是把逻辑从 Controller 搬到 Service。
/// 第 7 周接入 EF Core 时，只需要改这一个文件的内部，Controller 和接口都不用动。
/// </summary>

public class WorkOrderService : IWorkOrderService
{

    private readonly MesDbContext _db;
    public WorkOrderService(MesDbContext db)
    {
        _db = db;
    }
    public PagedResult<WorkOrderDto> GetList(string? status, string? lineCode, int page, int pageSize)
    {
        // AsNoTracking 列表制度，不需要变更追踪，省内存也更快
        var query = _db.WorkOrders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(lineCode))
        {
            // 直接走导航属性，EF会自己生成JOIN，不用手写。
            query = query.Where(o => o.Line.Code == lineCode);
        }

        // 先排序再分页，顺序反了会导致每页数据不稳定
        var total = query.Count();
        var items = query.OrderByDescending(o => o.PlanStart)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(o => new WorkOrderDto(
            o.Id, o.OrderNo,
            o.Part.PartNo, o.Part.PartName,
            o.Line.Code,
            o.PlanQty, o.Status, o.PlanStart, o.PlanEnd
        )).ToList();

        return new PagedResult<WorkOrderDto>(total, page, pageSize, items);
    }

    public WorkOrderDto? GetById(int id)
    {
        return _db.WorkOrders
        .AsNoTracking()
        .Where(o=>o.Id == id)
        .Select(o=> new WorkOrderDto(
            o.Id, o.OrderNo,
            o.Part.PartNo, o.Part.PartName,
            o.Line.Code,
            o.PlanQty, o.Status, o.PlanStart, o.PlanEnd
        ))
        .FirstOrDefault();
    }
}