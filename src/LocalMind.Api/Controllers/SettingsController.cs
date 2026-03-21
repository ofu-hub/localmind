using LocalMind.Modules.Settings.Application;
using Microsoft.AspNetCore.Mvc;

namespace LocalMind.Api.Controllers;

[ApiController]
[Route("api/v1/settings/ai")]
public sealed class SettingsController(IAiSettingsService aiSettingsService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(AiSettingsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AiSettingsResponse>> GetAsync(CancellationToken cancellationToken)
    {
        var response = await aiSettingsService.GetAsync(cancellationToken);
        return Ok(response);
    }

    [HttpPut]
    [ProducesResponseType(typeof(AiSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AiSettingsResponse>> PutAsync([FromBody] UpdateAiSettingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await aiSettingsService.UpsertAsync(
                new UpdateAiSettingsCommand(request.ChatProvider, request.ChatModel, request.EmbeddingProvider, request.EmbeddingModel),
                cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return ValidationProblem(ModelState);
        }
    }
}

public sealed class UpdateAiSettingsRequest
{
    public string ChatProvider { get; init; } = string.Empty;
    public string ChatModel { get; init; } = string.Empty;
    public string EmbeddingProvider { get; init; } = string.Empty;
    public string EmbeddingModel { get; init; } = string.Empty;
}
