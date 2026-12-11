using System;
using System.IO;
using System.Linq;
using SkiaSharp;

namespace Boilerplate.Tests.Mocks.Components
{
    public static class MockImages
    {
        public static byte[] Create(int width, int height, SKEncodedImageFormat format, SKColor leftColor, SKColor rightColor)
        {
            using var bitmap = new SKBitmap(width, height);
            using (var canvas = new SKCanvas(bitmap))
            {
                using var leftPaint = new SKPaint { Color = leftColor };
                using var rightPaint = new SKPaint { Color = rightColor };
                canvas.DrawRect(SKRect.Create(0, 0, width / 2f, height), leftPaint);
                canvas.DrawRect(SKRect.Create(width / 2f, 0, width / 2f, height), rightPaint);
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(format, 100);
            return data.ToArray();
        }

        public static byte[] WithExifOrientation(byte[] jpeg, ushort orientation)
        {
            byte[] tiff =
            [
                0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00,
                0x01, 0x00,
                0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)orientation, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00
            ];
            var payload = "Exif\0\0"u8.ToArray().Concat(tiff).ToArray();
            var length = payload.Length + 2;
            var segment = new byte[] { 0xFF, 0xE1, (byte)(length >> 8), (byte)(length & 0xFF) }.Concat(payload);
            return jpeg.Take(2).Concat(segment).Concat(jpeg.Skip(2)).ToArray();
        }

        public static SKColor ColorAt(byte[] content, int x, int y)
        {
            using var bitmap = SKBitmap.Decode(content);
            return bitmap.GetPixel(x, y);
        }

        public static (int Width, int Height, SKEncodedImageFormat Format) Describe(byte[] content)
        {
            using var stream = new MemoryStream(content);
            using var codec = SKCodec.Create(stream);
            return (codec.Info.Width, codec.Info.Height, codec.EncodedFormat);
        }

        public static bool IsClose(SKColor actual, SKColor expected)
        {
            return Math.Abs(actual.Red - expected.Red) < 24 && Math.Abs(actual.Green - expected.Green) < 24 && Math.Abs(actual.Blue - expected.Blue) < 24;
        }
    }
}