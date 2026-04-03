using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockPaletteReader
{
    internal static class Utils
    {
        public static string ReadBPString(this BinaryReader reader)
        {
            byte length = reader.ReadByte();
            return string.Create(length, (reader, length), static (dest, item) =>
            {
                var (reader, length) = item;

                int read = reader.Read(dest);

                if (read != length)
                {
                    throw new Exception();
                }
            });
        }
    }
}
