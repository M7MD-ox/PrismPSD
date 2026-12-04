using System.Buffers.Binary;
using ImageMagick;
using ImageMagick.Drawing;

var outPath = args.Length > 0
    ? args[0]
    : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "PsdQuickExporter", "Assets", "app.ico"));

Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);

static void RenderLogo(MagickImage img, int size)
{
    img.BackgroundColor = MagickColors.Transparent;
    img.ColorType = ColorType.TrueColorAlpha;

    var radius = size * 0.18;
    var pad = size * 0.08;

    new Drawables()
        .FillColor(new MagickColor("#6D5EF9"))
        .RoundRectangle(pad, pad, size - pad, size - pad, radius, radius)
        .Draw(img);

    var layerW = size * 0.52;
    var layerH = size * 0.14;
    var left = size * 0.22;
    var top = size * 0.28;
    var offset = size * 0.08;
    var corner = size * 0.03;

    for (var i = 0; i < 3; i++)
    {
        var y = top + i * offset;
        var alpha = (byte)(255 - i * 35);
        new Drawables()
            .FillColor(new MagickColor(255, 255, 255, alpha))
            .StrokeColor(new MagickColor(255, 255, 255, (byte)Math.Min(255, alpha + 40)))
            .StrokeWidth(Math.Max(1, size * 0.012))
            .RoundRectangle(left, y, left + layerW, y + layerH, corner, corner)
            .Draw(img);
    }

    var arrowSize = size * 0.22;
    var ax = size * 0.58;
    var ay = size * 0.58;
    new Drawables()
        .FillColor(MagickColors.White)
        .Polygon(
            new PointD(ax, ay),
            new PointD(ax + arrowSize, ay + arrowSize * 0.35),
            new PointD(ax + arrowSize * 0.55, ay + arrowSize * 0.35),
            new PointD(ax + arrowSize * 0.55, ay + arrowSize),
            new PointD(ax + arrowSize * 0.2, ay + arrowSize),
            new PointD(ax + arrowSize * 0.2, ay + arrowSize * 0.35),
            new PointD(ax, ay + arrowSize * 0.35))
        .Draw(img);
}

static void WritePngIco(string path, IEnumerable<(int Size, byte[] Png)> frames)
{
    var list = frames.ToList();
    using var stream = File.Create(path);
    using var writer = new BinaryWriter(stream);

    writer.Write((ushort)0);
    writer.Write((ushort)1);
    writer.Write((ushort)list.Count);

    var dataOffset = 6 + 16 * list.Count;
    foreach (var (size, png) in list)
    {
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(png.Length);
        writer.Write(dataOffset);
        dataOffset += png.Length;
    }

    foreach (var (_, png) in list)
        writer.Write(png);
}

var pngFrames = new List<(int Size, byte[] Png)>();
foreach (var dim in new[] { 256, 48, 32, 16 })
{
    using var frame = new MagickImage(MagickColors.Transparent, (uint)dim, (uint)dim);
    RenderLogo(frame, dim);
    pngFrames.Add((dim, frame.ToByteArray(MagickFormat.Png)));
}

WritePngIco(outPath, pngFrames);
Console.WriteLine($"Wrote {outPath} ({new FileInfo(outPath).Length} bytes)");