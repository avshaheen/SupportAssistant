using Microsoft.Extensions.Options;
using SupportAssistant.Application.Configurations;

namespace SupportAssistant.Application.Services;

/// <summary>Splits article text into small overlapping chunks.</summary>
public interface ITextChunkerService
{
    List<string> Split(string text);
}

/// <summary>
/// Example with ChunkSizeWords = 150 and ChunkOverlapWords = 30:
///   chunk 1 = words 0..149, chunk 2 = words 120..269, chunk 3 = words 240..389 ...
/// The overlap keeps a sentence that falls on a border inside at least one chunk.
/// Most FAQ articles are short, so they become just one chunk.
/// </summary>
public class TextChunkerService : ITextChunkerService
{
    private const int MinimumWords = 3;

    private readonly KnowledgeBaseConfigs configs;

    public TextChunkerService(IOptions<KnowledgeBaseConfigs> options)
    {
        configs = options.Value;
    }

    public List<string> Split(string text)
    {
        var chunks = new List<string>();
        var size = configs.ChunkSizeWords;
        var step = size - configs.ChunkOverlapWords;

        // Splitting on null = split on any whitespace (spaces, new lines, tabs).
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        for (var start = 0; start < words.Length; start += step)
        {
            var chunkWords = words.Skip(start).Take(size).ToArray();
            if (chunkWords.Length >= MinimumWords)
            {
                chunks.Add(string.Join(' ', chunkWords));
            }

            if (start + size >= words.Length)
            {
                break; // This chunk reached the end of the text.
            }
        }

        return chunks;
    }
}
