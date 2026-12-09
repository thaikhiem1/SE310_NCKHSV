namespace NckhManagement.Api.Services.Outlines;

public enum OutlineFileKind { Pdf, Docx }

/// <summary>Kiểm tra file đề cương nhóm nộp: đuôi file, dung lượng và nội dung thật (không chỉ tin đuôi). Thuần logic.</summary>
public static class OutlineFilePolicy
{
    public const long MaxBytes = 20L * 1024 * 1024;

    private static readonly byte[] PdfMagic = "%PDF-"u8.ToArray();
    private static readonly byte[] ZipMagic = [0x50, 0x4B, 0x03, 0x04];

    /// <returns>Loại file hợp lệ; <c>null</c> kèm <paramref name="error"/> nếu bị từ chối.</returns>
    public static OutlineFileKind? Validate(string? fileName, long length, ReadOnlySpan<byte> header, out string? error)
    {
        error = null;
        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (extension is not (".pdf" or ".docx"))
        {
            error = "Chỉ nhận file PDF hoặc DOCX.";
            return null;
        }
        if (length <= 0)
        {
            error = "File rỗng.";
            return null;
        }
        if (length > MaxBytes)
        {
            error = $"File vượt quá {MaxBytes / (1024 * 1024)} MB.";
            return null;
        }
        if (extension == ".pdf")
        {
            if (header.StartsWith(PdfMagic)) return OutlineFileKind.Pdf;
        }
        else if (header.StartsWith(ZipMagic)) return OutlineFileKind.Docx;
        error = "Nội dung file không khớp với đuôi file.";
        return null;
    }

    /// <summary>Tên file an toàn để hiển thị: bỏ đường dẫn, giới hạn độ dài.</summary>
    public static string SafeName(string? fileName)
    {
        var name = Path.GetFileName((fileName ?? "decuong").Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(name)) name = "decuong";
        return name.Length <= 150 ? name : name[^150..];
    }
}
