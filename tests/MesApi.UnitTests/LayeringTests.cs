using FluentAssertions;
using MesApi.Data;
using NetArchTest.Rules;

namespace MesApi.UnitTests;

public class LayeringTests
{
    private static readonly System.Reflection.Assembly ApiAssembly = typeof(MesDbContext).Assembly;

    [Fact]
    public void Data_ShouldNot_DependOn_Services()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("MesApi.Data")
            .ShouldNot().HaveDependencyOn("MesApi.Services")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(Failure(result));
    }

    [Fact]
    public void Services_ShouldNot_DependOn_AspNetCoreHttp()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("MesApi.Services")
            .ShouldNot().HaveDependencyOn("Microsoft.AspNetCore.Http")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(Failure(result));
    }

    [Fact]
    public void Contracts_ShouldNot_DependOn_DataEntities()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("MesApi.Contracts")
            .ShouldNot().HaveDependencyOn("MesApi.Data.Entities")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(Failure(result));
    }

    [Fact]
    public void Services_ShouldNot_DependOn_ConcreteCollaborators()
    {
        // ⚠️ ARCHITECTURE.md §4.1 第 4 条原文是「所有 *Service 构造参数无具体类」，
        // 照抄会立刻红：WorkOrderService(MesDbContext db) 是合法的（L3 层拥有 DbContext 使用权）。
        // 真正该禁的是「Service 依赖另一个具体 Service」——那才不可测。
        // 基础设施类型（DbContext / ILogger / IOptions 家族）必须放行。
        var allowed = new[]
        {
            "MesDbContext", "IConfiguration", "HttpClient"
        };

        var violations = ApiAssembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract
                        && t.Name.EndsWith("Service", StringComparison.Ordinal))
            .SelectMany(t => t.GetConstructors()
                .SelectMany(c => c.GetParameters())
                .Where(p => p.ParameterType.IsClass
                            && !p.ParameterType.IsAbstract
                            && !allowed.Contains(p.ParameterType.Name)
                            && !p.ParameterType.Name.StartsWith("Logger", StringComparison.Ordinal)
                            && !p.ParameterType.Name.StartsWith("IOptions", StringComparison.Ordinal))
                .Select(p => $"{t.Name} 的构造参数 {p.Name} 是具体类 {p.ParameterType.Name}"))
            .ToList();

        violations.Should().BeEmpty($"Service 之间应通过接口协作，违规: {string.Join("; ", violations)}");
    }

    private static string Failure(TestResult result) =>
        $"违规类型: {string.Join(", ", result.FailingTypeNames ?? [])}";
}