using NckhManagement.Api.Models.DTOs.DuplicateChecks;

namespace NckhManagement.Api.Services.DuplicateChecks;

/// <summary>Tính tỷ lệ trùng của một đề tài với danh sách ứng viên trong kho. Thuần logic, không đụng database.</summary>
public static class DuplicateScorer
{
    /// <summary>
    /// Trả về mọi ứng viên kèm tỷ lệ, sắp giảm dần theo tỷ lệ rồi theo mã đề tài.
    /// Nội dung chỉ được dùng khi cả hai bên đều có mô tả hoặc mục tiêu, nếu không chỉ so theo tên.
    /// </summary>
    public static IReadOnlyList<DuplicateMatch> Rank(
        DuplicateCheckInput input, IReadOnlyList<KhoCandidate> kho, DuplicateCheckOptions options)
    {
        if (kho.Count == 0) return [];

        var stopWords = options.EffectiveStopWords();
        var queryTitle = TextNormalizer.Tokenize(input.TenDeTai, stopWords);
        var queryContent = TextNormalizer.Tokenize(Join(input.MoTa, input.MucTieu), stopWords);
        var candidateContents = kho
            .Select(c => TextNormalizer.Tokenize(Join(c.MoTa, c.MucTieu), stopWords))
            .ToList();

        var contentScores = queryContent.Count == 0
            ? null
            : SimilarityCalculator.ContentSimilarities(queryContent, candidateContents);

        var matches = new List<DuplicateMatch>(kho.Count);
        for (var i = 0; i < kho.Count; i++)
        {
            var candidate = kho[i];
            var title = SimilarityCalculator.TitleSimilarity(
                queryTitle, TextNormalizer.Tokenize(candidate.TenDeTai, stopWords));
            double? content = contentScores is not null && candidateContents[i].Count > 0 ? contentScores[i] : null;

            matches.Add(new DuplicateMatch(
                candidate.MaDeTai, candidate.TenDeTai, candidate.MaDot, candidate.DaLuuTru,
                SimilarityCalculator.Combine(title, content, options),
                SimilarityCalculator.Round(title * 100),
                content is null ? null : SimilarityCalculator.Round(content.Value * 100)));
        }

        return matches.OrderByDescending(m => m.TyLe).ThenBy(m => m.MaDeTai).ToList();
    }

    private static string Join(string? description, string? objective) =>
        string.Join(' ', new[] { description, objective }.Where(s => !string.IsNullOrWhiteSpace(s)));
}
