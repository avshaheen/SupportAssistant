using System.ComponentModel.DataAnnotations;

namespace SupportAssistant.Application.Configurations;

/// <summary>Settings from the "Chat" section: how the bot answers.</summary>
public class ChatConfigs
{
    public const string SectionName = "Chat";

    /// <summary>The company name the bot speaks for.</summary>
    [Required]
    public string CompanyName { get; set; } = "Brightcart";

    /// <summary>How many article chunks are given to the AI for each question.</summary>
    [Range(1, 20)]
    public int TopK { get; set; } = 4;

    /// <summary>
    /// Chunks further away than this (cosine distance: 0 = same meaning, 1 = unrelated)
    /// are ignored. If nothing is close enough, the chat goes to a human agent.
    /// </summary>
    [Range(0.05, 1.0)]
    public double MaxDistance { get; set; } = 0.55;

    /// <summary>How many earlier messages are sent with the question, so follow-ups make sense.</summary>
    [Range(0, 20)]
    public int HistoryMessages { get; set; } = 6;
}
