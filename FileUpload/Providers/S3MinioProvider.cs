using FileUpload.Storage;

// S3-compatible provider (AWS S3, MinIO, RustFS, …) over FileUpload.Storage.S3FileStore: raw
// HTTP and AWS Signature Version 4, no third-party packages. Uploads stream in parts, so a
// file of any size passes through in bounded memory; downloads resume after a dropped
// connection.
// Connection string format (semicolon-separated key=value):
//   endpoint=play.min.io;accesskey=KEY;secretkey=SECRET;secure=true;region=us-east-1
// Optional: pathstyle=false (virtual-hosted buckets), partsizemb=16, downloadchunkmb=64,
// createbucket=false (it is created when missing by default).

namespace FileUpload.Providers;

public class S3MinioProvider : IFileProvider
{
    private readonly S3FileStore _store;

    public S3MinioProvider(string connectionString, string bucket)
    {
        var settings = FileStoreFactory.Parse(connectionString);
        settings["bucket"] = bucket;
        if (!settings.ContainsKey("createbucket"))
            settings["createbucket"] = "true";
        try
        {
            _store = new S3FileStore(S3FileStoreOptions.FromSettings(settings));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException("Invalid S3 connection string. Requires endpoint, accesskey, and secretkey. " + ex.Message, ex);
        }
    }

    public Task UploadFileAsync(string blobName, Stream input) => _store.UploadAsync(Key(blobName), input);

    public Task DownloadFileAsync(string blobName, Stream output) => _store.DownloadAsync(Key(blobName), output);

    // Object keys are relative; "/folder/file.ext" and "folder/file.ext" name the same object.
    private static string Key(string path) => path.TrimStart('/');

    public void Dispose()
    {
        _store.Dispose();
        GC.SuppressFinalize(this);
    }
}
