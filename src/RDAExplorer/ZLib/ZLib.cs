using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace RDAExplorer.ZLib
{
    public class ZLib
    {
        public static byte[] Uncompress(byte[] input, int uncompressedSize)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentOutOfRangeException.ThrowIfNegative(uncompressedSize);
            // A zlib stream includes a two-byte header, deflate data and an Adler-32 trailer.
            if (input.Length < 8 || (input[0] & 15) != 8 || (input[0] >> 4) > 7 ||
                ((input[0] << 8) + input[1]) % 31 != 0 || (input[1] & 32) != 0)
                throw new InvalidDataException("Invalid or truncated zlib header, or unsupported preset dictionary.");

            using var source = new MemoryStream(input, false);
            using var inflater = new ZLibStream(source, CompressionMode.Decompress);
            byte[] result = new byte[uncompressedSize];
            try
            {
                inflater.ReadExactly(result);
                if (inflater.ReadByte() != -1)
                    throw new InvalidDataException($"Decompressed data exceeds the expected {uncompressedSize} bytes.");
            }
            catch (EndOfStreamException ex)
            {
                throw new InvalidDataException($"Decompressed data is shorter than the expected {uncompressedSize} bytes.", ex);
            }

            // ZLibStream can accept a truncated stream without reporting a missing trailer.
            // Check it explicitly, even when the expected number of bytes was produced.
            uint a = 1, b = 0;
            foreach (byte value in result)
            {
                a = (a + value) % 65521;
                b = (b + a) % 65521;
            }
            uint expectedChecksum = BinaryPrimitives.ReadUInt32BigEndian(input.AsSpan(input.Length - 4));
            if (((b << 16) | a) != expectedChecksum)
                throw new InvalidDataException("Invalid zlib checksum or truncated zlib trailer.");
            return result;
        }

        public static byte[] Compress(byte[] input)
        {
            ArgumentNullException.ThrowIfNull(input);
            // Some runtime versions emit no stream when no bytes are written.
            if (input.Length == 0)
                return Convert.FromHexString("7801030000000001");
            using var output = new MemoryStream();
            using (var compressor = new ZLibStream(output, CompressionLevel.Fastest, leaveOpen: true))
                compressor.Write(input);
            return output.ToArray();
        }
    }
}
