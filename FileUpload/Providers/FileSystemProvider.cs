using FileUpload.Storage;

namespace FileUpload.Providers;

/// <summary>
/// A folder: a local disk, or an NFS/SMB share. Files are written beside their name and
/// renamed into place when complete, so a reader never sees half of one.
/// </summary>
public class FileSystemProvider : IFileProvider
{
    private readonly FileSystemFileStore _store;

    public FileSystemProvider(string root)
    {
        _store = new FileSystemFileStore(root);
    }

    public Task UploadFileAsync(string path, Stream input) => _store.UploadAsync(path.TrimStart('/'), input);

    public Task DownloadFileAsync(string path, Stream output) => _store.DownloadAsync(path.TrimStart('/'), output);

    public void Dispose()
    {
        _store.Dispose();
        GC.SuppressFinalize(this);
    }
}
