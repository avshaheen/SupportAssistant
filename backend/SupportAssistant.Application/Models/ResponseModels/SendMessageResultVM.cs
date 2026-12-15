using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Application.Models.ResponseModels;

/// <summary>Returned by POST api/conversations/{id}/messages.</summary>
public class SendMessageResultVM
{
    public MessageVM CustomerMessage { get; set; } = null!;

    /// <summary>The bot's answer. Null when the chat is already with a human agent.</summary>
    public MessageVM? BotMessage { get; set; }

    /// <summary>The chat status after this message (it becomes NeedsAgent when the bot hands off).</summary>
    public ConversationStatus Status { get; set; }
}
