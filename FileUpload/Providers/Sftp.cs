using FileUpload.Storage;

namespace FileUpload.Providers;

/// <summary>
/// SSH file transfer protocol, over FileUpload.Storage.SftpFileStore: async transfers,
/// downloads that resume after a dropped connection, and host key pinning.
/// </summary>
public class Sftp : IFileProvider
{
    private readonly SftpFileStoreOptions _options;
    private SftpFileStore? _absolute;
    private SftpFileStore? _relative;
    private bool disposed;

    public Sftp(string host, int port, string username, string password)
        : this(new SftpFileStoreOptions { Host = host, Port = port, Username = username, Password = password })
    {
    }

    /// <param name="options">
    /// Connection details. With no <see cref="SftpFileStoreOptions.HostKeySha256"/> any host
    /// key is accepted, as this tool always has, with a warning; pin one to refuse a server
    /// presenting another key.
    /// </param>
    public Sftp(SftpFileStoreOptions options)
    {
        _options = options;
        if (string.IsNullOrWhiteSpace(_options.HostKeySha256) && !_options.AllowAnyHostKey)
        {
            Console.Error.WriteLine("warning: the SFTP server's host key is not pinned (--sftphostkey); any key is accepted.");
            _options.AllowAnyHostKey = true;
        }
    }

    public Task DownloadFileAsync(string path, Stream output)
    {
        var (store, key) = Resolve(path);
        return store.DownloadAsync(key, output);
    }

    public Task UploadFileAsync(string path, Stream input)
    {
        var (store, key) = Resolve(path);
        return store.UploadAsync(key, input);
    }

    // An absolute path is from the server's root; a relative one from the login folder.
    private (SftpFileStore Store, string Key) Resolve(string path)
    {
        if (path.StartsWith('/'))
            return (_absolute ??= new SftpFileStore(With("/")), path.TrimStart('/'));
        return (_relative ??= new SftpFileStore(With(".")), path);
    }

    private SftpFileStoreOptions With(string root) => new()
    {
        Host = _options.Host,
        Port = _options.Port,
        Username = _options.Username,
        Password = _options.Password,
        PrivateKeyPath = _options.PrivateKeyPath,
        PrivateKeyPassphrase = _options.PrivateKeyPassphrase,
        HostKeySha256 = _options.HostKeySha256,
        AllowAnyHostKey = _options.AllowAnyHostKey,
        AtomicUpload = _options.AtomicUpload,
        MaxConnections = _options.MaxConnections,
        Timeout = _options.Timeout,
        MaxAttempts = _options.MaxAttempts,
        Root = root
    };

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposed)
            return;

        if (disposing)
        {
            _absolute?.Dispose();
            _relative?.Dispose();
        }

        disposed = true;
    }
}
