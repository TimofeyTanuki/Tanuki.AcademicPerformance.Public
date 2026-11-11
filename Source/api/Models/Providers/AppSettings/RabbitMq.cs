using System.Text.Json.Serialization;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;

[Serializable]
public sealed class RabbitMq
{
    private bool enabled = true;
    private string hostname = "localhost";
    private ushort port = 5672;
    private string username = "guest";
    private string password = "guest";
    private string virtualHost = "/";

    [JsonPropertyName("Enabled")]
    public bool Enabled
    {
        get => enabled;
        set => enabled = value;
    }

    [JsonPropertyName("Hostname")]
    public string Hostname
    {
        get => hostname;
        set => hostname = value;
    }

    [JsonPropertyName("Port")]
    public ushort Port
    {
        get => port;
        set => port = value;
    }

    [JsonPropertyName("Username")]
    public string Username
    {
        get => username;
        set => username = value;
    }

    [JsonPropertyName("Password")]
    public string Password
    {
        get => password;
        set => password = value;
    }

    [JsonPropertyName("VirtualHost")]
    public string VirtualHost
    {
        get => virtualHost;
        set => virtualHost = value;
    }
}
