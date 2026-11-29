using FileUpload.Providers;

namespace FileUpload;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var sourcePath = string.Empty;
        var destPath = string.Empty;
        var download = false;
        using (var provider = GetProvider(args, out sourcePath, out destPath, out download))
        {
            // Do stuff here
            if (download)
            {
                await using var fs = new FileStream(destPath, FileMode.CreateNew);
                await provider.DownloadFileAsync(sourcePath, fs);
            }
            else
            {
                await using var fs = new FileStream(sourcePath, FileMode.Open);
                await provider.UploadFileAsync(destPath, fs);
            }
        }
    }

    private static IFileProvider GetProvider(string[] args, out string sourcePath, out string destPath,
        out bool download)
    {
        var provider = string.Empty;
        sourcePath = string.Empty;
        destPath = string.Empty;
        download = false;

        bool verbose = false;

        // SFTP
        var sftpUsername = string.Empty;
        var sftpPassword = string.Empty;
        var sftpHost = string.Empty;
        var sftpPort = string.Empty;
        var sftpHostKey = string.Empty;
        var sftpPrivateKey = string.Empty;
        var sftpPrivateKeyPassphrase = string.Empty;
        var sftpDirect = false;
        // FILE SYSTEM
        var fsRoot = string.Empty;
        // AZURE
        var azureConnectionString = string.Empty;
        var azureContainer = string.Empty;
        // BOX
        var boxJsonConfigPath = string.Empty;
        var boxJsonConfigAsString = string.Empty;
        bool boxPermitFileModification = false;
        // S3 compatible
        var s3ConnectionString = string.Empty;
        var s3Bucket = string.Empty;

        if (args.Length <= 2)
        {
            PrintHelp();
            Environment.Exit(0);
        }

        for (var i = 0; i < args.Length; i++)
            if (args[i] == "--provider")
            {
                provider = args[i + 1];
            }
            else if (args[i] == "--sourcepath")
            {
                sourcePath = args[i + 1];
            }
            else if (args[i] == "--destpath")
            {
                destPath = args[i + 1];
            }
            else if (args[i] == "--sftpusername")
            {
                sftpUsername = args[i + 1];
            }
            else if (args[i] == "--sftppassword")
            {
                sftpPassword = args[i + 1];
            }
            else if (args[i] == "--sftphost")
            {
                sftpHost = args[i + 1];
            }
            else if (args[i] == "--sftpport")
            {
                sftpPort = args[i + 1];
            }
            else if (args[i] == "--sftphostkey")
            {
                sftpHostKey = args[i + 1];
            }
            else if (args[i] == "--sftpprivatekey")
            {
                sftpPrivateKey = args[i + 1];
            }
            else if (args[i] == "--sftpprivatekeypassphrase")
            {
                sftpPrivateKeyPassphrase = args[i + 1];
            }
            else if (args[i] == "--sftp-direct")
            {
                sftpDirect = true;
            }
            else if (args[i] == "--fsroot")
            {
                fsRoot = args[i + 1];
            }
            else if (args[i] == "--azureconnectionstring")
            {
                azureConnectionString = args[i + 1];
            }
            else if (args[i] == "--azurecontainer")
            {
                azureContainer = args[i + 1];
            }
            else if (args[i] == "--boxjsonconfigpath")
            {
                boxJsonConfigPath = args[i + 1];
            }
            else if (args[i] == "--boxjsonconfigstring")
            {
                boxJsonConfigAsString = args[i + 1];
            }
            else if (args[i] == "--download")
            {
                download = true;
            }
            else if (args[i] == "--box-permit-file-update")
            {
                boxPermitFileModification = true;
            }
            else if (args[i] == "--verbose")
            {
                verbose = true;
            }
            else if (args[i] == "--s3-connectionstring")
            {
                s3ConnectionString = args[i + 1];
            }
            else if (args[i] == "--s3-bucket")
            {
                s3Bucket = args[i + 1];
            }
            else if (args[i] == "/?" || args[i] == "-help" || args[i] == "help" || args[i] == "--help")
            {
                PrintHelp();
                Environment.Exit(0);
            }


        switch (provider)
        {
            case "sftp":
                return new Sftp(new FileUpload.Storage.SftpFileStoreOptions
                {
                    Host = sftpHost,
                    Port = string.IsNullOrWhiteSpace(sftpPort) ? 22 : Convert.ToInt32(sftpPort),
                    Username = sftpUsername,
                    Password = string.IsNullOrEmpty(sftpPassword) ? null : sftpPassword,
                    PrivateKeyPath = string.IsNullOrEmpty(sftpPrivateKey) ? null : sftpPrivateKey,
                    PrivateKeyPassphrase = string.IsNullOrEmpty(sftpPrivateKeyPassphrase) ? null : sftpPrivateKeyPassphrase,
                    HostKeySha256 = string.IsNullOrEmpty(sftpHostKey) ? null : sftpHostKey,
                    AtomicUpload = !sftpDirect
                });
            case "filesystem":
                return new FileSystemProvider(fsRoot);
            case "azureblob":
                var connectionString = azureConnectionString;
                var container = azureContainer;
                return new AzureBlob(connectionString, container);
            case "box":
                if (!string.IsNullOrWhiteSpace(boxJsonConfigPath))
                    boxJsonConfigAsString = File.ReadAllText(boxJsonConfigPath);

                return new Providers.Box(boxJsonConfigAsString, boxPermitFileModification, verbose);
            case "minio":
            case "s3":
                // Expecting connection string like: endpoint=play.min.io;accesskey=KEY;secretkey=SECRET;secure=true;region=us-east-1
                return new S3MinioProvider(s3ConnectionString, s3Bucket);
            default:
                return null;
        }
    }

    private static void PrintHelp()
    {
        Console.WriteLine("Select a provider");
        Console.WriteLine(
            "  --provider <the type> --sourcepath \"/path/to/local/file/to/upload/filename.ext\" --destpath \"/path/on/destination/server/filename.ext\"");
        Console.WriteLine("  Available types:  sftp, azureblob, box, minio, s3, filesystem");
        Console.WriteLine("  This tool defaults to uploading files.");
        Console.WriteLine("  To switch to downloads set --download");
        Console.WriteLine("");
        Console.WriteLine("sftp options");
        Console.WriteLine("  --sftpusername \"<username>\"");
        Console.WriteLine("  --sftppassword \"<password>\"");
        Console.WriteLine("  --sftphost \"<host>\"");
        Console.WriteLine("  --sftpport <port>                       (default 22)");
        Console.WriteLine("  --sftpprivatekey \"<path>\"              instead of, or as well as, a password");
        Console.WriteLine("  --sftpprivatekeypassphrase \"<passphrase>\"");
        Console.WriteLine("  --sftphostkey \"SHA256:...\"             the server's key fingerprint, as ssh-keygen -lf prints it;");
        Console.WriteLine("                                          a server presenting another key is refused");
        Console.WriteLine("  --sftp-direct                           write straight to the destination name, for servers");
        Console.WriteLine("                                          that refuse renames (by default a file is written");
        Console.WriteLine("                                          under a temporary name and renamed when complete)");
        Console.WriteLine("");
        Console.WriteLine("azureblob options");
        Console.WriteLine("  --azureconnectionstring \"<connectionstring>\"");
        Console.WriteLine("  --azurecontainer \"<container>\"");
        Console.WriteLine("");
        Console.WriteLine("box options");
        Console.WriteLine("  --boxjsonconfigpath \"<filepath to json config>\"");
        Console.WriteLine("  --boxjsonconfigstring \"<ready to use json string instead of filepath>\"");
        Console.WriteLine("  --box-permit-file-update");
        Console.WriteLine("      If a file exists with the same name in the destination folder then it will be overwritten");
        Console.WriteLine("");
        Console.WriteLine("s3 options");
        Console.WriteLine("  --s3-connectionstring \"endpoint=play.min.io;accesskey=KEY;secretkey=SECRET;secure=true;region=us-east-1\"");
        Console.WriteLine("  --s3-bucket \"<bucket-name>\"");
        Console.WriteLine("  region defaults to us-east-1 if omitted");
        Console.WriteLine("  optional: pathstyle=false;partsizemb=16;downloadchunkmb=64;createbucket=false");
        Console.WriteLine("  uploads stream in parts, so files of any size use bounded memory");
        Console.WriteLine("");
        Console.WriteLine("filesystem options");
        Console.WriteLine("  --fsroot \"<folder>\"                     a local folder or a mounted share");
        Console.WriteLine("");
        Console.WriteLine("Examples");
        Console.WriteLine("");
        Console.WriteLine(
            "./FileUploader.exe --provider box --boxjsonconfigpath \"/some/local/path/boxconfig.json\"");
    }
}