using System.Diagnostics;
using System.Security.Claims;
using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiStudyHub.Api.Services.Ai;

public interface IAiAssistantService
{
    Task<AiStatusDto> GetStatusAsync(string userId, CancellationToken ct);
    Task<ChatResponseDto> ChatAsync(ClaimsPrincipal user, ChatRequestDto dto, CancellationToken ct);
    Task<QuizResponseDto> QuizAsync(ClaimsPrincipal user, QuizRequestDto dto, CancellationToken ct);
    Task<List<ChatSessionDto>> ListSessionsAsync(string userId, CancellationToken ct);
    Task<ChatSessionDetailDto> GetSessionAsync(string userId, int sessionId, CancellationToken ct);
    Task DeleteSessionAsync(string userId, int sessionId, CancellationToken ct);
}

public class AiAssistantService : IAiAssistantService
{
    private readonly AppDbContext _db;
    private readonly ILessonAccessService _access;
    private readonly GeminiProvider _gemini;
    private readonly OpenAiProvider _openAi;
    private readonly LocalTutorProvider _local;
    private readonly AiOptions _o;
    private readonly ILogger<AiAssistantService> _logger;

    public AiAssistantService(AppDbContext db, ILessonAccessService access, GeminiProvider gemini,
        OpenAiProvider openAi, LocalTutorProvider local, IOptions<AiOptions> o, ILogger<AiAssistantService> logger)
    {
        _db = db;
        _access = access;
        _gemini = gemini;
        _openAi = openAi;
        _local = local;
        _o = o.Value;
        _logger = logger;
    }

    private IAiProvider Provider
    {
        get
        {
            var hasKey = !string.IsNullOrWhiteSpace(_o.ApiKey);
            return _o.Provider.ToLowerInvariant() switch
            {
                "gemini" when hasKey => _gemini,
                "openai" when hasKey => _openAi,
                _ => _local
            };
        }
    }

    public async Task<AiStatusDto> GetStatusAsync(string userId, CancellationToken ct) => new()
    {
        Provider = Provider.Name,
        Model = Provider.Model,
        IsExternal = Provider.IsExternal,
        DailyTokenLimit = _o.DailyTokenLimitPerUser,
        TokensUsedToday = await TokensToday(userId, ct)
    };

    // ------------------------------------------------------------------ chat
    public async Task<ChatResponseDto> ChatAsync(ClaimsPrincipal user, ChatRequestDto dto, CancellationToken ct)
    {
        var uid = user.GetUserId() ?? throw AppException.Unauthorized();
        var message = (dto.Message ?? string.Empty).Trim();
        if (message.Length == 0) throw AppException.BadRequest("Tin nhắn không được để trống.");
        if (message.Length > _o.MaxInputChars)
            throw AppException.BadRequest($"Tin nhắn quá dài (tối đa {_o.MaxInputChars} ký tự).");

        var task = (dto.Mode ?? "chat").ToLowerInvariant() switch
        {
            "explain" => AiTask.Explain,
            "summarize" => AiTask.Summarize,
            _ => AiTask.Chat
        };

        Lesson? lesson = null;
        if (dto.LessonId.HasValue) lesson = await _access.GetReadableAsync(dto.LessonId.Value, user, ct);
        if (task == AiTask.Summarize && lesson is null)
            throw AppException.BadRequest("Cần chọn một bài học để tóm tắt.");

        await EnsureBudgetAsync(uid, ct);

        // Phiên chat: luôn lọc theo UserId => không đọc/ghi được phiên của người khác (chống IDOR).
        ChatSession session;
        if (dto.SessionId.HasValue)
        {
            session = await _db.ChatSessions.FirstOrDefaultAsync(s => s.Id == dto.SessionId && s.UserId == uid, ct)
                ?? throw AppException.NotFound("Không tìm thấy cuộc trò chuyện.");
        }
        else
        {
            session = new ChatSession
            {
                UserId = uid,
                LessonId = lesson?.Id,
                Title = PromptBuilder.Clip(task == AiTask.Summarize ? "Tóm tắt: " + lesson!.Title : message, 60)
            };
            _db.ChatSessions.Add(session);
            await _db.SaveChangesAsync(ct);
        }

        var history = await _db.ChatMessages.AsNoTracking()
            .Where(m => m.SessionId == session.Id)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Take(_o.HistoryTurns * 2)
            .Select(m => new AiMessage(m.Role, m.Content)).ToListAsync(ct);
        history.Reverse();

        var content = lesson is null ? null : PromptBuilder.Clip(lesson.Content, _o.MaxContextChars);
        var request = new AiRequest
        {
            Task = task,
            SystemPrompt = PromptBuilder.System(lesson?.Title, content),
            History = history,
            UserPrompt = PromptBuilder.User(task, task == AiTask.Summarize && message.Length == 0 ? "" : message),
            RawQuestion = message,
            LessonTitle = lesson?.Title,
            LessonContent = content,
            MaxOutputTokens = _o.MaxOutputTokens
        };

        var (completion, provider) = await CallAsync(uid, task.ToString(), request, ct);
        var reply = ValidateReply(completion.Text);

        var now = DateTime.UtcNow;
        _db.ChatMessages.Add(new ChatMessage { SessionId = session.Id, Role = "user", Content = message, CreatedAt = now });
        _db.ChatMessages.Add(new ChatMessage { SessionId = session.Id, Role = "assistant", Content = reply, CreatedAt = now.AddMilliseconds(5) });
        session.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        return new ChatResponseDto
        {
            SessionId = session.Id,
            Reply = reply,
            Provider = provider.Name,
            Model = provider.Model,
            TotalTokens = completion.PromptTokens + completion.CompletionTokens
        };
    }

    // ------------------------------------------------------------------ quiz
    public async Task<QuizResponseDto> QuizAsync(ClaimsPrincipal user, QuizRequestDto dto, CancellationToken ct)
    {
        var uid = user.GetUserId() ?? throw AppException.Unauthorized();
        var lesson = await _access.GetReadableAsync(dto.LessonId, user, ct);
        await EnsureBudgetAsync(uid, ct);

        var content = PromptBuilder.Clip(lesson.Content, _o.MaxContextChars);
        var request = new AiRequest
        {
            Task = AiTask.Quiz,
            SystemPrompt = PromptBuilder.QuizSystem(lesson.Title, content, dto.Count),
            UserPrompt = PromptBuilder.QuizUser(dto.Count),
            LessonTitle = lesson.Title,
            LessonContent = content,
            QuizCount = dto.Count,
            JsonMode = true,
            MaxOutputTokens = Math.Max(_o.MaxOutputTokens, 1500)
        };

        // Validate đầu ra AI: parse + kiểm tra schema; thử lại 1 lần nếu AI trả JSON hỏng.
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var (completion, provider) = await CallAsync(uid, "Quiz", request, ct);
            var questions = PromptBuilder.ParseQuiz(completion.Text, dto.Count);
            if (questions is { Count: > 0 })
                return new QuizResponseDto { LessonId = lesson.Id, Provider = provider.Name, Questions = questions };
            _logger.LogWarning("AI quiz output failed validation (attempt {Attempt}) for user {User}", attempt, uid);
            if (!provider.IsExternal) break;
        }
        throw new AppException(502, "AI trả về đề trắc nghiệm không hợp lệ. Hãy thử lại.");
    }

    // ------------------------------------------------------------- sessions
    public Task<List<ChatSessionDto>> ListSessionsAsync(string userId, CancellationToken ct) =>
        _db.ChatSessions.AsNoTracking().Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAt).Take(50)
            .Select(s => new ChatSessionDto { Id = s.Id, Title = s.Title, LessonId = s.LessonId, UpdatedAt = s.UpdatedAt })
            .ToListAsync(ct);

    public async Task<ChatSessionDetailDto> GetSessionAsync(string userId, int sessionId, CancellationToken ct)
    {
        // Include: nạp session + messages trong 1 query (đã lọc theo chủ sở hữu).
        var s = await _db.ChatSessions.AsNoTracking().Include(x => x.Messages)
            .FirstOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId, ct)
            ?? throw AppException.NotFound("Không tìm thấy cuộc trò chuyện.");
        return new ChatSessionDetailDto
        {
            Id = s.Id,
            Title = s.Title,
            LessonId = s.LessonId,
            UpdatedAt = s.UpdatedAt,
            Messages = s.Messages.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
                .Select(m => new ChatMessageDto { Role = m.Role, Content = m.Content, CreatedAt = m.CreatedAt }).ToList()
        };
    }

    public async Task DeleteSessionAsync(string userId, int sessionId, CancellationToken ct)
    {
        var n = await _db.ChatSessions.Where(s => s.Id == sessionId && s.UserId == userId).ExecuteDeleteAsync(ct);
        if (n == 0) throw AppException.NotFound("Không tìm thấy cuộc trò chuyện.");
    }

    // -------------------------------------------------------------- internals
    private async Task<(AiCompletion, IAiProvider)> CallAsync(string uid, string action, AiRequest request, CancellationToken ct)
    {
        var provider = Provider;
        var sw = Stopwatch.StartNew();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(_o.TimeoutSeconds));
        try
        {
            var completion = await provider.CompleteAsync(request, timeout.Token);
            await LogAsync(uid, action, provider, completion.PromptTokens, completion.CompletionTokens, sw, true, null);
            return (completion, provider);
        }
        catch (AiProviderException ex)
        {
            await LogAsync(uid, action, provider, 0, 0, sw, false, ex.Message);
            throw new AppException(ex.StatusCode, ex.Message);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            await LogAsync(uid, action, provider, 0, 0, sw, false, "timeout");
            throw new AppException(504, "AI phản hồi quá lâu. Vui lòng thử lại.");
        }
        catch (HttpRequestException ex)
        {
            await LogAsync(uid, action, provider, 0, 0, sw, false, ex.Message);
            throw new AppException(502, "Không kết nối được tới dịch vụ AI.");
        }
    }

    private async Task LogAsync(string uid, string action, IAiProvider p, int pt, int ct, Stopwatch sw, bool ok, string? err)
    {
        _logger.LogInformation("AI {Action} user={User} provider={Provider} model={Model} tokens={Tokens} ms={Ms} ok={Ok}",
            action, uid, p.Name, p.Model, pt + ct, sw.ElapsedMilliseconds, ok);
        _db.AiUsageLogs.Add(new AiUsageLog
        {
            UserId = uid,
            Action = action,
            Provider = p.Name,
            Model = p.Model,
            PromptTokens = pt,
            CompletionTokens = ct,
            DurationMs = (int)sw.ElapsedMilliseconds,
            Success = ok,
            Error = err is null ? null : PromptBuilder.Clip(err, 500)
        });
        await _db.SaveChangesAsync(CancellationToken.None);
    }

    private static string ValidateReply(string text)
    {
        var t = (text ?? string.Empty).Trim();
        if (t.Length == 0) throw new AppException(502, "AI trả về câu trả lời rỗng. Hãy thử lại.");
        return PromptBuilder.Clip(t, 8000);
    }

    private async Task EnsureBudgetAsync(string uid, CancellationToken ct)
    {
        if (await TokensToday(uid, ct) >= _o.DailyTokenLimitPerUser)
            throw new AppException(429, "Bạn đã dùng hết hạn mức AI trong ngày. Hãy quay lại vào ngày mai.");
    }

    private async Task<long> TokensToday(string uid, CancellationToken ct)
    {
        var day = DateTime.UtcNow.Date;
        return await _db.AiUsageLogs.AsNoTracking().Where(l => l.UserId == uid && l.CreatedAt >= day)
            .SumAsync(l => (long)(l.PromptTokens + l.CompletionTokens), ct);
    }
}
