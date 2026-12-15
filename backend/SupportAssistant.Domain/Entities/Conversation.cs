using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Domain.Entities;

/// <summary>
/// One support chat with a customer.
/// It starts with the bot; if the bot can't help, it becomes a ticket for a human agent.
/// </summary>
public class Conversation
{
    public Guid Id { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public ConversationStatus Status { get; set; } = ConversationStatus.WithBot;

    /// <summary>Why the chat was handed to a human (shown to the agent).</summary>
    public string? HandoffReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<Message> Messages { get; set; } = [];
}
