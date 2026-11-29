using System.Net;
using Microsoft.Extensions.Options;
using NckhManagement.Api.Services.Files;
using Xunit;

namespace NckhManagement.Api.Tests.Completion;

public sealed class DocumentConverterTests
{
    private sealed class Stub(string body, HttpStatusCode code = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string? Path { get; private set; }
        public string? Content { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Path = request.RequestUri?.AbsolutePath;
            Content = await request.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(code) { Content = new StringContent(body) };
        }
    }
    [Fact] public async Task HtmlUsesChromiumAndReturnsPdf()
    {
        using var stub = new Stub("%PDF-1.7\nmock");
        using var http = new HttpClient(stub) { BaseAddress = new Uri("http://localhost:3000") };
        var converter = new GotenbergDocumentConverter(http, Options.Create(new DocumentConverterOptions()));
        var bytes = await converter.HtmlToPdfAsync("<html><body>Biên bản</body></html>", default);
        Assert.Equal("/forms/chromium/convert/html", stub.Path);
        Assert.Contains("index.html", stub.Content!);
        Assert.True(bytes.AsSpan().StartsWith("%PDF-"u8));
    }
    [Theory] [InlineData("not PDF", HttpStatusCode.OK)] [InlineData("error", HttpStatusCode.ServiceUnavailable)]
    public async Task InvalidPdfAndHttpFailureThrow(string body, HttpStatusCode code)
    {
        using var stub = new Stub(body, code);
        using var http = new HttpClient(stub) { BaseAddress = new Uri("http://localhost:3000") };
        var converter = new GotenbergDocumentConverter(http, Options.Create(new DocumentConverterOptions()));
        await Assert.ThrowsAsync<DocumentConversionException>(() => converter.HtmlToPdfAsync("<html></html>", default));
    }
}
