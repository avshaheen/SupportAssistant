using SupportAssistant.Domain.Entities;
using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Application.Models.ResponseModels;

/// <summary>A conversation in a list (the agent inbox). No messages, only the last one as a preview.</summary>
public class ConversationVM
{
    public Guid Id { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public ConversationStatus Status { get; set; }

    public string? HandoffReason { get; set; }

    public string? LastMessage { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static ConversationVM FromEntity(Conversation conversation) => new()
    {
        Id = conversation.Id,
        CustomerName = conversation.CustomerName,
        Status = conversation.Status,
        HandoffReason = conversation.HandoffReason,
        LastMessage = conversation.Messages.OrderBy(m => m.CreatedAt).LastOrDefault()?.Content,
        CreatedAt = conversation.CreatedAt,
        UpdatedAt = conversation.UpdatedAt,
    };
}

/// <summary>One conversation with all its messages (the chat screen).</summary>
public class ConversationDetailVM : ConversationVM
{
    public List<MessageVM> Messages { get; set; } = [];

    public static ConversationDetailVM FromEntityWithMessages(Conversation conversation) => new()
    {
        Id = conversation.Id,
        CustomerName = conversation.CustomerName,
        Status = conversation.Status,
        HandoffReason = conversation.HandoffReason,
        LastMessage = conversation.Messages.OrderBy(m => m.CreatedAt).LastOrDefault()?.Content,
        CreatedAt = conversation.CreatedAt,
        UpdatedAt = conversation.UpdatedAt,
        Messages = conversation.Messages.OrderBy(m => m.CreatedAt).Select(MessageVM.FromEntity).ToList(),
    };
}
