namespace NckhManagement.Api.Services.Outlines;

/// <summary>Chỉ ghi nhận HTTPS link Drive/Git, không tải URL từ Backend để tránh SSRF.</summary>
public static class OutlineLinkPolicy
{
    private static readonly HashSet<string> Hosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "drive.google.com", "docs.google.com", "github.com", "www.github.com",
        "gitlab.com", "www.gitlab.com", "bitbucket.org", "www.bitbucket.org"
    };

    public static string? Validate(string? value, out string? error)
    {
        error = null;
        var raw = value?.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            error = "Nhập liên kết Drive hoặc Git của đề cương.";
            return null;
        }
        if (raw.Length > 1000 || !Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !Hosts.Contains(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort)
        {
            error = "Chỉ chấp nhận URL HTTPS hợp lệ từ Google Drive, Google Docs, GitHub, GitLab hoặc Bitbucket (tối đa 1000 ký tự).";
            return null;
        }
        return uri.AbsoluteUri;
    }
}
