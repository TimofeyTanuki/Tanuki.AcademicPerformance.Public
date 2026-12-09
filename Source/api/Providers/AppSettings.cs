using Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;

namespace Tanuki.AcademicPerformance.WebAPI.Providers;

public sealed class AppSettings
{
    private Database database = null!;
    private JwtAuthentication jwtAuthentication = null!;
    private GoogleAuthentication googleAuthentication = null!;
    private RabbitMq rabbitMq = new();
    private Smtp smtp = new();
    private Llm llm = new();

    public Database Database
    {
        get => database;
        set => database = value;
    }

    public JwtAuthentication JwtAuthentication
    {
        get => jwtAuthentication;
        set => jwtAuthentication = value;
    }

    public GoogleAuthentication GoogleAuthentication
    {
        get => googleAuthentication;
        set => googleAuthentication = value;
    }

    public RabbitMq RabbitMq
    {
        get => rabbitMq;
        set => rabbitMq = value;
    }

    public Smtp Smtp
    {
        get => smtp;
        set => smtp = value;
    }

    public Llm Llm
    {
        get => llm;
        set => llm = value;
    }
}
