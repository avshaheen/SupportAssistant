using Microsoft.EntityFrameworkCore;
using SupportAssistant.Application.Exceptions;
using SupportAssistant.Application.Models.RequestModels;
using SupportAssistant.Application.Models.ResponseModels;
using SupportAssistant.DataAccess;
using SupportAssistant.Domain.Entities;
using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Application.Services;

/// <summary>
/// The human side: a "ticket" is simply a conversation the bot handed off (Status = NeedsAgent).
/// Agents list them, reply to the customer and resolve them.
/// </summary>
public interface ITicketService
{
    /// <summary>Conversations for the agent inbox. status = null means all of them.</summary>
    Task<List<ConversationVM>> GetAllAsync(ConversationStatus? status, CancellationToken cancellationToken);

    Task<MessageVM> ReplyAsync(Guid conversationId, SendMessageVM model, CancellationToken cancellationToken);

    Task<ConversationVM> ResolveAsync(Guid conversationId, CancellationToken cancellationToken);
}

public class TicketService : ITicketService
{
    private readonly AppDbContext dbContext;

    public TicketService(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<List<ConversationVM>> GetAllAsync(ConversationStatus? status, CancellationToken cancellationToken)
    {
        var query = dbContext.Conversations.AsQueryable();

        if (status is not null)
        {
            var wantedStatus = status.Value;
            query = query.Where(c => c.Status == wantedStatus);
        }

        return await query
            .OrderByDescending(c => c.UpdatedAt)
            .Take(200)
            .Select(c => new ConversationVM
            {
                Id = c.Id,
                CustomerName = c.CustomerName,
                Status = c.Status,
                HandoffReason = c.HandoffReason,
                LastMessage = c.Messages.OrderByDescending(m => m.CreatedAt).Select(m => m.Content).FirstOrDefault(),
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<MessageVM> ReplyAsync(Guid conversationId, SendMessageVM model, CancellationToken cancellationToken)
    {
        var conversation = await FindAsync(conversationId, cancellationToken);

        if (conversation.Status == ConversationStatus.Resolved)
        {
            throw AppException.Conflict("This ticket is already resolved.");
        }

        var now = DateTime.UtcNow;
        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Sender = MessageSender.Agent,
            Content = model.Content.Trim(),
            CreatedAt = now,
        };

        // An agent who replies takes over the chat, so the bot stops answering.
        conversation.Status = ConversationStatus.NeedsAgent;
        conversation.UpdatedAt = now;

        dbContext.Messages.Add(message);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MessageVM.FromEntity(message);
    }

    public async Task<ConversationVM> ResolveAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var conversation = await FindAsync(conversationId, cancellationToken);

        conversation.Status = ConversationStatus.Resolved;
        conversation.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ConversationVM.FromEntity(conversation);
    }

    private async Task<Conversation> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Conversations.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.");
    }
}
