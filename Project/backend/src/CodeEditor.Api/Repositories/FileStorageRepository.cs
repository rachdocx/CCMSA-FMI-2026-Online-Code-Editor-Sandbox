using System;
using Azure;
using Azure.Storage.Blobs;
using CodeEditor_Api.Models;

namespace CodeEditor_Api.Repositories;

public class FileStorageRepository
{
    private readonly BlobContainerClient _container;

    public FileStorageRepository(BlobContainerClient container)
    {
        _container = container;
    }

    public async Task<string> DownloadContentAsync(Files file)
    {
        try
        {
            var result = await _container.GetBlobClient(file.BlobName).DownloadContentAsync();
            return result.Value.Content.ToString();
        }
        catch(RequestFailedException ex) when (ex.Status == 404)
        {
            return "";
        }
    }

    public async Task UploadAsync(Files file, string content)
    {
        await _container.GetBlobClient(file.BlobName).UploadAsync(BinaryData.FromString(content), overwrite: true);
    }

    public async Task DeleteAsync(Files file)
    {
        await _container.GetBlobClient(file.BlobName).DeleteIfExistsAsync();
    }
}
