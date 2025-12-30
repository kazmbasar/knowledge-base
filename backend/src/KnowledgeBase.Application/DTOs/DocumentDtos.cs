namespace KnowledgeBase.Application.DTOs;

public record DocumentDto(
    Guid Id,
    string FileName,
    string OriginalFileName,
    string Type,
    long FileSize,
    bool IsProcessed,
    int ChunkCount,
    DateTime CreatedAt
);

public record DocumentUploadDto(
    string FileName,
    string ContentType,
    Stream FileStream
);

public record DocumentListDto(
    IEnumerable<DocumentDto> Documents,
    int TotalCount
);
