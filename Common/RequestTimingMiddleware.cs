using System.Diagnostics;

namespace MesApi.Common;

/// <summary>
/// 记录每个请求的耗时。中间件是"洋葱"：await _next() 之前是"进去"，之后是"出来"。
/// </summary>
public class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _logger;

    // 注意：只注入跟"管道"有关的（RequestDelegate）和单例服务（ILogger）。
    // Scoped 服务不要注到构造函数里，要注到 InvokeAsync 的参数上。
    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await _next(context);          // 洋葱的"进去"，执行后面的中间件和端点
        }
        finally
        {
            sw.Stop();                     // 洋葱的"出来"，此时响应状态码已确定
            _logger.LogInformation(
                "{Method} {Path} => {StatusCode} in {Elapsed}ms",
                context.Request.Method,
                context.Request.Path.Value,
                context.Response.StatusCode,
                sw.ElapsedMilliseconds);
        }
    }
}