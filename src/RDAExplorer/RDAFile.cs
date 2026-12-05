using RDAExplorer.Misc;
using System;
using System.IO;

namespace RDAExplorer
{
    public class RDAFile
    {
        public string OverwrittenFilePath = "";
        public string FileName;
        public FileHeader.Version Version;
        public Flag Flags;
        public ulong Offset;
        public ulong UncompressedSize;
        public ulong CompressedSize;
        public DateTime TimeStamp;
        public BinaryReader BinaryFile;

        public void SetFile(string file)
        {
            FileInfo fileInfo = new FileInfo(file);
            OverwrittenFilePath = file;
            TimeStamp = fileInfo.LastWriteTime;
            Offset = 0;
            CompressedSize = (ulong)fileInfo.Length;
            UncompressedSize = (ulong)fileInfo.Length;
            FileStream fileStream = RDAFileStreamCache.Open(file);
            if (fileStream == null)
                return;
            BinaryFile = new BinaryReader(fileStream);
        }

        public byte[] GetData()
        {
            BinaryFile.BaseStream.Position = (long)Offset;
            byte[] numArray = BinaryFile.ReadBytes((int)CompressedSize);
            if (string.IsNullOrEmpty(OverwrittenFilePath))
            {
                if ((Flags & Flag.Encrypted) == Flag.Encrypted)
                    numArray = BinaryExtension.Decrypt(numArray, BinaryExtension.GetDecryptionSeed(Version));
                if ((Flags & Flag.Compressed) == Flag.Compressed)
                {
                    try
                    {
                        numArray = ZLib.ZLib.Uncompress(numArray, checked((int)UncompressedSize));
                    }
                    catch (InvalidDataException ex)
                    {
                        throw new InvalidDataException($"Cannot decompress '{FileName}': {ex.Message}", ex);
                    }
                }
            }
            return numArray;
        }

        public void ExtractToRoot(string folder)
        {
            // Archive paths always use forward slashes; normalize backslashes as well
            // so the same entry cannot escape the output directory on another OS.
            string relativePath = FileName.Replace('\\', '/');
            if (string.IsNullOrEmpty(relativePath) || relativePath.StartsWith("/") ||
                relativePath.Contains(':') || Path.IsPathRooted(relativePath))
                throw new InvalidDataException($"Invalid extraction path '{FileName}'.");

            string root = Path.GetFullPath(folder);
            if (!Path.EndsInDirectorySeparator(root))
                root += Path.DirectorySeparatorChar;
            string str = Path.GetFullPath(Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!str.StartsWith(root, comparison))
                throw new InvalidDataException($"Extraction path '{FileName}' escapes the output directory.");

            string directoryName = Path.GetDirectoryName(str);
            if (!Directory.Exists(directoryName))
                Directory.CreateDirectory(directoryName);
            Extract(str);
        }

        public void Extract(string destinationfile)
        {
            Console.WriteLine($"Extract: {this.FileName}");
            byte[] data = GetData();
            using (FileStream fileStream = new FileStream(destinationfile, FileMode.Create))
                fileStream.Write(data, 0, data.Length);
            new FileInfo(destinationfile).LastWriteTime = TimeStamp;
        }

        public static RDAFile FromUnmanaged(FileHeader.Version version, DirEntry dir, BlockInfo block, BinaryReader reader, RDAMemoryResidentHelper mrm)
        {
            RDAFile rdaFile = new RDAFile();
            rdaFile.FileName = dir.filename;
            rdaFile.Version = version;
            if ((block.flags & 4) != 4)
            {
                if ((block.flags & 1) == 1)
                    rdaFile.Flags |= Flag.Compressed;
                if ((block.flags & 2) == 2)
                    rdaFile.Flags |= Flag.Encrypted;
            }
            if ((block.flags & 4) == 4)
                rdaFile.Flags |= Flag.MemoryResident;
            if ((block.flags & 8) == 8)
                rdaFile.Flags |= Flag.Deleted;
            rdaFile.Offset = dir.offset;
            rdaFile.UncompressedSize = dir.filesize;
            rdaFile.CompressedSize = dir.compressed;
            rdaFile.TimeStamp = DateTimeExtension.FromTimeStamp(dir.timestamp);
            rdaFile.BinaryFile = mrm == null ? reader : new BinaryReader(mrm.Data);
            return rdaFile;
        }

        public static RDAFile Create(FileHeader.Version version, string file, string folderpath)
        {
            FileInfo fileInfo = new FileInfo(file);
            RDAFile rdaFile = new RDAFile();
            rdaFile.FileName = FileNameToRDAFileName(file, folderpath);
            rdaFile.Version = version;
            rdaFile.OverwrittenFilePath = file;
            rdaFile.TimeStamp = fileInfo.LastWriteTime;
            rdaFile.Offset = 0;
            rdaFile.CompressedSize = (ulong)fileInfo.Length;
            rdaFile.UncompressedSize = (ulong)fileInfo.Length;
            FileStream fileStream = RDAFileStreamCache.Open(file);
            if (fileStream == null)
                return null;
            rdaFile.BinaryFile = new BinaryReader(fileStream);
            return rdaFile;
        }

        public static string FileNameToRDAFileName(string file, string folderpath)
        {
            file = file.Replace("\\", "/").Trim('/');
            folderpath = folderpath.Replace("\\", "/").Trim('/');
            return (folderpath + "/" + Path.GetFileName(file)).Trim('/');
        }

        public enum Flag
        {
            None = 0,
            Compressed = 1,
            Encrypted = 2,
            MemoryResident = 4,
            Deleted = 8,
        }
    }
}
