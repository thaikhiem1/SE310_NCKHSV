namespace NckhManagement.Api.Services.DuplicateChecks;

/// <summary>Các độ đo giống nhau giữa hai văn bản đã tách từ. Thuần logic, kiểm thử được không cần database.</summary>
public static class SimilarityCalculator
{
    /// <summary>
    /// Độ giống tên theo Jaccard trên bigram từ (thang 0–1). Nếu một trong hai tên có dưới 3 từ thì cả hai
    /// dùng từng từ riêng, để tránh so tập bigram với tập từ đơn.
    /// </summary>
    public static double TitleSimilarity(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        var useUnigrams = a.Count < 3 || b.Count < 3;
        var setA = Grams(a, useUnigrams);
        var setB = Grams(b, useUnigrams);
        if (setA.Count == 0 && setB.Count == 0) return 0;

        var intersection = setA.Count(setB.Contains);
        var union = setA.Count + setB.Count - intersection;
        return union == 0 ? 0 : (double)intersection / union;
    }

    /// <summary>
    /// Cosine TF-IDF giữa <paramref name="query"/> và từng văn bản trong <paramref name="docs"/> (thang 0–1).
    /// IDF tính trên cả tập gồm query và docs; vì vậy điểm phụ thuộc kho, và kết quả được lưu cố định khi gửi.
    /// </summary>
    public static IReadOnlyList<double> ContentSimilarities(
        IReadOnlyList<string> query, IReadOnlyList<IReadOnlyList<string>> docs)
    {
        var corpus = new List<IReadOnlyList<string>>(docs.Count + 1) { query };
        corpus.AddRange(docs);

        var documentFrequency = new Dictionary<string, int>();
        foreach (var doc in corpus)
            foreach (var term in doc.Distinct())
                documentFrequency[term] = documentFrequency.GetValueOrDefault(term) + 1;

        var n = corpus.Count;
        var vectors = corpus.Select(doc => Vectorize(doc, documentFrequency, n)).ToList();

        var queryVector = vectors[0];
        var result = new double[docs.Count];
        for (var i = 0; i < docs.Count; i++) result[i] = Cosine(queryVector, vectors[i + 1]);
        return result;
    }

    /// <summary>
    /// Gộp độ giống tên và nội dung (đều thang 0–1) thành tỷ lệ chung theo thang 0–100, làm tròn 2 chữ số.
    /// Thiếu nội dung ở một trong hai bên thì chỉ dùng tên.
    /// </summary>
    public static double Combine(double title, double? content, DuplicateCheckOptions options)
    {
        var titlePercent = title * 100;
        var overall = content is null
            ? titlePercent
            : (options.TitleWeight * titlePercent + options.ContentWeight * content.Value * 100)
              / (options.TitleWeight + options.ContentWeight);

        if (titlePercent > options.ExactTitlePercent) overall = Math.Max(overall, titlePercent);
        return Round(Math.Clamp(overall, 0, 100));
    }

    public static double Round(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static HashSet<string> Grams(IReadOnlyList<string> tokens, bool unigrams)
    {
        if (unigrams) return tokens.ToHashSet();
        var grams = new HashSet<string>();
        for (var i = 0; i + 1 < tokens.Count; i++) grams.Add(tokens[i] + " " + tokens[i + 1]);
        return grams;
    }

    private static Dictionary<string, double> Vectorize(
        IReadOnlyList<string> doc, Dictionary<string, int> documentFrequency, int documentCount)
    {
        var vector = new Dictionary<string, double>();
        foreach (var group in doc.GroupBy(term => term))
        {
            var idf = Math.Log((documentCount + 1.0) / (documentFrequency[group.Key] + 1.0)) + 1.0;
            vector[group.Key] = group.Count() * idf;
        }
        return vector;
    }

    private static double Cosine(Dictionary<string, double> u, Dictionary<string, double> v)
    {
        double dot = 0;
        foreach (var (term, weight) in u)
            if (v.TryGetValue(term, out var other)) dot += weight * other;

        var normU = Math.Sqrt(u.Values.Sum(x => x * x));
        var normV = Math.Sqrt(v.Values.Sum(x => x * x));
        return normU == 0 || normV == 0 ? 0 : dot / (normU * normV);
    }
}
