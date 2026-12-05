using System;
using System.IO;
using System.Linq;
using System.Text;
using RDAExplorer;
using Xunit;

// The legacy file stream cache is global, so archive tests must run sequentially.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

public class ReaderTests
{
    [Fact]
    public void ExtractionRejectsPathsOutsideItsOutputDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        string output = Path.Combine(directory, "output");
        Directory.CreateDirectory(output);
        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("overwrite"));
            using var binary = new BinaryReader(stream);
            var entry = new RDAFile {
                BinaryFile = binary,
                CompressedSize = 9,
                TimeStamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };
            string outside = Path.Combine(directory, "escaped.txt");
            foreach (string name in new[] {
                "../escaped.txt", "sub/../../escaped.txt", "..\\escaped.txt", outside,
                "C:\\escaped.txt", "C:escaped.txt", "\\\\host\\share\\escaped.txt", "file:stream", "", "."
            })
            {
                entry.FileName = name;
                Assert.Throws<InvalidDataException>(() => entry.ExtractToRoot(output));
            }
            Assert.False(System.IO.File.Exists(outside));
            Assert.Empty(Directory.GetFileSystemEntries(output));

            entry.FileName = "data/nested.txt";
            entry.ExtractToRoot(output);
            Assert.Equal("overwrite", System.IO.File.ReadAllText(Path.Combine(output, "data", "nested.txt")));
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CorruptArchiveDataReportsTheFailingBlockAndClearsPartialEntries(bool memoryResident)
    {
        string name = memoryResident ? "2.2_multiple_files_contiguous_compressed_encrypted.rda"
                                     : "2.2_multiple_files_compressed.rda";
        byte[] bytes = System.IO.File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
        int blockOffset = checked((int)BitConverter.ToUInt64(bytes, 784));
        int directorySize = checked((int)BitConverter.ToUInt64(bytes, blockOffset + 8));
        int directoryOffset = blockOffset - directorySize - (memoryResident ? 16 : 0);
        int corruptOffset = directoryOffset;
        if (memoryResident)
            corruptOffset -= checked((int)BitConverter.ToUInt64(bytes, blockOffset - 16));
        bytes[corruptOffset] ^= 0xff;
        using var stream = new MemoryStream(bytes);
        using var reader = new RDAReader();
        var error = Assert.Throws<InvalidDataException>(() => reader.ReadRDAFile(stream, leaveOpen: true));
        Assert.Contains(memoryResident ? "memory-resident RDA block" : "RDA directory", error.Message);
        Assert.Empty(reader.rdaFolder.GetAllFiles());
        Assert.True(stream.CanRead);
    }

    [Theory]
    [InlineData("2.2_multiple_files_compressed.rda")]
    [InlineData("2.2_multiple_files_compressed_encrypted.rda")]
    [InlineData("2.2_multiple_files_contiguous.rda")]
    [InlineData("2.2_multiple_files_contiguous_compressed_encrypted.rda")]
    public void ReadsIndependentCompressedEncryptedAndMemoryResidentFixtures(string fixture)
    {
        using var reader = new RDAReader();
        using var stream = System.IO.File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        reader.ReadRDAFile(stream, leaveOpen: true);
        var files = reader.rdaFolder.GetAllFiles();
        Assert.Equal(4, files.Count);
        Assert.Equal("File 1: This is just a test. Nothing to see here. Move along.",
            Encoding.UTF8.GetString(files.Single(f => f.FileName == "path/to/file1.txt").GetData()));
        Assert.Equal("Just a file in another directory",
            Encoding.UTF8.GetString(files.Single(f => f.FileName == "another/directory.txt").GetData()));
    }

    [Theory]
    [InlineData(FileHeader.Version.Version_2_0, false)]
    [InlineData(FileHeader.Version.Version_2_0, true)]
    [InlineData(FileHeader.Version.Version_2_2, false)]
    [InlineData(FileHeader.Version.Version_2_2, true)]
    public void FileAndMemoryStreamArchivesRoundTrip(FileHeader.Version version, bool compress)
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(directory);
        try
        {
            string input = Path.Combine(directory, "example.xml");
            string archive = Path.Combine(directory, "example.rda");
            byte[] expected = Encoding.UTF8.GetBytes("<example>" + new string('x', 5000) + "</example>");
            System.IO.File.WriteAllBytes(input, expected);
            using (var original = new RDAReader())
            {
                original.rdaFolder = new RDAFolder(version);
                original.rdaFolder.Files.Add(RDAFile.Create(version, input, "data"));
                new RDAWriter(original.rdaFolder).Write(archive, version, compress, original, null);
            }
            using (var reader = new RDAReader { FileName = archive })
            {
                reader.ReadRDAFile();
                Assert.Equal(expected, Assert.Single(reader.rdaFolder.GetAllFiles()).GetData());
            }
            using var stream = new MemoryStream(System.IO.File.ReadAllBytes(archive));
            stream.Position = 10; // Archive offsets are relative to the beginning of the stream.
            using (var reader = new RDAReader())
            {
                reader.ReadRDAFile(stream, leaveOpen: true);
                Assert.Equal(expected, Assert.Single(reader.rdaFolder.GetAllFiles()).GetData());
                Assert.Throws<InvalidOperationException>(() => reader.ReadRDAFile(stream));
            }
            Assert.True(stream.CanRead);
            var owned = new MemoryStream(System.IO.File.ReadAllBytes(archive));
            using (var reader = new RDAReader())
            {
                reader.ReadRDAFile(owned);
                Assert.Equal(expected, Assert.Single(reader.rdaFolder.GetAllFiles()).GetData());
            }
            Assert.False(owned.CanRead);
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvalidHeaderCleansUpAndHonorsOwnership(bool leaveOpen)
    {
        using var reader = new RDAReader();
        var stream = new MemoryStream(new byte[1]);
        Assert.Throws<InvalidDataException>(() => reader.ReadRDAFile(stream, leaveOpen));
        Assert.Equal(leaveOpen, stream.CanRead);
        Assert.Empty(reader.rdaFolder.GetAllFiles());
        using var retry = new MemoryStream(new byte[20]);
        Assert.Throws<InvalidDataException>(() => reader.ReadRDAFile(retry, leaveOpen: true));
        stream.Dispose();
    }

    [Fact]
    public void NonSeekableStreamIsRejectedWithoutTakingOwnership()
    {
        using var reader = new RDAReader();
        using var stream = new NonSeekableStream();
        Assert.Throws<ArgumentException>(() => reader.ReadRDAFile(stream));
        Assert.True(stream.CanRead);
    }

    private sealed class NonSeekableStream : MemoryStream
    {
        public override bool CanSeek => false;
    }
}
