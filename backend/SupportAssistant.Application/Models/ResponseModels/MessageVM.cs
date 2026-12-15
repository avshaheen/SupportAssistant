using SupportAssistant.Domain.Entities;
using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Application.Models.ResponseModels;

public class MessageVM
{
    public Guid Id { get; set; }

    public MessageSender Sender { get; set; }

    public string Content { get; set; } = string.Empty;

    public List<SourceVM> Sources { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public static MessageVM FromEntity(Message message) => new()
    {
        Id = message.Id,
        Sender = message.Sender,
        Content = message.Content,
        Sources = message.Sources.Select(s => new SourceVM
        {
            Number = s.Number,
            ArticleId = s.ArticleId,
            ArticleTitle = s.ArticleTitle,
            Snippet = s.Snippet,
        }).ToList(),
        CreatedAt = message.CreatedAt,
    };
}

/// <summary>An article a bot answer is based on. The answer text refers to it as [Number].</summary>
public class SourceVM
{
    public int Number { get; set; }

    public Guid ArticleId { get; set; }

    public string ArticleTitle { get; set; } = string.Empty;

    public string Snippet { get; set; } = string.Empty;
}
