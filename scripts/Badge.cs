using System;
using System.IO;
using System.Drawing.Imaging;
namespace SillCat
{
    class Badge
    {
        static void Main()
        {
            int[] sizes = {16,24,32,48,64,128,256};
            byte[][] data = new byte[sizes.Length][];
            using (var writer=new BinaryWriter(File.Create("build/SillCat.ico")))
            {
                writer.Write((short)0);
                writer.Write((short)1);
                writer.Write((short)sizes.Length);
                int offset=6+16*sizes.Length;
                for(int i=0;i<sizes.Length;i++)
                {
                    int n=sizes[i];
                    using (var b=Art.Badge(n))
                    using (var stream=new MemoryStream())
                    {
                        b.Save(stream,ImageFormat.Png);
                        data[i]=stream.ToArray();
                    }
                    writer.Write((byte)n); writer.Write((byte)n);
                    writer.Write((short)0);
                    writer.Write((short)1); writer.Write((short)32);
                    writer.Write(data[i].Length); writer.Write(offset);
                    offset+=data[i].Length;
                }
                foreach (byte[] frame in data) writer.Write(frame);
            }
        }
    }
}
