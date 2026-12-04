using ImageMagick;
using PsdQuickExporter.Services;

namespace PsdQuickExporter.Tests;

public class PsdExportServiceTests
{
    private static string CreateTestPsd(string directory, string fileName = "sample.psd")
    {
        var psdPath = Path.Combine(directory, fileName);
        using var image = new MagickImage(MagickColors.CornflowerBlue, 123, 77);
        image.Format = MagickFormat.Psd;
        image.Write(psdPath);
        return psdPath;
    }

    [Fact]
    public void CollectPsdFiles_FiltersAndDeduplicates()
    {
        var root = Path.Combine(Path.GetTempPath(), "PsdQuickExporter.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var first = CreateTestPsd(root, "first.psd");
            CreateTestPsd(root, "second.psd");
            File.WriteAllText(Path.Combine(root, "notes.txt"), "not a psd");

            var subdirectory = Path.Combine(root, "nested");
            Directory.CreateDirectory(subdirectory);
            CreateTestPsd(subdirectory, "nested.psd");

            var collected = PsdExportService.CollectPsdFiles(
            [
                root,
                first,
                first.ToUpperInvariant(),
                Path.Combine(root, "missing.psd"),
                Path.Combine(root, "notes.txt"),
            ]);

            Assert.Equal(2, collected.Count);
            Assert.Contains(collected, p => string.Equals(p, first, StringComparison.OrdinalIgnoreCase));
            Assert.Contains(collected, p => Path.GetFileName(p).Equals("second.psd", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(collected, p => p.Contains("nested", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ExportSingle_Png_PreservesExactDimensionsAndName()
    {
        var root = Path.Combine(Path.GetTempPath(), "PsdQuickExporter.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var psdPath = CreateTestPsd(root, "export-me.psd");
            var service = new PsdExportService();
            var result = service.ExportSingle(psdPath, new ExportOptions(ExportFormat.Png));

            Assert.True(result.Success, result.ErrorMessage);
            Assert.Single(result.OutputPaths);

            var expectedPng = Path.Combine(root, "export-me.png");
            Assert.Equal(expectedPng, result.OutputPaths[0]);
            Assert.True(File.Exists(expectedPng));

            using var exported = new MagickImage(expectedPng);
            Assert.Equal(123u, exported.Width);
            Assert.Equal(77u, exported.Height);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ExportSingle_Jpg_Quality100_PreservesExactDimensionsAndName()
    {
        var root = Path.Combine(Path.GetTempPath(), "PsdQuickExporter.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var psdPath = CreateTestPsd(root, "photo.psd");
            var service = new PsdExportService();
            var result = service.ExportSingle(psdPath, new ExportOptions(ExportFormat.Jpg, JpgQuality: 100));

            Assert.True(result.Success, result.ErrorMessage);
            Assert.Single(result.OutputPaths);

            var expectedJpg = Path.Combine(root, "photo.jpg");
            Assert.Equal(expectedJpg, result.OutputPaths[0]);
            Assert.True(File.Exists(expectedJpg));

            using var exported = new MagickImage(expectedJpg);
            Assert.Equal(123u, exported.Width);
            Assert.Equal(77u, exported.Height);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportBatchAsync_Both_CreatesPngAndJpgForAllFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), "PsdQuickExporter.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var paths = new[]
            {
                CreateTestPsd(root, "batch-a.psd"),
                CreateTestPsd(root, "batch-b.psd"),
            };

            var service = new PsdExportService();
            var results = await service.ExportBatchAsync(paths, new ExportOptions(ExportFormat.Both, JpgQuality: 100));

            Assert.Equal(2, results.Count);
            foreach (var batchResult in results)
            {
                Assert.True(batchResult.Success, batchResult.ErrorMessage);
                Assert.Equal(2, batchResult.OutputPaths.Count);

                var baseName = Path.GetFileNameWithoutExtension(batchResult.SourcePath);
                var dir = Path.GetDirectoryName(batchResult.SourcePath)!;
                var png = Path.Combine(dir, baseName + ".png");
                var jpg = Path.Combine(dir, baseName + ".jpg");

                Assert.Contains(png, batchResult.OutputPaths);
                Assert.Contains(jpg, batchResult.OutputPaths);
                Assert.True(File.Exists(png));
                Assert.True(File.Exists(jpg));

                using var pngImage = new MagickImage(png);
                using var jpgImage = new MagickImage(jpg);
                Assert.Equal(123u, pngImage.Width);
                Assert.Equal(77u, pngImage.Height);
                Assert.Equal(123u, jpgImage.Width);
                Assert.Equal(77u, jpgImage.Height);
            }
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}