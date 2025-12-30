using KnowledgeBase.Application.DTOs;

namespace KnowledgeBase.Application.Interfaces;

public interface IDocumentService
{
    Task<DocumentDto> UploadDocumentAsync(DocumentUploadDto uploadDto, CancellationToken cancellationToken = default);
    Task<DocumentListDto> GetAllDocumentsAsync(CancellationToken cancellationToken = default);
    Task<DocumentDto?> GetDocumentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DeleteDocumentAsync(Guid id, CancellationToken cancellationToken = default);
    Task ProcessDocumentAsync(Guid id, CancellationToken cancellationToken = default);
}
