using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Domain.Entities;

/// <summary>One message in a support chat, from the customer, the bot or an agent.</summary>
public class Message
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Conversation Conversation { get; set; } = null!;

    public MessageSender Sender { get; set; }

    public string Content { get; set; } = string.Empty;

    /// <summary>The articles a bot answer is based on (saved as JSON). Empty for other messages.</summary>
    public List<MessageSource> Sources { get; set; } = [];

    public DateTime CreatedAt { get; set; }
}

/// <summary>An article used in a bot answer. The answer refers to it as [Number].</summary>
public class MessageSource
{
    public int Number { get; set; }

    public Guid ArticleId { get; set; }

    public string ArticleTitle { get; set; } = string.Empty;

    public string Snippet { get; set; } = string.Empty;
}
