using Microsoft.AspNetCore.Mvc;
using SupportAssistant.Application.Models.RequestModels;
using SupportAssistant.Application.Models.ResponseModels;
using SupportAssistant.Application.Services;

namespace SupportAssistant.Application.Controllers;

/// <summary>The customer side of the chat. Used by the "Support" page.</summary>
[Route("api/[controller]")]
[ApiController]
public class ConversationsController : ControllerBase
{
    private readonly IConversationService conversationService;
    private readonly IChatService chatService;

    public ConversationsController(IConversationService conversationService, IChatService chatService)
    {
        this.conversationService = conversationService;
        this.chatService = chatService;
    }

    // POST api/conversations   { "customerName": "Sara" }
    [HttpPost]
    public Task<ConversationDetailVM> Start(StartConversationVM model, CancellationToken cancellationToken)
        => conversationService.StartAsync(model, cancellationToken);

    // GET api/conversations/{id}
    [HttpGet("{id:guid}")]
    public Task<ConversationDetailVM> GetById(Guid id, CancellationToken cancellationToken)
        => conversationService.GetByIdAsync(id, cancellationToken);

    // POST api/conversations/{id}/messages   { "content": "How long does shipping take?" }
    [HttpPost("{id:guid}/messages")]
    public Task<SendMessageResultVM> Send(Guid id, SendMessageVM model, CancellationToken cancellationToken)
        => chatService.SendAsync(id, model, cancellationToken);

    // POST api/conversations/{id}/handoff   -> "Talk to a person"
    [HttpPost("{id:guid}/handoff")]
    public Task<ConversationDetailVM> Handoff(Guid id, CancellationToken cancellationToken)
        => chatService.RequestAgentAsync(id, cancellationToken);
}
