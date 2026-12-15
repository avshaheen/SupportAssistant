using Microsoft.AspNetCore.Mvc;
using SupportAssistant.Application.Models.RequestModels;
using SupportAssistant.Application.Models.ResponseModels;
using SupportAssistant.Application.Services;

namespace SupportAssistant.Application.Controllers;

/// <summary>The help-center articles (the knowledge base). Used by the "Articles" page.</summary>
[Route("api/[controller]")]
[ApiController]
public class ArticlesController : ControllerBase
{
    private readonly IArticleService articleService;

    public ArticlesController(IArticleService articleService)
    {
        this.articleService = articleService;
    }

    // GET api/articles
    [HttpGet]
    public Task<List<ArticleVM>> GetAll(CancellationToken cancellationToken)
        => articleService.GetAllAsync(cancellationToken);

    // GET api/articles/{id}
    [HttpGet("{id:guid}")]
    public Task<ArticleVM> GetById(Guid id, CancellationToken cancellationToken)
        => articleService.GetByIdAsync(id, cancellationToken);

    // POST api/articles
    [HttpPost]
    public Task<ArticleVM> Create(SaveArticleVM model, CancellationToken cancellationToken)
        => articleService.CreateAsync(model, cancellationToken);

    // PUT api/articles/{id}
    [HttpPut("{id:guid}")]
    public Task<ArticleVM> Update(Guid id, SaveArticleVM model, CancellationToken cancellationToken)
        => articleService.UpdateAsync(id, model, cancellationToken);

    // DELETE api/articles/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await articleService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    // POST api/articles/samples  -> adds the example articles, returns how many were added
    [HttpPost("samples")]
    public async Task<object> AddSamples(CancellationToken cancellationToken)
        => new { added = await articleService.AddSamplesAsync(cancellationToken) };
}
