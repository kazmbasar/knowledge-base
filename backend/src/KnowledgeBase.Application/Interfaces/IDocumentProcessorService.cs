using KnowledgeBase.Domain.Enums;

namespace KnowledgeBase.Application.Interfaces;

public interface IDocumentProcessorService
{
    Task<string> ExtractTextAsync(Stream fileStream, DocumentType documentType, CancellationToken cancellationToken = default);
    IEnumerable<string> SplitIntoChunks(string text, int chunkSize = 500, int overlap = 100);
}
