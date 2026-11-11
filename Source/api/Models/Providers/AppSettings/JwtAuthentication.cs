using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;

[Serializable]
public sealed class JwtAuthentication
{
    private SymmetricSecurityKey symmetricSecurityKey = null!;
    private string issuer = string.Empty;
    private string audience = string.Empty;
    private ushort lifetime = 15;

    [JsonPropertyName("Key")]
    public string Key
    {
        get => Encoding.UTF8.GetString(symmetricSecurityKey.Key);
        set => symmetricSecurityKey = new(Encoding.UTF8.GetBytes(value));
    }

    [JsonPropertyName("Issuer")]
    public string Issuer
    {
        get => issuer;
        set => issuer = value;
    }

    [JsonPropertyName("Audience")]
    public string Audience
    {
        get => audience;
        set => audience = value;
    }

    [JsonPropertyName("Lifetime")]
    public ushort Lifetime
    {
        get => lifetime;
        set => lifetime = value;
    }

    [JsonIgnore]
    public SymmetricSecurityKey SymmetricSecurityKey => symmetricSecurityKey;
}
