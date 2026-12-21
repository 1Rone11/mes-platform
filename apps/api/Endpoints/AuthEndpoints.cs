using MesApi.Common;
using MesApi.Contracts;
using MesApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MesApi.Endpoints;

public static class AuthEndPoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");
        group.MapPost("/login", async Task<IResult> (LoginRequest request, IAuthService auth, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Account) || string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.BadRequest(ApiResult.Fail(ErrorCodes.InvalidArgument, "账号密码不能为空"));
            }
            var outcome = await auth.LoginAsync(request.Account.Trim(), request.Password, ct);

            // 仅测试用
            // if(request.Account == "no-such-user")
            // {
            //      return Results.Json(ApiResult.Fail(ErrorCodes.AccountDisabled, "账号已停用"), statusCode: StatusCodes.Status403Forbidden);
            // }

            return outcome switch
            {
                { Status: LoginStatus.Success, Result: { } result } => Results.Ok(ApiResult.Ok(result)),
                { Status: LoginStatus.AccountDisabled } => Results.Json(ApiResult.Fail(ErrorCodes.AccountDisabled, "账号已停用"), statusCode: StatusCodes.Status403Forbidden),
                { Status: LoginStatus.InvalidCredentials } => Results.Json(ApiResult.Fail(ErrorCodes.InvalidCredentials, "账号或密码错误"), statusCode: StatusCodes.Status401Unauthorized),
                _ => throw new InvalidOperationException("登录服务返回了未知或不完整的结果。"),
            };
        })
        .WithName("Login")
        .WithSummary("登录，返回 accessToken / refreshToken / expiresIn / user");

        return app;
    }
}
