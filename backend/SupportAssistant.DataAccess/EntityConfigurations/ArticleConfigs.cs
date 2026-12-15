using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportAssistant.Domain.Entities;

namespace SupportAssistant.DataAccess.EntityConfigurations;

public class ArticleConfigs : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Category).HasMaxLength(60).IsRequired();
        builder.Property(a => a.Content).IsRequired();

        // Deleting an article also deletes its chunks.
        builder.HasMany(a => a.Chunks)
            .WithOne(c => c.Article)
            .HasForeignKey(c => c.ArticleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
