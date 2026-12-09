using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using RabbitMQ.Client;
using System.Text;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;
using Tanuki.AcademicPerformance.WebAPI.Providers;
using Tanuki.AcademicPerformance.WebAPI.Services;

namespace Tanuki.AcademicPerformance.WebAPI;

public sealed class Program
{
    private static async Task Prepare(IServiceScope serviceScope)
    {
        DatabaseContext databaseContext = serviceScope.ServiceProvider.GetRequiredService<DatabaseContext>();
        ILogger logger = serviceScope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        AppSettings appSettings = serviceScope.ServiceProvider.GetRequiredService<AppSettings>();

        DateTime utcNow = DateTime.UtcNow;

        databaseContext.Database.Migrate();

        User? firstUser = databaseContext.Users.OrderBy(x => x.Id).FirstOrDefault();
        if (firstUser is not null && firstUser.Role != UserRole.Administrator)
        {
            firstUser.Role = UserRole.Administrator;
            databaseContext.SaveChanges();
            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("Пользователь {Login} (ID: {Id}) назначен Администратором.", firstUser.Login, firstUser.Id);
        }

        RabbitMq rabbitSettings = appSettings.RabbitMq;

        if (!rabbitSettings.Enabled)
        {
            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("Интеграция с RabbitMQ отключена в настройках (Settings:RabbitMq:Enabled = false).");
        }
        else
        {
            try
            {
                if (logger.IsEnabled(LogLevel.Information))
                    logger.LogInformation("Проверка подключения к RabbitMQ ({Host}:{Port})...", rabbitSettings.Hostname, rabbitSettings.Port);

                ConnectionFactory factory = new()
                {
                    HostName = rabbitSettings.Hostname,
                    Port = rabbitSettings.Port,
                    UserName = rabbitSettings.Username,
                    Password = rabbitSettings.Password,
                    VirtualHost = rabbitSettings.VirtualHost,
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };

                await using IConnection connection = await factory.CreateConnectionAsync();
                await using IChannel channel = await connection.CreateChannelAsync();

                await channel.QueueDeclarePassiveAsync(RabbitMqEmailPublisher.QueueName);

                if (logger.IsEnabled(LogLevel.Information))
                    logger.LogInformation("Подключение к RabbitMQ успешно установлено. Очередь '{Queue}' проверена.", RabbitMqEmailPublisher.QueueName);
            }
            catch (RabbitMQ.Client.Exceptions.OperationInterruptedException ex) when (ex.ShutdownReason?.ReplyCode == 404)
            {

                try
                {
                    ConnectionFactory factory = new()
                    {
                        HostName = rabbitSettings.Hostname,
                        Port = rabbitSettings.Port,
                        UserName = rabbitSettings.Username,
                        Password = rabbitSettings.Password,
                        VirtualHost = rabbitSettings.VirtualHost
                    };
                    await using IConnection connection = await factory.CreateConnectionAsync();
                    await using IChannel channel = await connection.CreateChannelAsync();
                    await channel.QueueDeclareAsync(
                        queue: RabbitMqEmailPublisher.QueueName,
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        arguments: null
                    );

                    if (logger.IsEnabled(LogLevel.Information))
                        logger.LogInformation("Подключение к RabbitMQ успешно. Очередь '{Queue}' создана.", RabbitMqEmailPublisher.QueueName);
                }
                catch (Exception createEx)
                {
                    if (logger.IsEnabled(LogLevel.Warning))
                        logger.LogWarning(createEx, "Не удалось создать очередь '{Queue}' в RabbitMQ.", RabbitMqEmailPublisher.QueueName);
                }
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Warning))
                    logger.LogWarning("RabbitMQ недоступен ({Host}:{Port}): {Message}", rabbitSettings.Hostname, rabbitSettings.Port, ex.Message);
            }
        }

    }

    public static async Task Main(params string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            });

        builder.Services.AddRouting(options => options.LowercaseUrls = true);

        builder.Services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme()
            {
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "Bearer"
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        bool enforceHttps = builder.Configuration.GetValue<bool?>("EnforceHttps") ?? builder.Configuration.GetValue<bool?>("Settings:EnforceHttps") ?? false;

        if (enforceHttps)
        {
            builder.WebHost.UseKestrel(options =>
            {
                options.ConfigureEndpointDefaults(listenOptions =>
                {
                    listenOptions.UseHttps();
                });
            });
        }

        AppSettings? appSettingsProvider = builder.Configuration.GetRequiredSection("Settings").Get<AppSettings>();

        if (appSettingsProvider is null)
            throw new KeyNotFoundException(nameof(appSettingsProvider));

        builder.Services.AddSingleton(appSettingsProvider);
        builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        builder.Services.AddSingleton<ITokenGenerator, UTF8AlphabetTokenGenerator>();

        builder.Services.AddSingleton<IEmailPublisher, RabbitMqEmailPublisher>();
        builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
        builder.Services.AddHttpClient<ILlmChatService, LlmChatService>(client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        if (appSettingsProvider.RabbitMq.Enabled)
        {
            builder.Services.AddHostedService<EmailConsumerBackgroundService>();
        }

        string databaseConnectionString = appSettingsProvider.Database.ConnectionString;

        builder.Services.AddDbContext<DatabaseContext>(
            dbContextOptions =>
                dbContextOptions.UseMySql(
                    databaseConnectionString,
                    ServerVersion.AutoDetect(databaseConnectionString),
                    mySqlOptions => mySqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
                )
        );

        JwtAuthentication jwtAuthenticationSettings = appSettingsProvider.JwtAuthentication;

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(
                options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters()
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtAuthenticationSettings.Issuer,
                        ValidAudience = jwtAuthenticationSettings.Audience,
                        IssuerSigningKey = jwtAuthenticationSettings.SymmetricSecurityKey,
                        RoleClaimType = System.Security.Claims.ClaimTypes.Role
                    };
                }
            );

        builder.Services.AddAuthorization();

        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy
                    .SetIsOriginAllowed(_ => true)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        WebApplication app = builder.Build();

        DateTime utcNow = DateTime.UtcNow;

        await Prepare(app.Services.CreateScope());

        if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("EnableSwagger"))
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseCors();

        if (enforceHttps)
            app.UseHttpsRedirection();

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();

        await app.RunAsync();
    }
}
