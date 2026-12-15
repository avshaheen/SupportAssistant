using Microsoft.AspNetCore.Mvc;
using SupportAssistant.Application.Models.RequestModels;
using SupportAssistant.Application.Models.ResponseModels;
using SupportAssistant.Application.Services;
using SupportAssistant.Domain.Enums;

namespace SupportAssistant.Application.Controllers;

/// <summary>The agent side: handed-off chats ("tickets"). Used by the "Agent inbox" page.</summary>
[Route("api/[controller]")]
[ApiController]
public class TicketsController : ControllerBase
{
    private readonly ITicketService ticketService;
    private readonly IConversationService conversationService;

    public TicketsController(ITicketService ticketService, IConversationService conversationService)
    {
        this.ticketService = ticketService;
        this.conversationService = conversationService;
    }

    // GET api/tickets?status=NeedsAgent   (no status = all conversations)
    [HttpGet]
    public Task<List<ConversationVM>> GetAll([FromQuery] ConversationStatus? status, CancellationToken cancellationToken)
        => ticketService.GetAllAsync(status, cancellationToken);

    // GET api/tickets/{id}   -> the whole chat, so the agent can read what happened
    [HttpGet("{id:guid}")]
    public Task<ConversationDetailVM> GetById(Guid id, CancellationToken cancellationToken)
        => conversationService.GetByIdAsync(id, cancellationToken);

    // POST api/tickets/{id}/replies   { "content": "Hi Sara, I've updated your address." }
    [HttpPost("{id:guid}/replies")]
    public Task<MessageVM> Reply(Guid id, SendMessageVM model, CancellationToken cancellationToken)
        => ticketService.ReplyAsync(id, model, cancellationToken);

    // POST api/tickets/{id}/resolve
    [HttpPost("{id:guid}/resolve")]
    public Task<ConversationVM> Resolve(Guid id, CancellationToken cancellationToken)
        => ticketService.ResolveAsync(id, cancellationToken);
}
