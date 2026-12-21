namespace MesApi.Common;

/// <summary>
/// 业务错误码。规则：前 3 位对齐 HTTP 状态码，后 2 位是同状态下的细分原因。
/// 这样前端看到一个码就知道大概是什么类别，不用维护一张纯数字对不上的表。
/// </summary>
public static class ErrorCodes
{
    public const int WorkshopNotFound = 40401;
    public const int LineNotFound = 40402;
    public const int WorkOrderNotFound = 40403;

    public const int InvalidArgument = 40000;
    public const int InvalidPassword = 40001;

    public const int ServerError = 50000;

    // -------鉴权（HTTP 401）-------
    public const int InvalidCredentials = 40101; // 账号不存在 或 密码错误(故意不区分)
    public const int TokenExpired = 40102; // access token 过期 -> 前端去刷新

    public const int InvalidRefreshToken = 40103; // refresh 无效/被篡改 -> 前端跳出登录
    // -------鉴权（HTTP 403）-------
    public const int AccountDisabled = 40301; // 账号停用
    public const int Forbidden = 40302; // 身份有效但无权限
}
