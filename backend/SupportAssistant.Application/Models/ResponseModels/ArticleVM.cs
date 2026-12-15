using SupportAssistant.Domain.Entities;

namespace SupportAssistant.Application.Models.ResponseModels;

public class ArticleVM
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    /// <summary>How many searchable pieces the article was split into.</summary>
    public int ChunkCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static ArticleVM FromEntity(Article article) => new()
    {
        Id = article.Id,
        Title = article.Title,
        Category = article.Category,
        Content = article.Content,
        ChunkCount = article.Chunks.Count,
        CreatedAt = article.CreatedAt,
        UpdatedAt = article.UpdatedAt,
    };
}
