using System.Text.Json.Serialization;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;

[Serializable]
public sealed class GoogleAuthentication
{
    private string clientId = string.Empty;

    [JsonPropertyName("ClientId")]
    public string ClientId
    {
        get => clientId;
        set => clientId = value;
    }
}
