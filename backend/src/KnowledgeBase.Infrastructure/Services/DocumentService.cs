using System.Text.Json;
using KnowledgeBase.Application.DTOs;
using KnowledgeBase.Application.Interfaces;
using KnowledgeBase.Domain.Entities;
using KnowledgeBase.Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace KnowledgeBase.Infrastructure.Services;

public class DocumentService : IDocumentService
{
    private readonly IFileStorageService _fileStorage;
    private readonly IDocumentProcessorService _documentProcessor;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStoreService _vectorStore;
    private readonly string _connectionString;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(
        IFileStorageService fileStorage,
        IDocumentProcessorService documentProcessor,
        IEmbeddingService embeddingService,
        IVectorStoreService vectorStore,
        string connectionString,
        ILogger<DocumentService>? logger = null)
    {
        _fileStorage = fileStorage;
        _documentProcessor = documentProcessor;
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _connectionString = connectionString;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<DocumentService>.Instance;
    }

    public async Task<DocumentDto> UploadDocumentAsync(DocumentUploadDto uploadDto, CancellationToken cancellationToken = default)
    {
        var documentType = GetDocumentType(uploadDto.FileName);
        var filePath = await _fileStorage.SaveFileAsync(uploadDto.FileStream, uploadDto.FileName, cancellationToken);

        var document = new Document
        {
            FileName = Path.GetFileName(filePath),
            OriginalFileName = uploadDto.FileName,
            Type = documentType,
            FileSize = uploadDto.FileStream.Length,
            FilePath = filePath,
            IsProcessed = false,
            ChunkCount = 0
        };

        await SaveDocumentAsync(document, cancellationToken);

        // Process document asynchronously
        _ = Task.Run(() => ProcessDocumentAsync(document.Id, cancellationToken), cancellationToken);

        return ToDto(document);
    }

    public async Task<DocumentListDto> GetAllDocumentsAsync(CancellationToken cancellationToken = default)
    {
        var documents = new List<Document>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Documents ORDER BY CreatedAt DESC";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            documents.Add(ReadDocument(reader));
        }

        return new DocumentListDto(documents.Select(ToDto), documents.Count);
    }

    public async Task<DocumentDto?> GetDocumentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await GetDocumentAsync(id, cancellationToken);
        return document != null ? ToDto(document) : null;
    }

    public async Task<bool> DeleteDocumentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await GetDocumentAsync(id, cancellationToken);
        if (document == null) return false;

        await _fileStorage.DeleteFileAsync(document.FilePath, cancellationToken);
        await _vectorStore.DeleteChunksByDocumentIdAsync(id, cancellationToken);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Documents WHERE Id = @Id";
        command.Parameters.AddWithValue("@Id", id.ToString());

        await command.ExecuteNonQueryAsync(cancellationToken);
        return true;
    }

    public async Task ProcessDocumentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var document = await GetDocumentAsync(id, cancellationToken);
            if (document == null) return;

            using var fileStream = await _fileStorage.GetFileAsync(document.FilePath, cancellationToken);
            if (fileStream == null) return;

            var text = await _documentProcessor.ExtractTextAsync(fileStream, document.Type, cancellationToken);
            var textChunks = _documentProcessor.SplitIntoChunks(text).ToList();

            var documentChunks = new List<DocumentChunk>();
            for (int i = 0; i < textChunks.Count; i++)
            {
                var embedding = await _embeddingService.GenerateEmbeddingAsync(textChunks[i], cancellationToken);
                
                documentChunks.Add(new DocumentChunk
                {
                    DocumentId = document.Id,
                    ChunkIndex = i,
                    Content = textChunks[i],
                    Embedding = embedding,
                    Metadata = JsonSerializer.Serialize(new { PageIndex = i, DocumentName = document.OriginalFileName })
                });
            }

            await _vectorStore.StoreChunksAsync(documentChunks, cancellationToken);

            document.IsProcessed = true;
            document.ChunkCount = documentChunks.Count;
            document.UpdatedAt = DateTime.UtcNow;
            await UpdateDocumentAsync(document, cancellationToken);

            _logger.LogInformation("Document {DocumentId} processed successfully with {ChunkCount} chunks", id, documentChunks.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process document {DocumentId}", id);
        }
    }

    private async Task SaveDocumentAsync(Document document, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Documents (Id, FileName, OriginalFileName, Type, FileSize, FilePath, IsProcessed, ChunkCount, CreatedAt)
            VALUES (@Id, @FileName, @OriginalFileName, @Type, @FileSize, @FilePath, @IsProcessed, @ChunkCount, @CreatedAt)
        ";

        command.Parameters.AddWithValue("@Id", document.Id.ToString());
        command.Parameters.AddWithValue("@FileName", document.FileName);
        command.Parameters.AddWithValue("@OriginalFileName", document.OriginalFileName);
        command.Parameters.AddWithValue("@Type", (int)document.Type);
        command.Parameters.AddWithValue("@FileSize", document.FileSize);
        command.Parameters.AddWithValue("@FilePath", document.FilePath);
        command.Parameters.AddWithValue("@IsProcessed", document.IsProcessed ? 1 : 0);
        command.Parameters.AddWithValue("@ChunkCount", document.ChunkCount);
        command.Parameters.AddWithValue("@CreatedAt", document.CreatedAt.ToString("O"));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task UpdateDocumentAsync(Document document, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
            UPDATE Documents SET IsProcessed = @IsProcessed, ChunkCount = @ChunkCount, UpdatedAt = @UpdatedAt
            WHERE Id = @Id
        ";

        command.Parameters.AddWithValue("@Id", document.Id.ToString());
        command.Parameters.AddWithValue("@IsProcessed", document.IsProcessed ? 1 : 0);
        command.Parameters.AddWithValue("@ChunkCount", document.ChunkCount);
        command.Parameters.AddWithValue("@UpdatedAt", document.UpdatedAt?.ToString("O") ?? (object)DBNull.Value);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<Document?> GetDocumentAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Documents WHERE Id = @Id";
        command.Parameters.AddWithValue("@Id", id.ToString());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadDocument(reader) : null;
    }

    private static Document ReadDocument(SqliteDataReader reader)
    {
        return new Document
        {
            Id = Guid.Parse(reader.GetString(0)),
            FileName = reader.GetString(1),
            OriginalFileName = reader.GetString(2),
            Type = (DocumentType)reader.GetInt32(3),
            FileSize = reader.GetInt64(4),
            FilePath = reader.GetString(5),
            IsProcessed = reader.GetInt32(6) == 1,
            ChunkCount = reader.GetInt32(7),
            CreatedAt = DateTime.Parse(reader.GetString(8)),
            UpdatedAt = reader.IsDBNull(9) ? null : DateTime.Parse(reader.GetString(9))
        };
    }

    private static DocumentType GetDocumentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".pdf" => DocumentType.Pdf,
            ".docx" => DocumentType.Docx,
            ".txt" => DocumentType.Txt,
            _ => DocumentType.Unknown
        };
    }

    private static DocumentDto ToDto(Document document)
    {
        return new DocumentDto(
            document.Id,
            document.FileName,
            document.OriginalFileName,
            document.Type.ToString(),
            document.FileSize,
            document.IsProcessed,
            document.ChunkCount,
            document.CreatedAt
        );
    }
}
