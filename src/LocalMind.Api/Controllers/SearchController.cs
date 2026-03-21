using LocalMind.Modules.Search.Application;
using Microsoft.AspNetCore.Mvc;

namespace LocalMind.Api.Controllers;

[ApiController]
[Route("api/v1/search")]
public sealed class SearchController(ISearchService searchService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(SearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SearchResponse>> SearchAsync([FromBody] SearchRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            ModelState.AddModelError(nameof(request.Query), "A non-empty query is required.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var response = await searchService.SearchAsync(new SearchQuery(request.Query, request.Limit, request.DocumentIds), cancellationToken);
            return Ok(response);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            ModelState.AddModelError(nameof(request.Limit), exception.Message);
            return ValidationProblem(ModelState);
        }
    }
}

public sealed class SearchRequest
{
    public string Query { get; init; } = string.Empty;
    public int Limit { get; init; } = 5;
    public IReadOnlyCollection<Guid>? DocumentIds { get; init; }
}
