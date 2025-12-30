namespace KnowledgeBase.Application.DTOs;

public record ChatRequestDto(
    string Message,
    string? SessionId = null
);

public record ChatResponseDto(
    string Response,
    string SessionId,
    IEnumerable<SourceReferenceDto> Sources
);

public record SourceReferenceDto(
    Guid DocumentId,
    string FileName,
    string Excerpt,
    double RelevanceScore
);

public record ChatHistoryDto(
    string SessionId,
    IEnumerable<ChatMessageDto> Messages
);

public record ChatMessageDto(
    Guid Id,
    bool IsUserMessage,
    string Content,
    DateTime CreatedAt,
    IEnumerable<SourceReferenceDto>? Sources = null
);
