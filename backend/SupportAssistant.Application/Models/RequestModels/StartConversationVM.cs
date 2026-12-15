using System.ComponentModel.DataAnnotations;

namespace SupportAssistant.Application.Models.RequestModels;

/// <summary>Body of POST api/conversations.</summary>
public class StartConversationVM
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string CustomerName { get; set; } = string.Empty;
}
