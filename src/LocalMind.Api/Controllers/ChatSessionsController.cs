using LocalMind.Modules.Chat.Application;
using Microsoft.AspNetCore.Mvc;

namespace LocalMind.Api.Controllers;

[ApiController]
[Route("api/v1/chat/sessions")]
public sealed class ChatSessionsController(IChatService chatService) : ControllerBase
{
    private const string GetChatSessionByIdRouteName = "GetChatSessionById";

    [HttpPost]
    [ProducesResponseType(typeof(CreateChatSessionResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CreateChatSessionResponse>> CreateAsync(CancellationToken cancellationToken)
    {
        var response = await chatService.CreateSessionAsync(cancellationToken);
        return CreatedAtRoute(GetChatSessionByIdRouteName, new { sessionId = response.ChatSessionId }, response);
    }

    [HttpGet("{sessionId:guid}", Name = GetChatSessionByIdRouteName)]
    [ProducesResponseType(typeof(ChatSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChatSessionResponse>> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await chatService.GetSessionAsync(sessionId, cancellationToken);
        return session is null ? NotFound() : Ok(session);
    }

    [HttpPost("{sessionId:guid}/messages")]
    [ProducesResponseType(typeof(ChatMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChatMessageResponse>> PostMessageAsync(Guid sessionId, [FromBody] PostChatMessageRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
        {
            ModelState.AddModelError(nameof(request.Content), "A non-empty message is required.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var response = await chatService.SendMessageAsync(sessionId, new PostChatMessageCommand(request.Content, request.TopK, request.DocumentIds), cancellationToken);
            return response is null ? NotFound() : Ok(response);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            ModelState.AddModelError(nameof(request.TopK), exception.Message);
            return ValidationProblem(ModelState);
        }
    }
}

public sealed class PostChatMessageRequest
{
    public string Content { get; init; } = string.Empty;
    public int TopK { get; init; } = 5;
    public IReadOnlyCollection<Guid>? DocumentIds { get; init; }
}
