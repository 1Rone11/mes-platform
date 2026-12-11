namespace MesApi.Common;

/// <summary>
/// 统一响应结构。所有接口（成功或失败）都返回这个外壳，前端 P3 只写一次解包逻辑。
/// Code = 0 表示成功；非 0 是业务错误码，和 HTTP 状态码各管一层。
/// </summary>
public record ApiResult<T>(int Code, string Message, T? Data)
{
    public static ApiResult<T> Ok(T data) => new(0, "ok", data);

    public static ApiResult<T> Fail(int code, string message) => new(code, message, default);
}

/// <summary>
/// 非泛型入口，方便在不关心 Data 类型的地方（比如错误返回）直接调用。
/// 泛型无法从无参调用推断出 T，所以需要这一层。
/// </summary>
public static class ApiResult
{
    public static ApiResult<T> Ok<T>(T data) => ApiResult<T>.Ok(data);

    public static ApiResult<object> Fail(int code, string message) => ApiResult<object>.Fail(code, message);
}
