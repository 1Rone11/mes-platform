using MesApi.Common;
using MesApi.Contracts;
using MesApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace MesApi.Controllers;

[ApiController]
[Route("api/v1/work-orders")]

public class WorkOrdersController : ControllerBase
{

    private readonly IWorkOrderService _workOrderService;

    // 构造函数注入：这个类不在负责“造”依赖，只负责“用”
    // 谁给它？ DI容器。这就是控制反转(IoC)。
    public WorkOrdersController(IWorkOrderService workOrderService)
    {
        _workOrderService = workOrderService;
    }

    // GET /api/v1/work-orders?status=生产中&lineCode=L01&page=1&pageSize=10
    [HttpGet]
    public ActionResult<ApiResult<PagedResult<WorkOrderDto>>> GetList(
        [FromQuery] string? status,
        [FromQuery] string? lineCode,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // 参数校验留在这里：它产生的是 400 +业务码，属于 HTTP 语义
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return BadRequest(ApiResult.Fail(ErrorCodes.InvalidArgument, "分页参数错误,page必须大于1，pagesize取值1-100"));
        }
        var result = _workOrderService.GetList(status, lineCode, page, pageSize);

        return Ok(ApiResult.Ok(result));
    }

    // GET /api/v1/work-orders/3
    [HttpGet("{id:int}")]
    public ActionResult<ApiResult<WorkOrderDto>> GetById(int id)
    {
        var order = _workOrderService.GetById(id);
        if (order is null)
        {
            return NotFound(ApiResult.Fail(ErrorCodes.WorkOrderNotFound, $"工单{id}不存在"));
        }
        return Ok(ApiResult.Ok(order));
    }

}