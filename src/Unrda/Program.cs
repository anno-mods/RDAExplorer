using System;
using RDAExplorer;

namespace Unrda
{
    public class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length != 2)
            {
                Console.Error.WriteLine("Usage: Unrda <archive.rda> <output-directory>");
                return 1;
            }
            try
            {
                using var reader = new RDAReader { FileName = args[0] };
                reader.ReadRDAFile();
                RDAFileExtension.ExtractAll(reader.rdaFolder.GetAllFiles(), args[1]);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }
    }
}
