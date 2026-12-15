using System.ComponentModel.DataAnnotations;

namespace SupportAssistant.Application.Configurations;

/// <summary>Settings from the "KnowledgeBase" section: how articles are split into chunks.</summary>
public class KnowledgeBaseConfigs
{
    public const string SectionName = "KnowledgeBase";

    [Range(30, 1000)]
    public int ChunkSizeWords { get; set; } = 150;

    [Range(0, 500)]
    public int ChunkOverlapWords { get; set; } = 30;
}
