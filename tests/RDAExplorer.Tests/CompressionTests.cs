using System;
using System.IO;
using System.Linq;
using System.Text;
using RDAExplorer.ZLib;
using Xunit;

public class CompressionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(100000)]
    public void CompressionRoundTripsIncludingIncompressibleData(int size)
    {
        var bytes = new byte[size];
        new Random(42).NextBytes(bytes);
        Assert.Equal(bytes, ZLib.Uncompress(ZLib.Compress(bytes), bytes.Length));
    }

    [Fact]
    public void ReadsAnIndependentZlibFixture()
    {
        // Python zlib.compress(b'hello world').
        var compressed = Convert.FromHexString("789CCB48CDC9C95728CF2FCA4901001A0B045D");
        Assert.Equal(Encoding.ASCII.GetBytes("hello world"), ZLib.Uncompress(compressed, 11));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(12)]
    public void IncorrectOutputSizeThrows(int expectedSize)
    {
        var compressed = ZLib.Compress(Encoding.ASCII.GetBytes("hello world"));
        Assert.Throws<InvalidDataException>(() => ZLib.Uncompress(compressed, expectedSize));
    }

    [Fact]
    public void EveryTruncatedPrefixThrowsEvenIfAllOutputBytesWereDecoded()
    {
        var input = Encoding.ASCII.GetBytes(new string('a', 1000));
        var compressed = ZLib.Compress(input);
        for (int length = 0; length < compressed.Length; length++)
            Assert.Throws<InvalidDataException>(() => ZLib.Uncompress(compressed.Take(length).ToArray(), input.Length));
    }

    [Fact]
    public void CorruptChecksumAndInvalidDataThrow()
    {
        var input = Encoding.ASCII.GetBytes("hello world");
        var compressed = ZLib.Compress(input);
        compressed[compressed.Length - 1] ^= 1;
        Assert.Throws<InvalidDataException>(() => ZLib.Uncompress(compressed, input.Length));
        Assert.Throws<InvalidDataException>(() => ZLib.Uncompress(new byte[100], input.Length));
    }

    [Fact]
    public void FailedExtractionPreservesAnExistingDestinationAndNamesTheEntry()
    {
        using var source = new MemoryStream(new byte[20]);
        using var binary = new BinaryReader(source);
        var file = new RDAExplorer.RDAFile {
            FileName = "data/broken.dds", BinaryFile = binary,
            Flags = RDAExplorer.RDAFile.Flag.Compressed, CompressedSize = 20, UncompressedSize = 40
        };
        string destination = Path.GetTempFileName();
        try
        {
            System.IO.File.WriteAllText(destination, "keep me");
            var error = Assert.Throws<InvalidDataException>(() => file.Extract(destination));
            Assert.Contains("data/broken.dds", error.Message);
            Assert.Equal("keep me", System.IO.File.ReadAllText(destination));
        }
        finally { System.IO.File.Delete(destination); }
    }
}
