using System.Text.Json.Serialization;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;

[Serializable]
public sealed class Smtp
{
    private string host = "localhost";
    private ushort port = 587;
    private string username = string.Empty;
    private string password = string.Empty;
    private string fromAddress = string.Empty;
    private string fromName = "Tanuki Academic Performance";
    private bool useSsl = true;

    [JsonPropertyName("Host")]
    public string Host
    {
        get => host;
        set => host = value;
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

    [JsonPropertyName("FromAddress")]
    public string FromAddress
    {
        get => fromAddress;
        set => fromAddress = value;
    }

    [JsonPropertyName("FromName")]
    public string FromName
    {
        get => fromName;
        set => fromName = value;
    }

    [JsonPropertyName("UseSsl")]
    public bool UseSsl
    {
        get => useSsl;
        set => useSsl = value;
    }
}
