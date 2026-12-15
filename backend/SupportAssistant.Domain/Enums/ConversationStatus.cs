namespace SupportAssistant.Domain.Enums;

public enum ConversationStatus
{
    /// <summary>The bot is answering.</summary>
    WithBot,

    /// <summary>Handed off: waiting for (or talking with) a human agent. This is a "ticket".</summary>
    NeedsAgent,

    /// <summary>The agent closed the ticket.</summary>
    Resolved,
}
