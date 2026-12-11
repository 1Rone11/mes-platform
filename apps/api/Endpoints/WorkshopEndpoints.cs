using MesApi.Common;
using MesApi.Contracts;

namespace MesApi.Endpoints;

public static class WorkshopEndpoints
{
    public static IEndpointRouteBuilder MapWorkshopEndpoints(this IEndpointRouteBuilder app)
    {
        // 一个资源一个 Group，前缀和标签集中写，后面加端点不用重复写路径
        var group = app.MapGroup("/api/v1/workshops").WithTags("Workshops");

        // GET /api/v1/workshops
        group.MapGet("/", () => Results.Ok(ApiResult.Ok(DemoData.Workshops)));

        // GET /api/v1/workshops/{id}
        group.MapGet("/{id:int}/lines", (int id) =>
        {
            var exists = DemoData.Workshops.Any(w => w.Id == id);
            if (!exists)
            {
                return Results.NotFound(ApiResult.Fail(ErrorCodes.WorkshopNotFound, $"车间{id}不存在"));
            }
            var lines = DemoData.Lines.Where(l => l.WorkshopId == id).ToList();
            return Results.Ok(ApiResult.Ok(lines));
        })
        .WithName("GetLinesByWorkshop")
        .WithSummary("某车间下的产线列表");
        return app;
    }
}