using MesApi.Common;


namespace MesApi.Endpoints;

public static class LineEndpoints
{
    public static IEndpointRouteBuilder MapLineEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/lines").WithTags("Line");

        // GET /api/v1/lines?workshopId=1
        group.MapGet("/", (int? workshopId) =>
        {
            var query = DemoData.Lines.AsEnumerable();
            if (workshopId.HasValue)
            {
                query = query.Where(l => l.WorkshopId == workshopId.Value);
            }
            return Results.Ok(ApiResult.Ok(query.ToList()));
        })
        .WithName("GetLines")
        .WithSummary("所有产线列表");


        // GET /api/v1/lines/5
        group.MapGet("/{id:int}", (int id) =>
        {
            var line = DemoData.Lines.FirstOrDefault(l => l.Id == id);
            if (line == null)
            {
                return Results.NotFound(ApiResult.Fail(ErrorCodes.LineNotFound, $"产线 {id} 不存在"));
            }
            return Results.Ok(ApiResult.Ok(line));
        })
        .WithName("GetLine")
        .WithSummary("某产线的详情");
        
        return app;
    }
}