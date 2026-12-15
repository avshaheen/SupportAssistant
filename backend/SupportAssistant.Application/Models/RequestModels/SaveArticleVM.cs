using System.ComponentModel.DataAnnotations;

namespace SupportAssistant.Application.Models.RequestModels;

/// <summary>Body of POST api/articles and PUT api/articles/{id}.</summary>
public class SaveArticleVM
{
    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 2)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [StringLength(20000, MinimumLength = 20)]
    public string Content { get; set; } = string.Empty;
}
