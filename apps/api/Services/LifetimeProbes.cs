namespace MesApi.Services;

//三个接口内容一样，只是为了能分别注册三种生命周期
public interface ISingletonProbe { Guid Id { get; } }
public interface IScopedProbe { Guid Id { get; } }
public interface ITransientProbe { Guid Id { get; } }


public sealed class SingletonProbe : ISingletonProbe
{
    public Guid Id { get; } = Guid.NewGuid();
}
public sealed class ScopedProbe : IScopedProbe
{
    public Guid Id { get; } = Guid.NewGuid();
}
public sealed class TransientProbe : ITransientProbe
{
    public Guid Id { get; } = Guid.NewGuid();
}