using KnowledgeBase.Domain.Common;

namespace KnowledgeBase.Domain.Entities;

public class DocumentChunk : BaseEntity
{
    public Guid DocumentId { get; set; }
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Metadata { get; set; }
    public float[]? Embedding { get; set; }
    
    public virtual Document? Document { get; set; }
}
