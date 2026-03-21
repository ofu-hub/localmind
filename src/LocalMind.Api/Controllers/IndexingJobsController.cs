using LocalMind.Modules.Indexing.Application;
using Microsoft.AspNetCore.Mvc;

namespace LocalMind.Api.Controllers;

[ApiController]
[Route("api/v1/indexing-jobs")]
public sealed class IndexingJobsController(IIndexingJobQueryService indexingJobQueryService) : ControllerBase
{
    [HttpGet("{jobId:guid}")]
    [ProducesResponseType(typeof(IndexingJobDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IndexingJobDetailsResponse>> GetByIdAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await indexingJobQueryService.GetByIdAsync(jobId, cancellationToken);
        return job is null ? NotFound() : Ok(job);
    }
}
