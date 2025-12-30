using System.Text.Json;
using KnowledgeBase.Application.DTOs;
using KnowledgeBase.Application.Interfaces;
using KnowledgeBase.Domain.Entities;
using KnowledgeBase.Infrastructure.AI;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace KnowledgeBase.Infrastructure.Services;

public class ChatService : IChatService
{
    private readonly IVectorStoreService _vectorStore;
    private readonly GroqChatService _groqChat;
    private readonly string _connectionString;
    private readonly ILogger<ChatService> _logger;

    private const string SystemPrompt = @"Sen bir kurumsal bilgi bankası asistanısın. Aşağıdaki bağlam bilgilerini kullanarak soruyu yanıtla.
Cevabı sadece verilen bağlamdan üret. Eğer bağlamda bilgi yoksa, bunu açıkça belirt ve 'Bu konuda bilgi bulamadım' de.
Cevabın Türkçe olmalı. Profesyonel ve yardımsever bir ton kullan.

## Bağlam:
{context}";

    public ChatService(
        IVectorStoreService vectorStore,
        GroqChatService groqChat,
        string connectionString,
        ILogger<ChatService>? logger = null)
    {
        _vectorStore = vectorStore;
        _groqChat = groqChat;
        _connectionString = connectionString;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<ChatService>.Instance;
    }

    public async Task<ChatResponseDto> SendMessageAsync(ChatRequestDto request, CancellationToken cancellationToken = default)
    {
        var sessionId = request.SessionId ?? Guid.NewGuid().ToString();

        // Save user message
        await SaveMessageAsync(new ChatMessage
        {
            SessionId = sessionId,
            IsUserMessage = true,
            Content = request.Message
        }, cancellationToken);

        // Search for relevant chunks
        var relevantChunks = await _vectorStore.SearchSimilarChunksAsync(request.Message, 5, cancellationToken);
        var chunksList = relevantChunks.ToList();

        // Build context from chunks
        var context = string.Join("\n\n---\n\n", chunksList.Select(c => c.Chunk.Content));
        var systemPromptWithContext = SystemPrompt.Replace("{context}", context);

        // Generate AI response
        var aiResponse = await _groqChat.GenerateResponseAsync(systemPromptWithContext, request.Message, cancellationToken);

        // Build source references
        var sources = await GetSourceReferencesAsync(chunksList, cancellationToken);

        // Save AI message
        await SaveMessageAsync(new ChatMessage
        {
            SessionId = sessionId,
            IsUserMessage = false,
            Content = aiResponse,
            SourceDocuments = JsonSerializer.Serialize(sources)
        }, cancellationToken);

        return new ChatResponseDto(aiResponse, sessionId, sources);
    }

    public async Task<ChatHistoryDto> GetChatHistoryAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var messages = new List<ChatMessageDto>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM ChatMessages WHERE SessionId = @SessionId ORDER BY CreatedAt";
        command.Parameters.AddWithValue("@SessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var sourcesJson = reader.IsDBNull(4) ? null : reader.GetString(4);
            var sources = sourcesJson != null 
                ? JsonSerializer.Deserialize<IEnumerable<SourceReferenceDto>>(sourcesJson) 
                : null;

            messages.Add(new ChatMessageDto(
                Guid.Parse(reader.GetString(0)),
                reader.GetInt32(2) == 1,
                reader.GetString(3),
                DateTime.Parse(reader.GetString(5)),
                sources
            ));
        }

        return new ChatHistoryDto(sessionId, messages);
    }

    public async Task ClearChatHistoryAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM ChatMessages WHERE SessionId = @SessionId";
        command.Parameters.AddWithValue("@SessionId", sessionId);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task SaveMessageAsync(ChatMessage message, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO ChatMessages (Id, SessionId, IsUserMessage, Content, SourceDocuments, CreatedAt)
            VALUES (@Id, @SessionId, @IsUserMessage, @Content, @SourceDocuments, @CreatedAt)
        ";

        command.Parameters.AddWithValue("@Id", message.Id.ToString());
        command.Parameters.AddWithValue("@SessionId", message.SessionId);
        command.Parameters.AddWithValue("@IsUserMessage", message.IsUserMessage ? 1 : 0);
        command.Parameters.AddWithValue("@Content", message.Content);
        command.Parameters.AddWithValue("@SourceDocuments", message.SourceDocuments ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@CreatedAt", message.CreatedAt.ToString("O"));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<IEnumerable<SourceReferenceDto>> GetSourceReferencesAsync(
        List<(Domain.Entities.DocumentChunk Chunk, double Score)> chunks,
        CancellationToken cancellationToken)
    {
        var sources = new List<SourceReferenceDto>();
        var seenDocuments = new HashSet<Guid>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var (chunk, score) in chunks)
        {
            if (seenDocuments.Contains(chunk.DocumentId)) continue;
            seenDocuments.Add(chunk.DocumentId);

            var command = connection.CreateCommand();
            command.CommandText = "SELECT OriginalFileName FROM Documents WHERE Id = @Id";
            command.Parameters.AddWithValue("@Id", chunk.DocumentId.ToString());

            var fileName = await command.ExecuteScalarAsync(cancellationToken) as string ?? "Unknown";
            
            sources.Add(new SourceReferenceDto(
                chunk.DocumentId,
                fileName,
                chunk.Content.Length > 200 ? chunk.Content[..200] + "..." : chunk.Content,
                Math.Round(score, 4)
            ));
        }

        return sources;
    }
}
