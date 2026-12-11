namespace MesApi.Common;

/// <summary>
/// 全局异常兜底：任何未处理异常都转成统一 JSON，不让 500 HTML 漏给前端。
/// 第 8 周会换成 .NET 8 的 IExceptionHandler，先手写一遍才知道它替你做了什么。
/// </summary>
public partial class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            LogUnhandledException(_logger, ex, context.Request.Path.Value);

            // 关键判断：响应已经开始写了就不能再改，否则会二次报错
            // if (context.Response.HasStarted)
            // {
            //     throw;
            // }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json; charset=utf-8";

            await context.Response.WriteAsJsonAsync(
                ApiResult.Fail(ErrorCodes.ServerError, "服务器内部错误"));
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "未处理异常：{Path}")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception, string? path);
}