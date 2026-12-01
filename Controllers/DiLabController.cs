using MesApi.Common;
using MesApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MesApi.Options;

namespace MesApi.Controllers;

/// <summary>DI 实验台。验证完可以留着，面试时能演示生命周期。</summary>
[ApiController]
[Route("api/v1/di-lab")]
public class DiLabController : ControllerBase
{
    private readonly ISingletonProbe _singleton;
    private readonly IScopedProbe _scoped;
    private readonly ITransientProbe _transient1;
    private readonly ITransientProbe _transient2;   // 故意注入两次

    public DiLabController(
        ISingletonProbe singleton,
        IScopedProbe scoped,
        ITransientProbe transient1,
        ITransientProbe transient2)
    {
        _singleton = singleton;
        _scoped = scoped;
        _transient1 = transient1;
        _transient2 = transient2;
    }

    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok(ApiResult.Ok(new
        {
            singleton = _singleton.Id,
            scoped = _scoped.Id,
            transient1 = _transient1.Id,
            transient2 = _transient2.Id
        }));
    }

    [HttpGet("config")]
    public IActionResult Config([FromServices] IOptions<MqttOptions> mqtt)
    {
        return Ok(ApiResult.Ok(new
        {   
            host = mqtt.Value.Host,
            port = mqtt.Value.Port,
            topicPrefix = mqtt.Value.TopicPrefix
        }));
    }

    [HttpGet("boom")]
    public IActionResult Boom()
    {
        throw new InvalidOperationException("故意抛的异常，用来验证全局异常中间件");
    }
}