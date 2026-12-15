using Pgvector;

namespace SupportAssistant.Domain.Entities;

/// <summary>
/// A small piece of an article + its embedding (768 numbers that describe its meaning).
/// The bot searches these chunks to find text that matches the customer's question.
/// </summary>
public class ArticleChunk
{
    public Guid Id { get; set; }

    public Guid ArticleId { get; set; }

    public Article Article { get; set; } = null!;

    public string Content { get; set; } = string.Empty;

    public Vector Embedding { get; set; } = null!;
}
