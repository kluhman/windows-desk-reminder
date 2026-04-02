// Generates a simple desk icon at build time if Resources\desk.ico doesn't exist.
// This file is only used during development; replace with a real icon for production.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Create a 32x32 bitmap that looks like a simple desk (top surface + legs)
var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
using (var g = Graphics.FromImage(bmp))
{
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.Clear(Color.Transparent);

    // Desk top surface
    g.FillRectangle(new SolidBrush(Color.FromArgb(80, 60, 40)), 4, 10, 24, 4);

    // Left leg
    g.FillRectangle(new SolidBrush(Color.FromArgb(100, 75, 50)), 6, 14, 3, 14);

    // Right leg
    g.FillRectangle(new SolidBrush(Color.FromArgb(100, 75, 50)), 23, 14, 3, 14);

    // Person (simple stick figure) standing above desk
    // Head
    g.FillEllipse(Brushes.SteelBlue, 13, 1, 6, 6);
    // Body
    g.DrawLine(new Pen(Color.SteelBlue, 2), 16, 7, 16, 11);
}

var outputPath = Path.Combine(
    AppContext.BaseDirectory, "..", "..", "..", "Resources", "desk.ico");

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

// Convert bitmap to ico
using var ms = new MemoryStream();
bmp.Save(ms, ImageFormat.Png);

using var fs = new FileStream(outputPath, FileMode.Create);
using var bw = new BinaryWriter(fs);

// ICO header
bw.Write((short)0);  // reserved
bw.Write((short)1);  // ICO type
bw.Write((short)1);  // 1 image

// Image directory entry
bw.Write((byte)32); // width
bw.Write((byte)32); // height
bw.Write((byte)0);  // color count
bw.Write((byte)0);  // reserved
bw.Write((short)0); // planes
bw.Write((short)32); // bit count
bw.Write((int)ms.Length); // size
bw.Write(22); // offset (6 header + 16 entry)

ms.Position = 0;
ms.CopyTo(fs);

Console.WriteLine($"Icon written to {Path.GetFullPath(outputPath)}");
