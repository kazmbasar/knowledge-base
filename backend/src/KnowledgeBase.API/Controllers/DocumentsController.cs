using KnowledgeBase.Application.DTOs;
using KnowledgeBase.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBase.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _documentService;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(IDocumentService documentService, ILogger<DocumentsController> logger)
    {
        _documentService = documentService;
        _logger = logger;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No file uploaded" });

        var allowedExtensions = new[] { ".pdf", ".docx", ".txt" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        if (!allowedExtensions.Contains(extension))
            return BadRequest(new { error = "File type not supported. Allowed types: PDF, DOCX, TXT" });

        try
        {
            using var stream = file.OpenReadStream();
            var uploadDto = new DocumentUploadDto(file.FileName, file.ContentType, stream);
            var result = await _documentService.UploadDocumentAsync(uploadDto, cancellationToken);
            
            _logger.LogInformation("Document uploaded: {FileName}", file.FileName);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload document: {FileName}", file.FileName);
            return StatusCode(500, new { error = "Failed to upload document" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _documentService.GetAllDocumentsAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _documentService.GetDocumentByIdAsync(id, cancellationToken);
        
        if (result == null)
            return NotFound(new { error = "Document not found" });
            
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _documentService.DeleteDocumentAsync(id, cancellationToken);
        
        if (!deleted)
            return NotFound(new { error = "Document not found" });
            
        _logger.LogInformation("Document deleted: {DocumentId}", id);
        return NoContent();
    }
}
