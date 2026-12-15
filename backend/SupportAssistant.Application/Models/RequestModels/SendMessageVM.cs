using System.ComponentModel.DataAnnotations;

namespace SupportAssistant.Application.Models.RequestModels;

/// <summary>A message from the customer, or a reply from an agent.</summary>
public class SendMessageVM
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}
