using System.Text.Json;
using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Chat.Abstractions;
using LocalMind.Modules.Chat.Domain;
using LocalMind.Modules.Search.Application;
using Microsoft.Extensions.Logging;

namespace LocalMind.Modules.Chat.Application;

public sealed class ChatService(
    IChatSessionRepository chatSessionRepository,
    IMessageRepository messageRepository,
    IChatUnitOfWork unitOfWork,
    ISearchService searchService,
    IChatModel chatModel,
    TimeProvider timeProvider,
    ILogger<ChatService> logger) : IChatService
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<CreateChatSessionResponse> CreateSessionAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var chatSession = ChatSession.Create(Guid.NewGuid(), now);
        await chatSessionRepository.AddAsync(chatSession, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Created chat session {ChatSessionId}.", chatSession.Id);
        return new CreateChatSessionResponse(chatSession.Id, chatSession.CreatedAtUtc);
    }

    public async Task<ChatSessionResponse?> GetSessionAsync(Guid chatSessionId, CancellationToken cancellationToken)
    {
        var chatSession = await chatSessionRepository.GetByIdAsync(chatSessionId, cancellationToken);
        if (chatSession is null)
        {
            return null;
        }

        var messages = await messageRepository.ListByChatSessionAsync(chatSessionId, cancellationToken);
        logger.LogInformation("Loaded chat session {ChatSessionId} with {MessageCount} messages.", chatSessionId, messages.Count);
        return new ChatSessionResponse(
            chatSession.Id,
            chatSession.CreatedAtUtc,
            chatSession.UpdatedAtUtc,
            messages.Select(MapMessage).ToArray());
    }

    public async Task<ChatMessageResponse?> SendMessageAsync(Guid chatSessionId, PostChatMessageCommand command, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Content);

        var chatSession = await chatSessionRepository.GetByIdAsync(chatSessionId, cancellationToken);
        if (chatSession is null)
        {
            return null;
        }

        var normalizedContent = command.Content.Trim();
        var topK = command.TopK <= 0 ? 5 : command.TopK;
        var existingMessages = await messageRepository.ListByChatSessionAsync(chatSessionId, cancellationToken);
        var retrieval = await searchService.SearchAsync(new SearchQuery(normalizedContent, topK, command.DocumentIds), cancellationToken);
        var citations = retrieval.Results
            .Select(result => new ChatMessageCitation(
                result.DocumentId,
                result.FileName,
                result.ChunkId,
                result.ChunkIndex,
                result.TextPreview,
                result.PageNumber,
                result.SectionTitle))
            .ToArray();

        var userMessage = Message.CreateUser(Guid.NewGuid(), chatSessionId, normalizedContent, timeProvider.GetUtcNow());
        await messageRepository.AddAsync(userMessage, cancellationToken);
        chatSession.Touch(userMessage.CreatedAtUtc);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Processing chat message for session {ChatSessionId} with {CitationCount} retrieved citations.",
            chatSessionId,
            citations.Length);

        var promptMessages = BuildPrompt(existingMessages, retrieval, normalizedContent);
        var completion = await chatModel.GenerateAsync(new ChatCompletionRequest(promptMessages), cancellationToken);
        var assistantCreatedAtUtc = timeProvider.GetUtcNow();
        var citationsJson = JsonSerializer.Serialize(citations, JsonSerializerOptions);
        var assistantMessage = Message.CreateAssistant(
            Guid.NewGuid(),
            chatSessionId,
            completion.Content,
            citationsJson,
            completion.Provider,
            completion.Model,
            assistantCreatedAtUtc);

        await messageRepository.AddAsync(assistantMessage, cancellationToken);
        chatSession.Touch(assistantCreatedAtUtc);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Completed chat response for session {ChatSessionId} using provider {Provider} and model {Model}.",
            chatSessionId,
            completion.Provider,
            completion.Model);

        return MapMessage(assistantMessage);
    }

    private static IReadOnlyList<ChatPromptMessage> BuildPrompt(
        IReadOnlyList<Message> existingMessages,
        SearchResponse retrieval,
        string question)
    {
        var promptMessages = new List<ChatPromptMessage>
        {
            new(
                "system",
                "You are LocalMind, a privacy-first assistant. Answer only from the supplied document context and conversation history. If the answer is not grounded in the context, explicitly say you do not know based on the indexed documents.")
        };

        foreach (var existingMessage in existingMessages.TakeLast(8))
        {
            promptMessages.Add(new ChatPromptMessage(
                existingMessage.Role == MessageRole.User ? "user" : "assistant",
                existingMessage.Content));
        }

        var contextBuilder = new System.Text.StringBuilder();
        contextBuilder.AppendLine("Use the following retrieved context when answering.");
        contextBuilder.AppendLine();

        if (retrieval.Results.Count == 0)
        {
            contextBuilder.AppendLine("No indexed context was retrieved for this question.");
        }
        else
        {
            for (var index = 0; index < retrieval.Results.Count; index++)
            {
                var result = retrieval.Results[index];
                contextBuilder.AppendLine($"[Context {index + 1}]");
                contextBuilder.AppendLine($"File: {result.FileName}");
                contextBuilder.AppendLine($"Chunk: {result.ChunkIndex}");
                if (result.PageNumber.HasValue)
                {
                    contextBuilder.AppendLine($"Page: {result.PageNumber.Value}");
                }

                if (!string.IsNullOrWhiteSpace(result.SectionTitle))
                {
                    contextBuilder.AppendLine($"Section: {result.SectionTitle}");
                }

                contextBuilder.AppendLine("Content:");
                contextBuilder.AppendLine(result.Content);
                contextBuilder.AppendLine();
            }
        }

        contextBuilder.AppendLine("User question:");
        contextBuilder.AppendLine(question);
        promptMessages.Add(new ChatPromptMessage("user", contextBuilder.ToString().Trim()));
        return promptMessages;
    }

    private static ChatMessageResponse MapMessage(Message message)
    {
        var citations = string.IsNullOrWhiteSpace(message.CitationsJson)
            ? Array.Empty<ChatMessageCitation>()
            : JsonSerializer.Deserialize<IReadOnlyList<ChatMessageCitation>>(message.CitationsJson, JsonSerializerOptions) ?? Array.Empty<ChatMessageCitation>();

        return new ChatMessageResponse(
            message.Id,
            message.Role,
            message.Content,
            citations,
            message.Provider,
            message.Model,
            message.CreatedAtUtc);
    }
}
