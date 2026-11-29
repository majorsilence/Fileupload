using System.Security.Cryptography;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FileUpload.Providers;

namespace FileUpload.Tests;

/// <summary>
/// The command line's providers, on the shared stores: the paths it has always taken, and
/// files larger than one S3 part from a stream that cannot seek.
/// </summary>
[TestFixture]
public class ProviderTests
{
    private IContainer? _s3;
    private IContainer? _sftp;

    [OneTimeSetUp]
    public async Task Start()
    {
        try
        {
            _s3 = new ContainerBuilder("rustfs/rustfs:latest")
                .WithEnvironment("RUSTFS_ACCESS_KEY", "fileupload")
                .WithEnvironment("RUSTFS_SECRET_KEY", "fileupload-secret")
                .WithPortBinding(9000, true)
                .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPath("/health").ForPort(9000)))
                .Build();
            _sftp = new ContainerBuilder("atmoz/sftp:alpine")
                .WithCommand("fileupload:fileupload-secret:::upload")
                .WithPortBinding(22, true)
                .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server listening on"))
                .Build();
            await Task.WhenAll(_s3.StartAsync(), _sftp.StartAsync());
        }
        catch (Exception ex)
        {
            Assert.Ignore($"Containers unavailable: {ex.Message}");
        }
    }

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_s3 is not null) await _s3.DisposeAsync();
        if (_sftp is not null) await _sftp.DisposeAsync();
    }

    private static byte[] Bytes(int n)
    {
        var b = new byte[n];
        new Random(n).NextBytes(b);
        return b;
    }

    private static async Task RoundTrip(IFileProvider provider, string path, byte[] data)
    {
        await provider.UploadFileAsync(path, FileStoreContractTests.ForwardOnly(new MemoryStream(data)));
        using var back = new MemoryStream();
        await provider.DownloadFileAsync(path, back);
        Assert.That(SHA256.HashData(back.ToArray()), Is.EqualTo(SHA256.HashData(data)));
    }

    [Test]
    public async Task S3_CreatesTheBucket_AndStreamsAFileLargerThanOnePart()
    {
        using var s3 = new S3MinioProvider(
            $"endpoint={_s3!.Hostname}:{_s3.GetMappedPublicPort(9000)};accesskey=fileupload;secretkey=fileupload-secret;secure=false;partsizemb=5",
            "fileupload-" + Guid.NewGuid().ToString("N")[..8]);
        await RoundTrip(s3, "/folder/big.bin", Bytes(11 * 1024 * 1024 + 17));
        await RoundTrip(s3, "small.txt", Bytes(10));
    }

    [Test]
    public async Task Sftp_TakesAbsoluteAndRelativePaths()
    {
        // The container chroots each user into their home, so "/upload" is its absolute path.
        await Sftp_RoundTrips();
    }

    private async Task Sftp_RoundTrips()
    {
        using var sftp = new Sftp(_sftp!.Hostname, _sftp.GetMappedPublicPort(22), "fileupload", "fileupload-secret");
        await RoundTrip(sftp, "/upload/abs/file.bin", Bytes(300_000));
        await RoundTrip(sftp, "upload/rel/file.bin", Bytes(300_001));
    }

    [Test]
    public async Task Sftp_Direct_WritesStraightToTheName()
    {
        using var sftp = new Sftp(new FileUpload.Storage.SftpFileStoreOptions
        {
            Host = _sftp!.Hostname,
            Port = _sftp.GetMappedPublicPort(22),
            Username = "fileupload",
            Password = "fileupload-secret",
            AllowAnyHostKey = true,
            AtomicUpload = false
        });
        await RoundTrip(sftp, "upload/direct/file.bin", Bytes(123_456));
    }

    [Test]
    public async Task FileSystem_RoundTrips()
    {
        var root = Path.Combine(Path.GetTempPath(), "fileupload-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var fs = new FileSystemProvider(root);
            await RoundTrip(fs, "/a/b/file.bin", Bytes(2_000_000));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
