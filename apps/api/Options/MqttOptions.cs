namespace MesApi.Options;

/// <summary>
/// MQTT 连接配置。第 9 周真正接入时只需要加字段，不用改读取方式。
/// </summary>
public class MqttOptions
{
    public const string SectionName = "Mqtt";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1883;
    public string TopicPrefix { get; set; } = "mes";
    public string ClientId { get; set; } = "mes-api";
}