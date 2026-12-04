using System.Diagnostics;
using System.IO;
using ImageMagick;

namespace PsdQuickExporter.Services;

public enum ExportFormat
{
    Png,
    Jpg,
    Both
}

public sealed record ExportOptions(ExportFormat Format, int JpgQuality = 100, string? CustomOutputDirectory = null);

public sealed record ExportResult(
    string SourcePath,
    bool Success,
    IReadOnlyList<string> OutputPaths,
    string? ErrorMessage,
    long ElapsedMs);

public sealed record BatchProgress(int Completed, int Total, ExportResult Latest);

public sealed class PsdExportService
{
    public static IReadOnlyList<string> CollectPsdFiles(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path))
                continue;

            if (Directory.Exists(path))
            {
                foreach (var file in Directory.EnumerateFiles(path, "*.psd", SearchOption.TopDirectoryOnly))
                {
                    if (file.EndsWith(".psd", StringComparison.OrdinalIgnoreCase))
                        TryAdd(file);
                }
            }
            else if (File.Exists(path) && path.EndsWith(".psd", StringComparison.OrdinalIgnoreCase))
            {
                TryAdd(path);
            }
        }

        return results;

        void TryAdd(string file)
        {
            if (seen.Add(Path.GetFullPath(file)))
                results.Add(file);
        }
    }

    public ExportResult ExportSingle(string psdPath, ExportOptions options)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var image = new MagickImage(psdPath);

            if (image.ColorSpace == ColorSpace.CMYK)
            {
                if (image.GetColorProfile() is not null)
                    image.TransformColorSpace(ColorProfiles.SRGB);
                else
                    image.ColorSpace = ColorSpace.sRGB;
            }

            var outputDirectory = string.IsNullOrWhiteSpace(options.CustomOutputDirectory)
                ? Path.GetDirectoryName(psdPath)!
                : options.CustomOutputDirectory;

            Directory.CreateDirectory(outputDirectory);

            var baseName = Path.GetFileNameWithoutExtension(psdPath);
            var outputPaths = new List<string>(2);

            if (options.Format is ExportFormat.Png or ExportFormat.Both)
            {
                image.Format = MagickFormat.Png;
                image.Quality = 75;
                var pngPath = Path.Combine(outputDirectory, baseName + ".png");
                image.Write(pngPath);
                outputPaths.Add(pngPath);
            }

            if (options.Format is ExportFormat.Jpg or ExportFormat.Both)
            {
                if (image.HasAlpha)
                {
                    image.BackgroundColor = MagickColors.White;
                    image.Alpha(AlphaOption.Remove);
                }

                image.Format = MagickFormat.Jpeg;
                image.Quality = (uint)Math.Clamp(options.JpgQuality, 1, 100);
                image.Settings.SetDefine(MagickFormat.Jpeg, "sampling-factor", "4:4:4");
                var jpgPath = Path.Combine(outputDirectory, baseName + ".jpg");
                image.Write(jpgPath);
                outputPaths.Add(jpgPath);
            }

            stopwatch.Stop();
            return new ExportResult(psdPath, true, outputPaths, null, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new ExportResult(psdPath, false, [], ex.Message, stopwatch.ElapsedMilliseconds);
        }
    }

    public Task<IReadOnlyList<ExportResult>> ExportBatchAsync(
        IReadOnlyList<string> psdPaths,
        ExportOptions options,
        IProgress<BatchProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var results = new ExportResult[psdPaths.Count];
            var completed = 0;

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken
            };

            Parallel.ForEach(Enumerable.Range(0, psdPaths.Count), parallelOptions, index =>
            {
                var result = ExportSingle(psdPaths[index], options);
                results[index] = result;

                var done = Interlocked.Increment(ref completed);
                progress?.Report(new BatchProgress(done, psdPaths.Count, result));
            });

            return (IReadOnlyList<ExportResult>)results;
        }, cancellationToken);
    }
}
