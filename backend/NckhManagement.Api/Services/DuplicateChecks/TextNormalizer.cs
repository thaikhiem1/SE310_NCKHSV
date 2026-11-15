using System.Globalization;
using System.Text;

namespace NckhManagement.Api.Services.DuplicateChecks;

/// <summary>Chuẩn hóa văn bản tiếng Việt để so sánh. Thuần logic, kiểm thử được không cần database.</summary>
public static class TextNormalizer
{
    /// <summary>
    /// Tách từ: chữ thường, bỏ dấu câu, loại từ dừng (so khớp khi còn dấu để "tài" khác "tại"),
    /// rồi mới bỏ dấu tiếng Việt khỏi các từ còn lại.
    /// </summary>
    public static IReadOnlyList<string> Tokenize(string? text, IReadOnlySet<string> stopWords)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];

        var lowered = text.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var tokens = new List<string>();
        var word = new StringBuilder();

        void Flush()
        {
            if (word.Length == 0) return;
            var value = word.ToString();
            word.Clear();
            if (!stopWords.Contains(value)) tokens.Add(RemoveDiacritics(value));
        }

        foreach (var ch in lowered)
        {
            if (char.IsLetterOrDigit(ch)) word.Append(ch);
            else Flush();
        }
        Flush();
        return tokens;
    }

    /// <summary>Bỏ dấu tiếng Việt: "Hệ thống" thành "he thong", "đề tài" thành "de tai".</summary>
    public static string RemoveDiacritics(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(ch switch { 'đ' => 'd', 'Đ' => 'D', _ => ch });
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
