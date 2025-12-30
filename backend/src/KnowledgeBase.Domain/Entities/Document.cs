using KnowledgeBase.Domain.Common;
using KnowledgeBase.Domain.Enums;

namespace KnowledgeBase.Domain.Entities;

public class Document : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public DocumentType Type { get; set; }
    public long FileSize { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public bool IsProcessed { get; set; }
    public int ChunkCount { get; set; }
    
    public virtual ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();
}
