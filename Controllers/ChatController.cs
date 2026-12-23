using Microsoft.AspNetCore.Mvc;
using LamsaAssistant.Services;

namespace LamsaAssistant.Controllers;


public record ChatRequest(string Message);
public record ChatResponse(string Reply);

[ApiController]
[Route("chat")]
public class ChatController(GroqService groq) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ChatResponse>> Post(ChatRequest request)
    {
        var reply = await groq.AskAsync(request.Message);
        return Ok(new ChatResponse(reply));
    }
}