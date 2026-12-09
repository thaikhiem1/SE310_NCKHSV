using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace NckhManagement.Api.Services.Files;

/// <summary>Cấu hình kho lưu file (MinIO hoặc kho tương thích S3). Đọc từ mục <c>Storage</c>.</summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "Storage";
    public string Endpoint { get; set; } = "http://localhost:9000";
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string Bucket { get; set; } = "nckh-files";
}

public sealed record StoredFile(Stream Content, string ContentType);

/// <summary>Kho lưu file của hệ thống. Mọi nơi lưu hoặc đọc file đều đi qua đây để sau này đổi nơi lưu chỉ sửa một chỗ.</summary>
public interface IFileStorage
{
    Task PutAsync(string key, Stream content, string contentType, CancellationToken ct);
    Task<StoredFile> GetAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
}

public sealed class S3FileStorage : IFileStorage, IDisposable
{
    private readonly AmazonS3Client client;
    private readonly string bucket;
    private readonly SemaphoreSlim bucketLock = new(1, 1);
    private bool bucketReady;

    public S3FileStorage(IOptions<FileStorageOptions> options)
    {
        var value = options.Value;
        bucket = value.Bucket;
        client = new AmazonS3Client(
            new Amazon.Runtime.BasicAWSCredentials(value.AccessKey, value.SecretKey),
            new AmazonS3Config { ServiceURL = value.Endpoint, ForcePathStyle = true });
    }

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        await EnsureBucketAsync(ct);
        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false
        }, ct);
    }

    public async Task<StoredFile> GetAsync(string key, CancellationToken ct)
    {
        var response = await client.GetObjectAsync(bucket, key, ct);
        return new StoredFile(response.ResponseStream, response.Headers.ContentType ?? "application/octet-stream");
    }

    public async Task DeleteAsync(string key, CancellationToken ct) => await client.DeleteObjectAsync(bucket, key, ct);

    private async Task EnsureBucketAsync(CancellationToken ct)
    {
        if (bucketReady) return;
        await bucketLock.WaitAsync(ct);
        try
        {
            if (bucketReady) return;
            var buckets = await client.ListBucketsAsync(ct);
            if (!buckets.Buckets.Any(b => b.BucketName == bucket))
                await client.PutBucketAsync(bucket, ct);
            bucketReady = true;
        }
        finally { bucketLock.Release(); }
    }

    public void Dispose() { client.Dispose(); bucketLock.Dispose(); }
}
