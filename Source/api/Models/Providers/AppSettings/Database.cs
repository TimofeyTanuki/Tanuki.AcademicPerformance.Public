using System.Text.Json.Serialization;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;

[Serializable]
public sealed class Database
{
    private string tablePrefix = string.Empty;
    private string connectionString = string.Empty;

    [JsonPropertyName("Server")]
    public string? Server { get; set; }

    [JsonPropertyName("Port")]
    public ushort? Port { get; set; }

    [JsonPropertyName("Database")]
    public string? DatabaseName { get; set; }

    [JsonPropertyName("UserId")]
    public string? UserId { get; set; }

    [JsonPropertyName("Password")]
    public string? Password { get; set; }

    [JsonPropertyName("TablePrefix")]
    public string TablePrefix
    {
        get => tablePrefix;
        set => tablePrefix = value;
    }

    [JsonPropertyName("ConnectionString")]
    public string ConnectionString
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                if (!string.IsNullOrWhiteSpace(Server) || Port.HasValue || !string.IsNullOrWhiteSpace(DatabaseName) || !string.IsNullOrWhiteSpace(UserId) || !string.IsNullOrWhiteSpace(Password))
                {
                    MySqlConnector.MySqlConnectionStringBuilder builder = new(connectionString);
                    if (!string.IsNullOrWhiteSpace(Server)) builder.Server = Server;
                    if (Port.HasValue) builder.Port = (uint)Port.Value;
                    if (!string.IsNullOrWhiteSpace(DatabaseName)) builder.Database = DatabaseName;
                    if (!string.IsNullOrWhiteSpace(UserId)) builder.UserID = UserId;
                    if (!string.IsNullOrWhiteSpace(Password)) builder.Password = Password;
                    return builder.ConnectionString;
                }
                return connectionString;
            }

            if (!string.IsNullOrWhiteSpace(Server))
            {
                MySqlConnector.MySqlConnectionStringBuilder builder = new()
                {
                    Server = Server,
                    Port = (uint)(Port ?? 3306),
                    Database = DatabaseName ?? string.Empty,
                    UserID = UserId ?? string.Empty,
                    Password = Password ?? string.Empty,
                    AllowZeroDateTime = true,
                    ConvertZeroDateTime = true
                };
                return builder.ConnectionString;
            }

            return connectionString;
        }
        set => connectionString = value;
    }
}
