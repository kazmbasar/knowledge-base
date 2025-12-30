using KnowledgeBase.Domain.Common;

namespace KnowledgeBase.Domain.Entities;

public class ChatMessage : BaseEntity
{
    public string SessionId { get; set; } = string.Empty;
    public bool IsUserMessage { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? SourceDocuments { get; set; }
}
