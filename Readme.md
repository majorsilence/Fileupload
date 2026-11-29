# Fileupload

Small console app to upload and download files with sftp, S3-compatible stores (AWS S3, MinIO,
RustFS…), azure blob, box.com and a plain folder.

Files of any size stream through in bounded memory: S3 uploads go in parts, downloads resume
after a dropped connection, and sftp and folder uploads are written under a temporary name and
renamed into place when complete.

The sftp, S3 and folder providers (`FileUpload/Storage`) are kept as source in both this
repository and [CrystalCmd](https://github.com/majorsilence/CrystalCmd)
(`Majorsilence.CrystalCmd.Storage`), for a small dependency chain; a change to one belongs in
the other.

# Options

## Select a provider, source, and destination

--provider <the type> --sourcepath "/path/to/local/file/to/upload/filename.ext" --destpath "/path/on/destination/server/filename.ext"

- Available provider types:  **sftp**, **s3** (or **minio**), **azureblob**, **box**, **filesystem**
- This tool defaults to uploading files.
- To switch to downloads set **--download**


## sftp options
  **--sftpusername** "<username>"
  **--sftppassword** "<password>"
  **--sftphost** "<host>"
  **--sftpport** <port> (default 22)
  **--sftpprivatekey** "<path>" and **--sftpprivatekeypassphrase** "<passphrase>", instead of or as well as a password
  **--sftphostkey** "SHA256:…" the server's host key fingerprint, as `ssh-keygen -lf` prints it.
    A server presenting another key is refused. Without it any key is accepted, with a warning.
  **--sftp-direct** write straight to the destination name, for servers that refuse renames

## s3 options
  **--s3-connectionstring** "endpoint=play.min.io;accesskey=KEY;secretkey=SECRET;secure=true;region=us-east-1"
  **--s3-bucket** "<bucket>"
  - optional in the connection string: `pathstyle=false` (virtual-hosted buckets, as AWS prefers),
    `partsizemb=16` (memory per upload), `downloadchunkmb=64`, `createbucket=false` (the bucket is
    created when missing by default)

## filesystem options
  **--fsroot** "<folder>" a local folder or a mounted share

## azureblob options
  **--azureconnectionstring** "<connectionstring>"
  --azurecontainer "<container>"

## box options
  - **--boxjsonconfigpath** "<filepath to json config>"
  - **--boxjsonconfigstring** "<ready to use json string instead of filepath>"
  - **--box-permit-file-update**
    - If a file exists with the same name in the destination folder then it will be overwritten


# Examples

box.com upload example

```bash
fileupload --provider box \
    --boxjsonconfigpath "/path/to/box_com_api_jwt_config.json" \
    --sourcepath "/path/to/source/file" \
    --destpath "/box/path/to/upload/file" \
    --box-permit-file-update
```

box.com download example

```bash
fileupload --provider box \
    --boxjsonconfigpath "/path/to/box_com_api_jwt_config.json" \
    --download \
    --sourcepath "/box/path/to/download/file/from"
    --destpath "/local/path/to/save/file"
```

