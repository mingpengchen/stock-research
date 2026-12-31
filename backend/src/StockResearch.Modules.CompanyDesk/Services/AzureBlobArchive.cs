using System.Security.Cryptography;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using StockResearch.Core.Interfaces;

namespace StockResearch.Modules.CompanyDesk.Services;

public sealed class AzureBlobArchive(BlobServiceClient blobServiceClient) : IBlobArchive
{
    public const string FilingsContainer = "filings-original";
    public const string RawSnapshotsContainer = "raw-snapshots";

    public async Task<BlobUploadResult> UploadAsync(
        string container,
        string blobPath,
        Stream content,
        string contentType,
        CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes));

        var containerClient = blobServiceClient.GetBlobContainerClient(container);
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);

        var blobClient = containerClient.GetBlobClient(blobPath);
        var alreadyExisted = await blobClient.ExistsAsync(ct);
        if (!alreadyExisted)
        {
            using var uploadStream = new MemoryStream(bytes);
            await blobClient.UploadAsync(
                uploadStream,
                new BlobHttpHeaders { ContentType = contentType },
                cancellationToken: ct);
        }

        return new BlobUploadResult(container, blobPath, sha256, bytes.LongLength, alreadyExisted);
    }

    public async Task<Stream?> DownloadAsync(string container, string blobPath, CancellationToken ct = default)
    {
        var containerClient = blobServiceClient.GetBlobContainerClient(container);
        var blobClient = containerClient.GetBlobClient(blobPath);
        if (!await blobClient.ExistsAsync(ct))
        {
            return null;
        }

        var ms = new MemoryStream();
        await blobClient.DownloadToAsync(ms, ct);
        ms.Position = 0;
        return ms;
    }

    public async Task<bool> ExistsAsync(string container, string blobPath, CancellationToken ct = default)
    {
        var containerClient = blobServiceClient.GetBlobContainerClient(container);
        var blobClient = containerClient.GetBlobClient(blobPath);
        return await blobClient.ExistsAsync(ct);
    }
}
