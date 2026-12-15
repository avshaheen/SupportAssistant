using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using SupportAssistant.Application.Configurations;
using SupportAssistant.Application.Exceptions;
using SupportAssistant.Application.Models.RequestModels;
using SupportAssistant.Application.Models.ResponseModels;
using SupportAssistant.DataAccess;
using SupportAssistant.Domain.Entities;
using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Application.Services;

/// <summary>
/// What happens when the customer writes. This is the "question" half of RAG:
///   1. Retrieve: find the article chunks closest in meaning to the question (pgvector)
///   2. Augment:  put those chunks into the prompt
///   3. Generate: the AI writes an answer using only those chunks
/// If nothing matches, or the AI says it can't help, the chat is handed off to a human agent.
/// </summary>
public interface IChatService
{
    Task<SendMessageResultVM> SendAsync(Guid conversationId, SendMessageVM model, CancellationToken cancellationToken);

    /// <summary>The customer clicked "Talk to a person".</summary>
    Task<ConversationDetailVM> RequestAgentAsync(Guid conversationId, CancellationToken cancellationToken);
}

public class ChatService : IChatService
{
    /// <summary>The AI writes exactly this word when it can't answer from the articles.</summary>
    private const string HandoffWord = "HANDOFF";

    private const string HandoffAnswer =
        "I couldn't find a sure answer to that in our help center, so I've passed your chat to our support team. " +
        "A team member will reply right here soon.";

    private readonly AppDbContext dbContext;
    private readonly IAiService aiService;
    private readonly ChatConfigs configs;
    private readonly ILogger<ChatService> logger;

    public ChatService(AppDbContext dbContext, IAiService aiService, IOptions<ChatConfigs> options, ILogger<ChatService> logger)
    {
        this.dbContext = dbContext;
        this.aiService = aiService;
        configs = options.Value;
        this.logger = logger;
    }

    /// <summary>The rules for the AI (the "system prompt").</summary>
    private string Instructions =>
        $"""
        You are the friendly customer support assistant of {configs.CompanyName}, an online store.
        Rules:
        - Answer ONLY with information from the numbered help-center articles you are given.
        - After each fact, add the article number in square brackets, like [1] or [2].
        - Keep answers short: 2 to 5 sentences, or a few short steps.
        - If the articles do not answer the question, or the customer needs something only a person can do
          (for example: a refund for a specific order, changing an address, a complaint), reply with exactly: {HandoffWord}
        - Never invent order numbers, prices, dates or policies.
        - Answer in the same language as the customer.
        """;

    public async Task<SendMessageResultVM> SendAsync(Guid conversationId, SendMessageVM model, CancellationToken cancellationToken)
    {
        var text = model.Content.Trim();
        var conversation = await LoadConversationAsync(conversationId, cancellationToken);

        if (conversation.Status == ConversationStatus.Resolved)
        {
            throw AppException.Conflict("This chat is closed. Please start a new chat.");
        }

        // Read the history BEFORE adding the new message.
        var history = conversation.Messages.OrderBy(m => m.CreatedAt).TakeLast(configs.HistoryMessages).ToList();

        var now = DateTime.UtcNow;
        var customerMessage = AddMessage(conversation, MessageSender.Customer, text, now);

        Message? botMessage = null;

        // A human agent has the chat: the bot stays quiet, the agent will see the message.
        if (conversation.Status == ConversationStatus.WithBot)
        {
            botMessage = await AnswerAsync(conversation, text, history, now.AddMilliseconds(1), cancellationToken);
        }

        conversation.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new SendMessageResultVM
        {
            CustomerMessage = MessageVM.FromEntity(customerMessage),
            BotMessage = botMessage is null ? null : MessageVM.FromEntity(botMessage),
            Status = conversation.Status,
        };
    }

    public async Task<ConversationDetailVM> RequestAgentAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var conversation = await LoadConversationAsync(conversationId, cancellationToken);

        if (conversation.Status == ConversationStatus.WithBot)
        {
            HandOff(conversation, "The customer asked to talk to a person.");
            AddMessage(conversation, MessageSender.Bot,
                "Sure! I've passed your chat to our support team. A team member will reply right here soon.", DateTime.UtcNow);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return ConversationDetailVM.FromEntityWithMessages(conversation);
    }

    /// <summary>RAG: retrieve, augment, generate. Returns the bot's message (already added to the chat).</summary>
    private async Task<Message> AnswerAsync(
        Conversation conversation, string question, List<Message> history, DateTime time, CancellationToken cancellationToken)
    {
        // 1. RETRIEVE
        var sources = await FindRelevantChunksAsync(question, cancellationToken);

        if (sources.Count == 0)
        {
            HandOff(conversation, $"No help-center article matched: \"{Shorten(question, 120)}\"");
            return AddMessage(conversation, MessageSender.Bot, HandoffAnswer, time);
        }

        // 2. AUGMENT + 3. GENERATE
        var answer = await aiService.AskAsync(Instructions, BuildPrompt(question, sources, history), cancellationToken);

        if (answer.Contains(HandoffWord, StringComparison.OrdinalIgnoreCase))
        {
            HandOff(conversation, $"The bot was not sure how to answer: \"{Shorten(question, 120)}\"");
            return AddMessage(conversation, MessageSender.Bot, HandoffAnswer, time);
        }

        var botSources = sources.Select((s, index) => new MessageSource
        {
            Number = index + 1,
            ArticleId = s.ArticleId,
            ArticleTitle = s.ArticleTitle,
            Snippet = Shorten(s.Content, 280),
        }).ToList();

        var botMessage = AddMessage(conversation, MessageSender.Bot, answer, time, botSources);
        return botMessage;
    }

    /// <summary>
    /// Turns the question into an embedding, then asks PostgreSQL for the chunks whose
    /// embeddings are closest (smallest cosine distance) and close enough (MaxDistance).
    /// </summary>
    private async Task<List<FoundChunk>> FindRelevantChunksAsync(string question, CancellationToken cancellationToken)
    {
        var questionEmbedding = new Vector(await aiService.CreateQuestionEmbeddingAsync(question, cancellationToken));

        var chunks = await dbContext.ArticleChunks
            .Select(c => new
            {
                c.ArticleId,
                ArticleTitle = c.Article.Title,
                c.Content,
                Distance = c.Embedding.CosineDistance(questionEmbedding),
            })
            .Where(c => c.Distance <= configs.MaxDistance) // ignore chunks that are not about the question
            .OrderBy(c => c.Distance)                       // most similar first
            .Take(configs.TopK)
            .Select(c => new FoundChunk(c.ArticleId, c.ArticleTitle, c.Content, c.Distance))
            .ToListAsync(cancellationToken);

        // Handy when tuning Chat:MaxDistance in appsettings.json: watch these numbers in the console.
        logger.LogInformation("Question \"{Question}\" matched {Count} chunks. Distances: {Distances}",
            question, chunks.Count, string.Join(", ", chunks.Select(c => c.Distance.ToString("0.000"))));

        return chunks;
    }

    /// <summary>Builds the text sent to the AI: recent chat + numbered articles + the question.</summary>
    private static string BuildPrompt(string question, List<FoundChunk> sources, List<Message> history)
    {
        var prompt = new StringBuilder();

        if (history.Count > 0)
        {
            prompt.AppendLine("Conversation so far:");
            foreach (var message in history)
            {
                prompt.AppendLine($"{message.Sender}: {Shorten(message.Content, 500)}");
            }

            prompt.AppendLine();
        }

        prompt.AppendLine("Help-center articles:");
        for (var i = 0; i < sources.Count; i++)
        {
            prompt.AppendLine($"[{i + 1}] {sources[i].ArticleTitle}");
            prompt.AppendLine(sources[i].Content);
            prompt.AppendLine();
        }

        prompt.AppendLine($"Customer: {question}");
        return prompt.ToString();
    }

    private async Task<Conversation> LoadConversationAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.");
    }

    private static void HandOff(Conversation conversation, string reason)
    {
        conversation.Status = ConversationStatus.NeedsAgent;
        conversation.HandoffReason = reason;
        conversation.UpdatedAt = DateTime.UtcNow;
    }

    private Message AddMessage(
        Conversation conversation, MessageSender sender, string content, DateTime time, List<MessageSource>? sources = null)
    {
        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Sender = sender,
            Content = content,
            Sources = sources ?? [],
            CreatedAt = time,
        };

        // dbContext.Messages.Add marks it as NEW (an INSERT). Adding it only to the list could make
        // EF Core think it already exists, because its Id is already filled in.
        conversation.Messages.Add(message);
        dbContext.Messages.Add(message);
        return message;
    }

    private static string Shorten(string text, int maxLength)
    {
        var singleLine = text.ReplaceLineEndings(" ").Trim();
        return singleLine.Length <= maxLength ? singleLine : singleLine[..maxLength].TrimEnd() + "…";
    }

    /// <summary>A chunk returned by the search, with how far it is from the question.</summary>
    private record FoundChunk(Guid ArticleId, string ArticleTitle, string Content, double Distance);
}
