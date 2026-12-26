using System.Runtime.CompilerServices;
using System.Text;
using idinvidal.Server.Files;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;
using SkiaSharp;

namespace idinvidal.Tests;

/// <summary>不需要資料庫。</summary>
public class ImageProcessorTests
{
    [Theory]
    [InlineData(1600, 1000, new[] { 800, 1280 })]
    [InlineData(1280, 800, new[] { 800 })]
    [InlineData(300, 200, new int[0])] // 不放大
    public void Smaller_images_keep_the_proportions(int width, int height, int[] expected)
    {
        var image = Process(TestImage.Create(width, height))!;

        Assert.Equal((width, height), TestImage.SizeOf(image.Full));
        Assert.Equal(expected, image.Smaller.Keys.Order());
        Assert.All(image.Smaller, x => Assert.Equal((x.Key, height * x.Key / width), TestImage.SizeOf(x.Value)));
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public void Every_accepted_format_becomes_webp(SKEncodedImageFormat format)
    {
        var full = Process(TestImage.Create(400, 300, format))!.Full;

        using var codec = SKCodec.Create(new MemoryStream(full));
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        AssertColor(SKColors.Red, full, 0.25, 0.25);
        AssertColor(SKColors.Blue, full, 0.75, 0.75);
    }

    // 原圖左上角是紅色，轉正後應出現在該方向對應的角落
    [Theory]
    [InlineData(1, 0.25, 0.25)]
    [InlineData(2, 0.75, 0.25)]
    [InlineData(3, 0.75, 0.75)]
    [InlineData(4, 0.25, 0.75)]
    [InlineData(5, 0.25, 0.25)]
    [InlineData(6, 0.75, 0.25)]
    [InlineData(7, 0.75, 0.75)]
    [InlineData(8, 0.25, 0.75)]
    public void Photo_is_turned_upright_and_loses_its_location(byte orientation, double redX, double redY)
    {
        var photo = AddExif(TestImage.Create(2000, 1000, SKEncodedImageFormat.Jpeg), orientation);
        Assert.Contains("SECRET-PLACE", Encoding.Latin1.GetString(photo));

        var image = Process(photo)!;

        foreach (var content in image.Smaller.Values.Append(image.Full))
        {
            var (width, height) = TestImage.SizeOf(content);
            Assert.Equal(orientation >= 5, height > width);
            var text = Encoding.Latin1.GetString(content);
            Assert.DoesNotContain("SECRET-PLACE", text);
            Assert.DoesNotContain("EXIF", text);
            AssertColor(SKColors.Red, content, redX, redY);
            AssertColor(SKColors.Blue, content, 1 - redX, 1 - redY);
        }
    }

    [Fact]
    public void Broken_or_oversized_images_are_rejected()
    {
        var png = TestImage.Create(400, 300);
        Assert.Null(Process(png[..(png.Length / 2)]));
        Assert.Null(Process([.. "not an image"u8]));
        Assert.Null(Process([]));
        Assert.Null(Process(TestImage.Create(10_001, 1)));
        Assert.Null(Process(TestImage.Create(5_001, 5_000)));
    }

    [Fact]
    public async Task Smaller_images_are_found_and_deleted_with_the_original()
    {
        var root = Directory.CreateTempSubdirectory("idinvidal-test-");
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection([new("Storage:Path", root.FullName)]).Build();
            var store = new UploadStore(new AppStorage(configuration, new HostingEnvironment { ContentRootPath = root.FullName }));
            var image = Process(TestImage.Create(1000, 500))!;
            var name = await store.SaveAsync(image);

            Assert.Equal(image.Full, await File.ReadAllBytesAsync(store.Find(name)!));
            Assert.Equal(image.Smaller[800], await File.ReadAllBytesAsync(store.FindSmaller(name, 800)!));
            Assert.Null(store.FindSmaller(name, 1280));
            Assert.Null(store.FindSmaller(name, 801));

            store.Delete(name);
            Assert.Empty(Directory.GetFiles(root.FullName, "*", SearchOption.AllDirectories));

            // PDF 維持原樣
            var pdf = new FormFile(new MemoryStream([.. "%PDF-1.7 test"u8]), 0, 13, "f", "a.pdf");
            var stored = await store.SaveAsync(pdf, (await UploadStore.DetectAsync(pdf))!);
            Assert.EndsWith(".pdf", stored);
            Assert.Null(store.FindSmaller(stored, 800));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>前台與後端各有一份寬度，只改其中一邊時會失敗。</summary>
    [Fact]
    public void Widths_match_the_client()
    {
        var source = File.ReadAllText(Path.Combine(
            Path.GetDirectoryName(SourcePath())!, "..", "idinvidal.Client", "src", "app", "shared", "image-sizes.ts"));
        Assert.Contains($"[{string.Join(", ", ImageProcessor.SmallerWidths)}]", source);
    }

    private static string SourcePath([CallerFilePath] string path = "") => path;

    private static ProcessedImage? Process(byte[] content) => ImageProcessor.Process(new MemoryStream(content));

    private static void AssertColor(SKColor expected, byte[] image, double x, double y)
    {
        using var bitmap = SKBitmap.Decode(image);
        var actual = bitmap.GetPixel((int)(bitmap.Width * x), (int)(bitmap.Height * y));
        Assert.True(Math.Abs(actual.Red - expected.Red) < 20 && Math.Abs(actual.Blue - expected.Blue) < 20, $"{actual} 應為 {expected}");
    }

    /// <summary>在 JPEG 開頭加入方向與一段文字，模擬手機照片的附加資訊。</summary>
    private static byte[] AddExif(byte[] jpeg, byte orientation)
    {
        byte[] body =
        [
            .. "Exif\0\0MM\0*"u8, 0, 0, 0, 8, 0, 1,
            0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, orientation, 0, 0, // Orientation
            0, 0, 0, 0, .. "SECRET-PLACE"u8,
        ];
        var length = body.Length + 2;
        return [.. jpeg[..2], 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. body, .. jpeg[2..]];
    }
}
