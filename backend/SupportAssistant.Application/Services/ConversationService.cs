using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SupportAssistant.Application.Configurations;
using SupportAssistant.Application.Exceptions;
using SupportAssistant.Application.Models.RequestModels;
using SupportAssistant.Application.Models.ResponseModels;
using SupportAssistant.DataAccess;
using SupportAssistant.Domain.Entities;
using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Application.Services;

/// <summary>Starting a support chat and reading it back.</summary>
public interface IConversationService
{
    Task<ConversationDetailVM> StartAsync(StartConversationVM model, CancellationToken cancellationToken);

    Task<ConversationDetailVM> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}

public class ConversationService : IConversationService
{
    private readonly AppDbContext dbContext;
    private readonly ChatConfigs configs;

    public ConversationService(AppDbContext dbContext, IOptions<ChatConfigs> options)
    {
        this.dbContext = dbContext;
        configs = options.Value;
    }

    public async Task<ConversationDetailVM> StartAsync(StartConversationVM model, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var customerName = model.CustomerName.Trim();

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            CustomerName = customerName,
            Status = ConversationStatus.WithBot,
            CreatedAt = now,
            UpdatedAt = now,
        };

        // The bot says hello first.
        conversation.Messages.Add(new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Sender = MessageSender.Bot,
            Content = $"Hi {customerName}! I'm the {configs.CompanyName} assistant. " +
                      "Ask me about orders, shipping, returns, payments or your account. " +
                      "If I can't help, I'll pass you to a member of our team.",
            CreatedAt = now,
        });

        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ConversationDetailVM.FromEntityWithMessages(conversation);
    }

    public async Task<ConversationDetailVM> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var conversation = await dbContext.Conversations
            .AsNoTracking()
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.");

        return ConversationDetailVM.FromEntityWithMessages(conversation);
    }
}
