using System.Text.RegularExpressions;
using NckhManagement.Api.Models.DTOs.Notifications;

namespace NckhManagement.Api.Services.Notifications;

// Plain text only. Không thực thi code, HTML hay biểu thức từ nội dung mẫu.
public sealed class NotificationTemplateRenderer
{
    public const int MaxVariables = 50;
    private static readonly Regex Placeholder = new(@"\{([A-Za-z][A-Za-z0-9_]*)\}",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public IReadOnlyList<string> GetVariables(string title, string body) =>
        Placeholder.Matches(title + "\n" + body).Select(m => m.Groups[1].Value)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    public void Validate(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 250 ||
            string.IsNullOrWhiteSpace(body) || body.Trim().Length > 10000)
            throw new NotificationException(400, "Tiêu đề cần 1–250 ký tự, nội dung cần 1–10.000 ký tự.");
        var remainder = Placeholder.Replace(title + "\n" + body, string.Empty);
        if (remainder.Contains('{') || remainder.Contains('}'))
            throw new NotificationException(400, "Biến phải có dạng {TenBien}, chỉ gồm chữ Latin, số và dấu gạch dưới.");
        if (GetVariables(title, body).Count > MaxVariables)
            throw new NotificationException(400, $"Mẫu chỉ được chứa tối đa {MaxVariables} biến khác nhau, bao gồm TenNguoiNhan.");
    }

    public RenderedNotification Render(string title, string body, IReadOnlyDictionary<string, string> values)
    {
        Validate(title, body);
        if (values is null || values.Count > MaxVariables || values.Any(x => x.Value is null || x.Value.Length > 10000))
            throw new NotificationException(400, $"Tối đa {MaxVariables} biến, mỗi giá trị tối đa 10.000 ký tự.");
        var missing = GetVariables(title, body).Where(x => !values.ContainsKey(x)).ToArray();
        if (missing.Length > 0)
            throw new NotificationException(400, "Thiếu giá trị cho biến: " + string.Join(", ", missing));
        var result = new RenderedNotification(
            Placeholder.Replace(title, m => values[m.Groups[1].Value]),
            Placeholder.Replace(body, m => values[m.Groups[1].Value]));
        if (result.TieuDe.Length > 250 || result.NoiDung.Length > 10000)
            throw new NotificationException(400, "Nội dung sau khi điền biến vượt giới hạn độ dài.");
        return result;
    }
}
