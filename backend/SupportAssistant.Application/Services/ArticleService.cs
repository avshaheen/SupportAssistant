using Microsoft.EntityFrameworkCore;
using Pgvector;
using SupportAssistant.Application.Exceptions;
using SupportAssistant.Application.Models.RequestModels;
using SupportAssistant.Application.Models.ResponseModels;
using SupportAssistant.DataAccess;
using SupportAssistant.Domain.Entities;

namespace SupportAssistant.Application.Services;

/// <summary>
/// The help-center articles (the bot's knowledge). This is the "indexing" half of RAG:
/// every time an article is saved, it is split into chunks and each chunk gets an embedding.
/// </summary>
public interface IArticleService
{
    Task<List<ArticleVM>> GetAllAsync(CancellationToken cancellationToken);

    Task<ArticleVM> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<ArticleVM> CreateAsync(SaveArticleVM model, CancellationToken cancellationToken);

    Task<ArticleVM> UpdateAsync(Guid id, SaveArticleVM model, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Adds the example articles from SampleArticles.cs (skips titles that already exist).</summary>
    Task<int> AddSamplesAsync(CancellationToken cancellationToken);
}

public class ArticleService : IArticleService
{
    private readonly AppDbContext dbContext;
    private readonly IAiService aiService;
    private readonly ITextChunkerService textChunker;
    private readonly ILogger<ArticleService> logger;

    public ArticleService(AppDbContext dbContext, IAiService aiService, ITextChunkerService textChunker, ILogger<ArticleService> logger)
    {
        this.dbContext = dbContext;
        this.aiService = aiService;
        this.textChunker = textChunker;
        this.logger = logger;
    }

    public async Task<List<ArticleVM>> GetAllAsync(CancellationToken cancellationToken)
    {
        // Select only the columns we need (the embeddings are big, so we don't load the chunks).
        return await dbContext.Articles
            .OrderBy(a => a.Category).ThenBy(a => a.Title)
            .Select(a => new ArticleVM
            {
                Id = a.Id,
                Title = a.Title,
                Category = a.Category,
                Content = a.Content,
                ChunkCount = a.Chunks.Count,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ArticleVM> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var article = await dbContext.Articles
            .Include(a => a.Chunks)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Article not found.");

        return ArticleVM.FromEntity(article);
    }

    public async Task<ArticleVM> CreateAsync(SaveArticleVM model, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var article = new Article
        {
            Id = Guid.NewGuid(),
            Title = model.Title.Trim(),
            Category = model.Category.Trim(),
            Content = model.Content.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
        };

        // Make the embeddings first: if Ollama is down, nothing is saved.
        article.Chunks = await CreateChunksAsync(article, cancellationToken);

        dbContext.Articles.Add(article);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Article \"{Title}\" saved with {Count} chunks", article.Title, article.Chunks.Count);
        return ArticleVM.FromEntity(article);
    }

    public async Task<ArticleVM> UpdateAsync(Guid id, SaveArticleVM model, CancellationToken cancellationToken)
    {
        var article = await dbContext.Articles
            .Include(a => a.Chunks)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Article not found.");

        article.Title = model.Title.Trim();
        article.Category = model.Category.Trim();
        article.Content = model.Content.Trim();
        article.UpdatedAt = DateTime.UtcNow;

        // The text changed, so the old chunks are wrong: replace them.
        // Removing a chunk from the list makes EF Core delete its row.
        var newChunks = await CreateChunksAsync(article, cancellationToken);
        article.Chunks.Clear();
        dbContext.ArticleChunks.AddRange(newChunks); // marks them as NEW rows (INSERT)

        await dbContext.SaveChangesAsync(cancellationToken);
        return ArticleVM.FromEntity(article);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        // Cascade delete (see ArticleConfigs) removes the chunks too.
        var deleted = await dbContext.Articles
            .Where(a => a.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        if (deleted == 0)
        {
            throw AppException.NotFound("Article not found.");
        }
    }

    public async Task<int> AddSamplesAsync(CancellationToken cancellationToken)
    {
        var existingTitles = await dbContext.Articles.Select(a => a.Title).ToListAsync(cancellationToken);
        var added = 0;

        foreach (var sample in SampleArticles.All.Where(s => !existingTitles.Contains(s.Title)))
        {
            await CreateAsync(sample, cancellationToken);
            added++;
        }

        return added;
    }

    /// <summary>
    /// Splits the article into chunks and makes one embedding per chunk.
    /// The title is put in front of every chunk before embedding: then a chunk from the
    /// middle of "How to return an item" still "knows" it is about returns.
    /// </summary>
    private async Task<List<ArticleChunk>> CreateChunksAsync(Article article, CancellationToken cancellationToken)
    {
        var texts = textChunker.Split(article.Content);
        var textsToEmbed = texts.Select(text => $"{article.Title}\n{text}").ToList();

        var embeddings = await aiService.CreateArticleEmbeddingsAsync(textsToEmbed, cancellationToken);

        return texts.Select((text, index) => new ArticleChunk
        {
            Id = Guid.NewGuid(),
            ArticleId = article.Id,
            Content = text,
            Embedding = new Vector(embeddings[index]),
        }).ToList();
    }
}
