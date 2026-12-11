using System;
using System.IO;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using SkiaSharp;

namespace Boilerplate.Business.Helpers.System
{
    public interface IImageProcessingHelper
    {
        ImageProcessingResult CreateSquareImage(Stream source, int x, int y, int size);

        ImageProcessingResult CreateContentImage(Stream source);
    }

    public class ImageProcessingResult
    {
        public byte[] Content { get; init; }

        public string ErrorKey { get; init; }

        public bool IsSucceeded => ErrorKey == null;
    }

    [SingletonDependency]
    public class ImageProcessingHelper : IImageProcessingHelper
    {
        public const int OutputSize = 256;
        public const int OutputQuality = 85;
        public const string OutputContentType = "image/webp";
        public const string OutputExtension = ".webp";
        public const long MaximumPixelCount = 50_000_000;
        public const int MaximumContentImageWidth = 1600;

        public ImageProcessingResult CreateSquareImage(Stream source, int x, int y, int size)
        {
            using var codec = SKCodec.Create(source);
            if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp)
                || (long)codec.Info.Width * codec.Info.Height > MaximumPixelCount)
            {
                return new ImageProcessingResult { ErrorKey = Errors.InvalidImage };
            }

            using var decoded = SKBitmap.Decode(codec);
            if (decoded == null)
            {
                return new ImageProcessingResult { ErrorKey = Errors.InvalidImage };
            }

            using var oriented = Orient(decoded, codec.EncodedOrigin);
            if (x < 0 || y < 0 || size < 1 || x + (long)size > oriented.Width || y + (long)size > oriented.Height)
            {
                return new ImageProcessingResult { ErrorKey = Errors.InvalidCropArea };
            }

            using var surface = SKSurface.Create(new SKImageInfo(OutputSize, OutputSize, SKColorType.Rgba8888, SKAlphaType.Premul));
            using var image = SKImage.FromBitmap(oriented);
            surface.Canvas.Clear(SKColors.Transparent);
            surface.Canvas.DrawImage(image, SKRect.Create(x, y, size, size), SKRect.Create(OutputSize, OutputSize), new SKSamplingOptions(SKCubicResampler.Mitchell));
            using var snapshot = surface.Snapshot();
            using var encoded = snapshot.Encode(SKEncodedImageFormat.Webp, OutputQuality);
            return new ImageProcessingResult { Content = encoded.ToArray() };
        }

        public ImageProcessingResult CreateContentImage(Stream source)
        {
            using var codec = SKCodec.Create(source);
            if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp or SKEncodedImageFormat.Gif)
                || (long)codec.Info.Width * codec.Info.Height > MaximumPixelCount)
            {
                return new ImageProcessingResult { ErrorKey = Errors.InvalidImage };
            }

            using var decoded = SKBitmap.Decode(codec);
            if (decoded == null)
            {
                return new ImageProcessingResult { ErrorKey = Errors.InvalidImage };
            }

            using var oriented = Orient(decoded, codec.EncodedOrigin);
            var scale = Math.Min(1d, (double)MaximumContentImageWidth / oriented.Width);
            var width = Math.Max(1, (int)Math.Round(oriented.Width * scale));
            var height = Math.Max(1, (int)Math.Round(oriented.Height * scale));
            using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
            using var image = SKImage.FromBitmap(oriented);
            surface.Canvas.Clear(SKColors.Transparent);
            surface.Canvas.DrawImage(image, SKRect.Create(width, height), new SKSamplingOptions(SKCubicResampler.Mitchell));
            using var snapshot = surface.Snapshot();
            using var encoded = snapshot.Encode(SKEncodedImageFormat.Webp, OutputQuality);
            return new ImageProcessingResult { Content = encoded.ToArray() };
        }

        private static SKBitmap Orient(SKBitmap bitmap, SKEncodedOrigin origin)
        {
            float width = bitmap.Width;
            float height = bitmap.Height;
            var isSwapped = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
            var matrix = origin switch
            {
                SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
                SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
                SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
                SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
                SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
                _ => SKMatrix.Identity
            };

            var oriented = new SKBitmap(isSwapped ? bitmap.Height : bitmap.Width, isSwapped ? bitmap.Width : bitmap.Height);
            using var canvas = new SKCanvas(oriented);
            canvas.SetMatrix(matrix);
            canvas.DrawBitmap(bitmap, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
            return oriented;
        }
    }
}