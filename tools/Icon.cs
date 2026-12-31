using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MyDay
{
    internal static class IconGenerator
    {
        private static byte[] Render(int size)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
                context.DrawImage(Art.Logo(), new Rect(0, 0, size, size));

            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            int[] sizes = { 16, 32, 48, 256 };
            byte[][] frames = Array.ConvertAll(sizes, Render);
            using (var writer = new BinaryWriter(File.Open(args[0], FileMode.CreateNew)))
            {
                writer.Write((ushort)0);
                writer.Write((ushort)1);
                writer.Write((ushort)sizes.Length);

                // ICO содержит заголовок 6 байт, каталог по 16 байт на кадр и сами PNG.
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte side = sizes[i] == 256 ? (byte)0 : (byte)sizes[i];
                    writer.Write(side);
                    writer.Write(side);
                    writer.Write((ushort)0);
                    writer.Write((ushort)1);
                    writer.Write((ushort)32);
                    writer.Write(frames[i].Length);
                    writer.Write(offset);
                    offset += frames[i].Length;
                }
                foreach (byte[] frame in frames) writer.Write(frame);
            }
        }
    }
}

