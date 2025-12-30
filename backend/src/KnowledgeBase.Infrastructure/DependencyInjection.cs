using KnowledgeBase.Application.Interfaces;
using KnowledgeBase.Infrastructure.Services;
using KnowledgeBase.Infrastructure.AI;
using KnowledgeBase.Infrastructure.DocumentProcessing;
using KnowledgeBase.Infrastructure.FileStorage;
using KnowledgeBase.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KnowledgeBase.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string ollamaBaseUrl = "http://localhost:11434",
        string embeddingModel = "nomic-embed-text",
        string groqApiKey = "",
        string groqModel = "llama-3.3-70b-versatile",
        string connectionString = "Data Source=knowledge_base.db")
    {
        // HTTP Client for Ollama (embeddings only)
        services.AddHttpClient("Ollama", client =>
        {
            client.BaseAddress = new Uri(ollamaBaseUrl);
            client.Timeout = TimeSpan.FromMinutes(5);
        });

        // HTTP Client for Groq (chat)
        services.AddHttpClient("Groq", client =>
        {
            client.BaseAddress = new Uri("https://api.groq.com");
            client.Timeout = TimeSpan.FromMinutes(2);
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {groqApiKey}");
        });

        // File Storage
        services.AddSingleton<IFileStorageService>(sp => 
            new LocalFileStorageService("uploads"));

        // Document Processing
        services.AddSingleton<IDocumentProcessorService, DocumentProcessorService>();

        // Ollama Embedding Service (local)
        services.AddSingleton(sp =>
        {
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var logger = sp.GetService<ILogger<OllamaEmbeddingService>>();
            return new OllamaEmbeddingService(httpClientFactory.CreateClient("Ollama"), embeddingModel, logger);
        });

        services.AddSingleton<IEmbeddingService>(sp => sp.GetRequiredService<OllamaEmbeddingService>());

        // Groq Chat Service (cloud)
        services.AddSingleton(sp =>
        {
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var logger = sp.GetService<ILogger<GroqChatService>>();
            return new GroqChatService(httpClientFactory.CreateClient("Groq"), groqModel, logger);
        });

        // Vector Store
        services.AddSingleton<IVectorStoreService>(sp =>
        {
            var embeddingService = sp.GetRequiredService<IEmbeddingService>();
            var logger = sp.GetService<ILogger<SqliteVectorStoreService>>();
            return new SqliteVectorStoreService(connectionString, embeddingService, logger);
        });

        // Application Services
        services.AddScoped<IDocumentService>(sp =>
        {
            var fileStorage = sp.GetRequiredService<IFileStorageService>();
            var documentProcessor = sp.GetRequiredService<IDocumentProcessorService>();
            var embeddingService = sp.GetRequiredService<IEmbeddingService>();
            var vectorStore = sp.GetRequiredService<IVectorStoreService>();
            var logger = sp.GetService<ILogger<DocumentService>>();
            return new DocumentService(fileStorage, documentProcessor, embeddingService, vectorStore, connectionString, logger);
        });

        services.AddScoped<IChatService>(sp =>
        {
            var vectorStore = sp.GetRequiredService<IVectorStoreService>();
            var groqChat = sp.GetRequiredService<GroqChatService>();
            var logger = sp.GetService<ILogger<ChatService>>();
            return new ChatService(vectorStore, groqChat, connectionString, logger);
        });

        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        var vectorStore = services.GetRequiredService<IVectorStoreService>();
        await vectorStore.InitializeAsync();
    }
}
