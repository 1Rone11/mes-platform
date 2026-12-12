using MesApi.Endpoints;
using MesApi.Services;
using MesApi.Common;
using MesApi.Options;
using Microsoft.EntityFrameworkCore;
using MesApi.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. 注册服务（第 6 周才开始往里加东西，现在只有这两个 + MVC）
builder.Services.AddEndpointsApiExplorer();   // 让 Swagger 能发现 Minimal API 端点
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();            // 第 6 章控制器要用

builder.Services.AddDbContext<MesDbContext>(options =>{
    options.UseNpgsql(builder.Configuration.GetConnectionString("MesDb"));
    options.LogTo(Console.WriteLine,LogLevel.Information);// 先把 SQL 打出来
});

// --- 业务服务 ---
builder.Services.AddScoped<IWorkOrderService, WorkOrderService>(); // 接口实现的映射
builder.Services.AddSingleton<IPasswordHasherService,PasswordHasherService>();
// --- DI 实验室 ---
builder.Services.AddSingleton<ISingletonProbe, SingletonProbe>();
builder.Services.AddScoped<IScopedProbe, ScopedProbe>();
builder.Services.AddTransient<ITransientProbe, TransientProbe>(); // 故意注入两次

// --- 配置强类型 ---
builder.Services.Configure<MqttOptions>(builder.Configuration.GetSection(MqttOptions.SectionName));



// builder.Logging.ClearProviders();
// builder.Logging.AddConsole();
// builder.Logging.SetMinimumLevel(LogLevel.Debug);


var app = builder.Build();

// ============ 中间件顺序：从上到下"进入"，从下到上"返回" ============
// 1) 异常兜底必须最外层，才能包住后面所有环节
app.UseMiddleware<ExceptionHandlingMiddleware>();
// 2) 计时放在异常之后：异常被吞掉后返回 500，也能记到时
app.UseMiddleware<RequestTimingMiddleware>();

// 2. 中间件管道（第 6 周重点，现在只有 Swagger）
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// 3. 映射端点
app.MapWorkshopEndpoints();
app.MapLineEndpoints();
app.MapControllers();      // 扫描 Controllers/ 下的所有控制器

app.Run();
// 供 WebApplicationFactory<Program> 使用：顶层语句生成的 Program 默认是 internal
public partial class Program;
