using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using KnowledgeBase.Application.Interfaces;
using UglyToad.PdfPig;
using DocType = KnowledgeBase.Domain.Enums.DocumentType;

namespace KnowledgeBase.Infrastructure.DocumentProcessing;

public class DocumentProcessorService : IDocumentProcessorService
{
    public async Task<string> ExtractTextAsync(Stream fileStream, DocType documentType, CancellationToken cancellationToken = default)
    {
        return documentType switch
        {
            DocType.Pdf => await ExtractFromPdfAsync(fileStream, cancellationToken),
            DocType.Docx => await ExtractFromDocxAsync(fileStream, cancellationToken),
            DocType.Txt => await ExtractFromTxtAsync(fileStream, cancellationToken),
            _ => throw new NotSupportedException($"Document type {documentType} is not supported")
        };
    }

    public IEnumerable<string> SplitIntoChunks(string text, int chunkSize = 500, int overlap = 100)
    {
        if (string.IsNullOrWhiteSpace(text))
            yield break;

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        if (words.Length <= chunkSize)
        {
            yield return text;
            yield break;
        }

        var currentIndex = 0;
        while (currentIndex < words.Length)
        {
            var endIndex = Math.Min(currentIndex + chunkSize, words.Length);
            var chunk = string.Join(" ", words[currentIndex..endIndex]);
            yield return chunk;

            currentIndex += chunkSize - overlap;
            if (currentIndex + overlap >= words.Length)
                break;
        }
    }

    private async Task<string> ExtractFromPdfAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        await fileStream.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;

        using var document = PdfDocument.Open(memoryStream);
        var textBuilder = new StringBuilder();

        foreach (var page in document.GetPages())
        {
            textBuilder.AppendLine(page.Text);
        }

        return textBuilder.ToString();
    }

    private async Task<string> ExtractFromDocxAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        await fileStream.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;

        using var wordDocument = WordprocessingDocument.Open(memoryStream, false);
        var body = wordDocument.MainDocumentPart?.Document?.Body;
        
        if (body == null)
            return string.Empty;

        var textBuilder = new StringBuilder();
        foreach (var paragraph in body.Elements<Paragraph>())
        {
            textBuilder.AppendLine(paragraph.InnerText);
        }

        return textBuilder.ToString();
    }

    private async Task<string> ExtractFromTxtAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(fileStream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
