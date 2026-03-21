using System.Net.Mime;
using LocalMind.Modules.Documents.Application;
using Microsoft.AspNetCore.Mvc;

namespace LocalMind.Api.Controllers;

[ApiController]
[Route("api/v1/documents")]
public sealed class DocumentsController(IDocumentService documentService) : ControllerBase
{
    private const string GetDocumentByIdRouteName = "GetDocumentById";

    [HttpPost]
    [ProducesResponseType(typeof(DocumentUploadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DocumentUploadResponse>> UploadAsync(
        [FromForm] UploadDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.File is null || request.File.Length == 0)
        {
            ModelState.AddModelError(nameof(request.File), "A non-empty file is required.");
            return ValidationProblem(ModelState);
        }

        await using var stream = request.File.OpenReadStream();
        var contentType = string.IsNullOrWhiteSpace(request.File.ContentType)
            ? MediaTypeNames.Application.Octet
            : request.File.ContentType;

        try
        {
            var response = await documentService.UploadAsync(
                new UploadDocumentCommand(request.File.FileName, contentType, request.File.Length, stream),
                cancellationToken);

            return CreatedAtRoute(GetDocumentByIdRouteName, new { documentId = response.DocumentId }, response);
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(nameof(request.File), exception.Message);
            return ValidationProblem(ModelState);
        }
    }

    [HttpGet("{documentId:guid}", Name = GetDocumentByIdRouteName)]
    [ProducesResponseType(typeof(DocumentDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DocumentDetailsResponse>> GetByIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await documentService.GetByIdAsync(documentId, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }
}

public sealed class UploadDocumentRequest
{
    public IFormFile? File { get; init; }
}
