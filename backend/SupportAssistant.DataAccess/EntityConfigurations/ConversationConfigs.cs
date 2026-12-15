using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportAssistant.Domain.Entities;

namespace SupportAssistant.DataAccess.EntityConfigurations;

public class ConversationConfigs : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.CustomerName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20); // saved as text, e.g. "NeedsAgent"
        builder.Property(c => c.HandoffReason).HasMaxLength(300);

        builder.HasMany(c => c.Messages)
            .WithOne(m => m.Conversation)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        // The agent inbox filters by status and sorts by the latest activity.
        builder.HasIndex(c => new { c.Status, c.UpdatedAt });
    }
}
