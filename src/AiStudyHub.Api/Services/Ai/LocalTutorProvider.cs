using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiStudyHub.Api.Services.Ai;

/// <summary>
/// Gia sư OFFLINE (không cần API key): xử lý trực tiếp nội dung bài học bằng thuật toán trích xuất
/// (chấm điểm câu theo từ khóa/tần suất). Dùng làm fallback để chức năng hỏi đáp / tóm tắt / quiz
/// vẫn hoạt động khi chưa cấu hình Gemini/OpenAI. Chất lượng thấp hơn LLM và được gắn nhãn rõ ràng.
/// </summary>
public class LocalTutorProvider : IAiProvider
{
    public string Name => "Local";
    public string Model => "extractive-tutor";
    public bool IsExternal => false;

    private static readonly HashSet<string> Stop = new(StringComparer.OrdinalIgnoreCase)
    {
        "và","của","là","có","cho","các","một","những","được","trong","với","này","khi","để","không","như","từ",
        "đã","sẽ","thì","mà","hay","cũng","nhưng","rất","nhiều","người","bài","học","the","and","for","with","that",
        "this","are","was","you","what","how","why","gì","sao","nào","thế","là gì","hãy","giải","thích","cho","biết"
    };

    public Task<AiCompletion> CompleteAsync(AiRequest r, CancellationToken ct)
    {
        var content = r.LessonContent ?? string.Empty;
        string text;
        if (string.IsNullOrWhiteSpace(content))
        {
            text = r.Task == AiTask.Quiz
                ? "{\"questions\":[]}"
                : "Chế độ ngoại tuyến cần một bài học làm ngữ cảnh. Hãy mở trợ lý từ trong trang bài học, " +
                  "hoặc cấu hình API key (Gemini/OpenAI) để hỏi đáp tự do.";
        }
        else
        {
            var sentences = Split(content);
            text = r.Task switch
            {
                AiTask.Summarize => Summarize(sentences, r.LessonTitle),
                AiTask.Quiz => Quiz(sentences, Math.Clamp(r.QuizCount, 1, 10)),
                _ => Answer(sentences, r.RawQuestion)
            };
        }
        return Task.FromResult(new AiCompletion(text, ProviderHttp.EstimateTokens(r.UserPrompt), ProviderHttp.EstimateTokens(text)));
    }

    // ---------------------------------------------------------------- helpers
    private static List<string> Split(string content) =>
        Regex.Split(content.Replace("\r", ""), @"(?<=[\.\!\?])\s+|\n+")
            .Select(s => s.Trim().TrimStart('#', '-', '*', ' ').Trim())
            .Where(s => s.Length >= 25)
            .ToList();

    private static List<string> Words(string s) =>
        Regex.Matches(s.ToLowerInvariant(), @"[\p{L}\p{N}]{3,}").Select(m => m.Value).Where(w => !Stop.Contains(w)).ToList();

    private static string Answer(List<string> sentences, string question)
    {
        var q = Words(question).ToHashSet();
        var ranked = sentences.Select((s, i) => (s, i, score: Words(s).Count(w => q.Contains(w))))
            .Where(x => x.score > 0).OrderByDescending(x => x.score).Take(3).OrderBy(x => x.i).ToList();
        if (ranked.Count == 0)
            return "Mình chưa tìm thấy nội dung liên quan đến câu hỏi trong bài học này. Bạn thử dùng từ khóa khác, " +
                   "hoặc cấu hình API key để được trả lời tự do bởi mô hình AI.\n\n_(Chế độ ngoại tuyến)_";
        var sb = new StringBuilder("Theo nội dung bài học, các ý liên quan nhất:\n\n");
        foreach (var x in ranked) sb.Append("- ").Append(x.s).Append('\n');
        sb.Append("\n_(Chế độ ngoại tuyến: trích xuất từ bài học, chưa dùng mô hình AI.)_");
        return sb.ToString();
    }

    private static string Summarize(List<string> sentences, string? title)
    {
        var freq = sentences.SelectMany(Words).GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
        var top = sentences.Select((s, i) => (s, i, score: Words(s).Sum(w => freq.GetValueOrDefault(w)) / Math.Sqrt(Math.Max(5, s.Length / 6.0))))
            .OrderByDescending(x => x.score).Take(Math.Min(5, sentences.Count)).OrderBy(x => x.i).ToList();
        var sb = new StringBuilder($"**Tóm tắt: {title}**\n\n");
        foreach (var x in top) sb.Append("- ").Append(x.s).Append('\n');
        sb.Append("\n_(Chế độ ngoại tuyến: tóm tắt trích xuất.)_");
        return sb.ToString();
    }

    private static string Quiz(List<string> sentences, int count)
    {
        var rng = new Random(sentences.Count * 31 + count);
        var vocab = sentences.SelectMany(Words).Where(w => w.Length >= 5).Distinct().ToList();
        var questions = new List<object>();
        foreach (var s in sentences.Where(s => s.Length is >= 40 and <= 260).OrderBy(_ => rng.Next()))
        {
            if (questions.Count >= count) break;
            var cands = Words(s).Where(w => w.Length >= 5).Distinct().OrderByDescending(w => w.Length).ToList();
            if (cands.Count == 0) continue;
            var answer = cands[0];
            var distract = vocab.Where(w => w != answer && !s.Contains(w, StringComparison.OrdinalIgnoreCase))
                .OrderBy(_ => rng.Next()).Take(3).ToList();
            if (distract.Count < 3) continue;

            var blanked = Regex.Replace(s, Regex.Escape(answer), "_____", RegexOptions.IgnoreCase);
            var options = distract.Append(answer).OrderBy(_ => rng.Next()).ToList();
            questions.Add(new
            {
                question = "Điền từ còn thiếu: " + blanked,
                options,
                correctIndex = options.IndexOf(answer),
                explanation = "Câu gốc trong bài: " + s
            });
        }
        return JsonSerializer.Serialize(new { questions });
    }
}
