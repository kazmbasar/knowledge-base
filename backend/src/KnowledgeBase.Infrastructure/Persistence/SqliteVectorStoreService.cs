using System.Text.Json;
using KnowledgeBase.Application.Interfaces;
using KnowledgeBase.Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace KnowledgeBase.Infrastructure.Persistence;

public class SqliteVectorStoreService : IVectorStoreService
{
    private readonly string _connectionString;
    private readonly IEmbeddingService _embeddingService;
    private readonly ILogger<SqliteVectorStoreService> _logger;

    public SqliteVectorStoreService(
        string connectionString,
        IEmbeddingService embeddingService,
        ILogger<SqliteVectorStoreService>? logger = null)
    {
        _connectionString = connectionString;
        _embeddingService = embeddingService;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<SqliteVectorStoreService>.Instance;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Documents (
                Id TEXT PRIMARY KEY,
                FileName TEXT NOT NULL,
                OriginalFileName TEXT NOT NULL,
                Type INTEGER NOT NULL,
                FileSize INTEGER NOT NULL,
                FilePath TEXT NOT NULL,
                IsProcessed INTEGER NOT NULL DEFAULT 0,
                ChunkCount INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT
            );

            CREATE TABLE IF NOT EXISTS DocumentChunks (
                Id TEXT PRIMARY KEY,
                DocumentId TEXT NOT NULL,
                ChunkIndex INTEGER NOT NULL,
                Content TEXT NOT NULL,
                Metadata TEXT,
                Embedding TEXT,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT,
                FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS ChatMessages (
                Id TEXT PRIMARY KEY,
                SessionId TEXT NOT NULL,
                IsUserMessage INTEGER NOT NULL,
                Content TEXT NOT NULL,
                SourceDocuments TEXT,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT
            );

            CREATE INDEX IF NOT EXISTS idx_chunks_document ON DocumentChunks(DocumentId);
            CREATE INDEX IF NOT EXISTS idx_chat_session ON ChatMessages(SessionId);
        ";

        await command.ExecuteNonQueryAsync(cancellationToken);
        _logger.LogInformation("Database initialized successfully");
    }

    public async Task StoreChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var chunk in chunks)
        {
            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO DocumentChunks (Id, DocumentId, ChunkIndex, Content, Metadata, Embedding, CreatedAt)
                VALUES (@Id, @DocumentId, @ChunkIndex, @Content, @Metadata, @Embedding, @CreatedAt)
            ";

            command.Parameters.AddWithValue("@Id", chunk.Id.ToString());
            command.Parameters.AddWithValue("@DocumentId", chunk.DocumentId.ToString());
            command.Parameters.AddWithValue("@ChunkIndex", chunk.ChunkIndex);
            command.Parameters.AddWithValue("@Content", chunk.Content);
            command.Parameters.AddWithValue("@Metadata", chunk.Metadata ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@Embedding", chunk.Embedding != null ? JsonSerializer.Serialize(chunk.Embedding) : DBNull.Value);
            command.Parameters.AddWithValue("@CreatedAt", chunk.CreatedAt.ToString("O"));

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    public async Task<IEnumerable<(DocumentChunk Chunk, double Score)>> SearchSimilarChunksAsync(
        string query, int topK = 5, CancellationToken cancellationToken = default)
    {
        var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(query, cancellationToken);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT dc.Id, dc.DocumentId, dc.ChunkIndex, dc.Content, dc.Metadata, dc.Embedding, dc.CreatedAt,
                   d.FileName, d.OriginalFileName
            FROM DocumentChunks dc
            JOIN Documents d ON dc.DocumentId = d.Id
            WHERE dc.Embedding IS NOT NULL
        ";

        var results = new List<(DocumentChunk Chunk, double Score, string FileName)>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var embeddingJson = reader.GetString(5);
            var embedding = JsonSerializer.Deserialize<float[]>(embeddingJson);
            
            if (embedding == null) continue;

            var score = CosineSimilarity(queryEmbedding, embedding);

            var chunk = new DocumentChunk
            {
                Id = Guid.Parse(reader.GetString(0)),
                DocumentId = Guid.Parse(reader.GetString(1)),
                ChunkIndex = reader.GetInt32(2),
                Content = reader.GetString(3),
                Metadata = reader.IsDBNull(4) ? null : reader.GetString(4),
                Embedding = embedding,
                CreatedAt = DateTime.Parse(reader.GetString(6))
            };

            results.Add((chunk, score, reader.GetString(7)));
        }

        return results
            .OrderByDescending(r => r.Score)
            .Take(topK)
            .Select(r => (r.Chunk, r.Score));
    }

    public async Task DeleteChunksByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM DocumentChunks WHERE DocumentId = @DocumentId";
        command.Parameters.AddWithValue("@DocumentId", documentId.ToString());

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
            return 0;

        double dotProduct = 0;
        double normA = 0;
        double normB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        return dotProduct / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }
}
