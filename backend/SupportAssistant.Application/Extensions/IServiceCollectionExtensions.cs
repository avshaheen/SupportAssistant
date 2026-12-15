using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector.EntityFrameworkCore;
using SupportAssistant.Application.Configurations;
using SupportAssistant.Application.Services;
using SupportAssistant.DataAccess;

namespace SupportAssistant.Application.Extensions;

/// <summary>All dependency-injection registrations, grouped so Program.cs stays short.</summary>
public static class IServiceCollectionExtensions
{
    /// <summary>Reads the Ollama, KnowledgeBase and Chat sections of appsettings.json (and checks them at startup).</summary>
    public static IServiceCollection AddConfigs(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OllamaConfigs>()
            .Bind(configuration.GetSection(OllamaConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<KnowledgeBaseConfigs>()
            .Bind(configuration.GetSection(KnowledgeBaseConfigs.SectionName))
            .ValidateDataAnnotations()
            .Validate(c => c.ChunkOverlapWords < c.ChunkSizeWords, "KnowledgeBase:ChunkOverlapWords must be smaller than ChunkSizeWords.")
            .ValidateOnStart();

        services.AddOptions<ChatConfigs>()
            .Bind(configuration.GetSection(ChatConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>PostgreSQL + pgvector through EF Core.</summary>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is missing in appsettings.Development.json.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.UseVector()));

        return services;
    }

    /// <summary>Our own services. Each interface is mapped to the class that implements it.</summary>
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        // HttpClient used to talk to Ollama
        services.AddHttpClient(OllamaConfigs.HttpClientName, (serviceProvider, client) =>
        {
            var configs = serviceProvider.GetRequiredService<IOptions<OllamaConfigs>>().Value;
            client.BaseAddress = new Uri(configs.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(configs.TimeoutSeconds);
        });

        // Helpers
        services.AddScoped<IAiService, OllamaAiService>();
        services.AddScoped<ITextChunkerService, TextChunkerService>();

        // Features
        services.AddScoped<IArticleService, ArticleService>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<ITicketService, TicketService>();

        return services;
    }
}
