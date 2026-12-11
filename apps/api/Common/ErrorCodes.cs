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
}
