namespace SupportAssistant.Domain.Entities;

/// <summary>
/// A help-center article (FAQ) written by the support team.
/// The bot answers customers using ONLY these articles.
/// </summary>
public class Article
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>For example "Shipping", "Returns", "Account".</summary>
    public string Category { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>The article split into small pieces, each with its embedding.</summary>
    public List<ArticleChunk> Chunks { get; set; } = [];
}
