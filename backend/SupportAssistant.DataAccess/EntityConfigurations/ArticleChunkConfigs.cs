using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportAssistant.Domain.Entities;

namespace SupportAssistant.DataAccess.EntityConfigurations;

public class ArticleChunkConfigs : IEntityTypeConfiguration<ArticleChunk>
{
    /// <summary>Size of the embeddings made by the "nomic-embed-text" model.</summary>
    public const int EmbeddingSize = 768;

    public void Configure(EntityTypeBuilder<ArticleChunk> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Content).IsRequired();

        builder.Property(c => c.Embedding)
            .HasColumnType($"vector({EmbeddingSize})")
            .IsRequired();

        // HNSW index = fast "find the most similar vectors" search (cosine distance).
        builder.HasIndex(c => c.Embedding)
            .HasMethod("hnsw")
            .HasOperators("vector_cosine_ops");
    }
}
