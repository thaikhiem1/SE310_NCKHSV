using Microsoft.Extensions.Options;

namespace NckhManagement.Api.Services.Files;

public sealed class DocumentConverterOptions
{
    public const string SectionName = "Converter";
    /// <summary>Địa chỉ dịch vụ chuyển đổi (Gotenberg chạy LibreOffice).</summary>
    public string Url { get; set; } = "http://localhost:3000";
    public int TimeoutSeconds { get; set; } = 60;
}

public sealed class DocumentConversionException(string message, Exception? inner = null) : Exception(message, inner);

public interface IDocumentConverter
{
    /// <summary>Chuyển file DOCX sang PDF. Ném <see cref="DocumentConversionException"/> nếu lỗi hoặc quá thời gian.</summary>
    Task<byte[]> DocxToPdfAsync(Stream docx, string fileName, CancellationToken ct);
    Task<byte[]> HtmlToPdfAsync(string html, CancellationToken ct);
}

public sealed class GotenbergDocumentConverter(HttpClient http, IOptions<DocumentConverterOptions> options) : IDocumentConverter
{
    public Task<byte[]> HtmlToPdfAsync(string html, CancellationToken ct) =>
        ConvertAsync(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(html)), "index.html", "text/html", "/forms/chromium/convert/html", ct);

    public Task<byte[]> DocxToPdfAsync(Stream docx, string fileName, CancellationToken ct) =>
        ConvertAsync(docx, fileName, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "/forms/libreoffice/convert", ct);

    private async Task<byte[]> ConvertAsync(Stream input, string fileName, string contentType, string endpoint, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));
        try
        {
            using var form = new MultipartFormDataContent();
            var file = new StreamContent(input);
            file.Headers.ContentType = new(contentType);
            form.Add(file, "files", fileName);
            using var response = await http.PostAsync(endpoint, form, timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw new DocumentConversionException($"Dịch vụ chuyển đổi trả về {(int)response.StatusCode}.");
            var bytes = await response.Content.ReadAsByteArrayAsync(timeout.Token);
            if (!bytes.AsSpan().StartsWith("%PDF-"u8)) throw new DocumentConversionException("Dịch vụ không trả về PDF hợp lệ.");
            return bytes;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DocumentConversionException("Chuyển đổi sang PDF quá thời gian.");
        }
        catch (HttpRequestException error)
        {
            throw new DocumentConversionException("Không kết nối được dịch vụ chuyển đổi PDF.", error);
        }
    }
}
