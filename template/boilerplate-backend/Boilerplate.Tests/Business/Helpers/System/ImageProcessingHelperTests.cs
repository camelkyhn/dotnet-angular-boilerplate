using System;
using System.IO;
using Boilerplate.Business.Helpers.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Boilerplate.Tests.Business.Helpers.System
{
    [TestClass]
    public sealed class ImageProcessingHelperTests
    {
        private readonly ImageProcessingHelper _helper = new();

        [TestMethod]
        [DataRow(SKEncodedImageFormat.Jpeg)]
        [DataRow(SKEncodedImageFormat.Png)]
        [DataRow(SKEncodedImageFormat.Webp)]
        public void CreateSquareImageCropsAndResizesTheSelectedAreaIntoAWebpImage(SKEncodedImageFormat format)
        {
            var source = MockImages.Create(400, 200, format, SKColors.Red, SKColors.Blue);

            var result = _helper.CreateSquareImage(new MemoryStream(source), 200, 0, 200);

            Assert.IsTrue(result.IsSucceeded);
            Assert.AreEqual((ImageProcessingHelper.OutputSize, ImageProcessingHelper.OutputSize, SKEncodedImageFormat.Webp), MockImages.Describe(result.Content));
            Assert.IsTrue(MockImages.IsClose(MockImages.ColorAt(result.Content, 128, 128), SKColors.Blue));
        }

        [TestMethod]
        public void CreateSquareImageEnlargesASmallSelection()
        {
            var source = MockImages.Create(40, 20, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue);

            var result = _helper.CreateSquareImage(new MemoryStream(source), 0, 0, 20);

            Assert.AreEqual((ImageProcessingHelper.OutputSize, ImageProcessingHelper.OutputSize, SKEncodedImageFormat.Webp), MockImages.Describe(result.Content));
            Assert.IsTrue(MockImages.IsClose(MockImages.ColorAt(result.Content, 128, 128), SKColors.Red));
        }

        [TestMethod]
        public void CreateSquareImageTurnsAPhotoByItsExifOrientationBeforeCropping()
        {
            var source = MockImages.WithExifOrientation(MockImages.Create(40, 20, SKEncodedImageFormat.Jpeg, SKColors.Red, SKColors.Blue), 6);

            var top = _helper.CreateSquareImage(new MemoryStream(source), 0, 0, 20);
            var bottom = _helper.CreateSquareImage(new MemoryStream(source), 0, 20, 20);

            Assert.IsTrue(MockImages.IsClose(MockImages.ColorAt(top.Content, 128, 128), SKColors.Red));
            Assert.IsTrue(MockImages.IsClose(MockImages.ColorAt(bottom.Content, 128, 128), SKColors.Blue));
            Assert.AreEqual(Errors.InvalidCropArea, _helper.CreateSquareImage(new MemoryStream(source), 0, 0, 21).ErrorKey);
        }

        [TestMethod]
        public void CreateSquareImageRemovesTheMetadataOfThePhoto()
        {
            var source = MockImages.WithExifOrientation(MockImages.Create(40, 20, SKEncodedImageFormat.Jpeg, SKColors.Red, SKColors.Blue), 6);

            var result = _helper.CreateSquareImage(new MemoryStream(source), 0, 0, 20);

            Assert.AreEqual(-1, result.Content.AsSpan().IndexOf("Exif"u8));
        }

        [TestMethod]
        public void CreateSquareImageRejectsAFileWhichIsNotAnImage()
        {
            var result = _helper.CreateSquareImage(new MemoryStream("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>"u8.ToArray()), 0, 0, 1);

            Assert.IsFalse(result.IsSucceeded);
            Assert.AreEqual(Errors.InvalidImage, result.ErrorKey);
        }

        [TestMethod]
        public void CreateSquareImageRejectsAnImageFormatWhichIsNotAllowed()
        {
            byte[] gif = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00, 0x21, 0xF9, 0x04, 0x01, 0x00, 0x00, 0x00, 0x00, 0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02, 0x44, 0x01, 0x00, 0x3B];

            Assert.AreEqual(Errors.InvalidImage, _helper.CreateSquareImage(new MemoryStream(gif), 0, 0, 1).ErrorKey);
        }

        [TestMethod]
        [DataRow(-1, 0, 10)]
        [DataRow(0, -1, 10)]
        [DataRow(0, 0, 0)]
        [DataRow(31, 0, 10)]
        [DataRow(0, 11, 10)]
        [DataRow(0, 0, 21)]
        public void CreateSquareImageRejectsAnAreaOutsideTheImage(int x, int y, int size)
        {
            var source = MockImages.Create(40, 20, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue);

            Assert.AreEqual(Errors.InvalidCropArea, _helper.CreateSquareImage(new MemoryStream(source), x, y, size).ErrorKey);
        }
    }
}