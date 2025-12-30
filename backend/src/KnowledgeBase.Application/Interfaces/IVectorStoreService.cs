using KnowledgeBase.Domain.Entities;

namespace KnowledgeBase.Application.Interfaces;

public interface IVectorStoreService
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task StoreChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken = default);
    Task<IEnumerable<(DocumentChunk Chunk, double Score)>> SearchSimilarChunksAsync(string query, int topK = 5, CancellationToken cancellationToken = default);
    Task DeleteChunksByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken = default);
}
