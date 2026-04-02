using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

class GenIcon
{
    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "desk.ico";

        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Desk top
            using var woodBrush = new SolidBrush(Color.FromArgb(255, 80, 60, 40));
            using var legBrush  = new SolidBrush(Color.FromArgb(255, 100, 75, 50));
            g.FillRectangle(woodBrush, 3, 12, 26, 4);
            g.FillRectangle(legBrush,  5, 16, 3, 12);
            g.FillRectangle(legBrush, 24, 16, 3, 12);

            // Person above desk (stick figure)
            using var personBrush = new SolidBrush(Color.SteelBlue);
            using var personPen   = new Pen(Color.SteelBlue, 2f);
            g.FillEllipse(personBrush, 13, 1, 6, 6);  // head
            g.DrawLine(personPen, 16, 7, 16, 12);       // body
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);

        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);

        using var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        // Minimal ICO container (single 32x32 PNG image)
        bw.Write((short)0);                // reserved
        bw.Write((short)1);                // type = ICO
        bw.Write((short)1);                // 1 image
        bw.Write((byte)32);               // width
        bw.Write((byte)32);               // height
        bw.Write((byte)0);                 // color count
        bw.Write((byte)0);                 // reserved
        bw.Write((short)1);               // planes
        bw.Write((short)32);              // bit depth
        bw.Write((int)ms.Length);         // image data size
        bw.Write(6 + 16);                  // image data offset

        ms.Position = 0;
        ms.CopyTo(fs);

        Console.WriteLine("Done: " + Path.GetFullPath(outPath));
    }
}
