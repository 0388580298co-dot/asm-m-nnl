using AiStudyHub.Api.Dtos;
using AiStudyHub.Api.Services.Ai;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AiStudyHub.Api.Controllers;

[Route("api/ai")]
[EnableRateLimiting("ai")]
public class AiController : ApiControllerBase
{
    private readonly IAiAssistantService _ai;
    public AiController(IAiAssistantService ai) => _ai = ai;

    [HttpGet("status")]
    public async Task<ActionResult<AiStatusDto>> Status(CancellationToken ct) => await _ai.GetStatusAsync(UserId, ct);

    [HttpPost("chat")]
    public async Task<ActionResult<ChatResponseDto>> Chat(ChatRequestDto dto, CancellationToken ct) =>
        await _ai.ChatAsync(User, dto, ct);

    [HttpPost("quiz")]
    public async Task<ActionResult<QuizResponseDto>> Quiz(QuizRequestDto dto, CancellationToken ct) =>
        await _ai.QuizAsync(User, dto, ct);

    [HttpGet("sessions")]
    public async Task<ActionResult<List<ChatSessionDto>>> Sessions(CancellationToken ct) =>
        await _ai.ListSessionsAsync(UserId, ct);

    [HttpGet("sessions/{id:int}")]
    public async Task<ActionResult<ChatSessionDetailDto>> Session(int id, CancellationToken ct) =>
        await _ai.GetSessionAsync(UserId, id, ct);

    [HttpDelete("sessions/{id:int}")]
    public async Task<IActionResult> DeleteSession(int id, CancellationToken ct)
    {
        await _ai.DeleteSessionAsync(UserId, id, ct);
        return NoContent();
    }
}
