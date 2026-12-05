using RDAExplorer.Misc;
using System;
using System.IO;

namespace RDAExplorer
{
    public class RDAMemoryResidentHelper : IDisposable
    {
        public ulong Offset;
        public ulong DataSize;
        public ulong Compressed;
        public MemoryStream Data;
        public BlockInfo Info;

        public RDAMemoryResidentHelper(ulong offset, ulong datasize, ulong compressed, Stream datasource, BlockInfo info, FileHeader.Version version)
        {
            Offset = offset;
            DataSize = datasize;
            Compressed = compressed;
            Info = info;
            byte[] numArray = new byte[compressed];
            datasource.Position = (long)offset;
            datasource.ReadExactly(numArray);
            if ((info.flags & 2) == 2)
                numArray = BinaryExtension.Decrypt(numArray, BinaryExtension.GetDecryptionSeed(version));
            if ((info.flags & 1) == 1)
            {
                try
                {
                    numArray = ZLib.ZLib.Uncompress(numArray, checked((int)datasize));
                }
                catch (InvalidDataException ex)
                {
                    throw new InvalidDataException($"Cannot decompress the memory-resident RDA block at offset {offset}: {ex.Message}", ex);
                }
            }
            Data = new MemoryStream(numArray, writable: false);
        }

        public void Dispose()
        {
            Data.Close();
        }
    }
}
