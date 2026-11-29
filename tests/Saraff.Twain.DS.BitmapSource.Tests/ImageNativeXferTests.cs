using System.Drawing;
using System.Drawing.Imaging;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class ImageNativeXferTests {

        [Fact]
        public void Native_Rgb24_ReturnsAcquiredImage() {
            var source=new RecordingBitmapDataSource();
            var bitmap=TestImages.CreateRgb24(2,2);
            try {
                TestImages.Acquire(source,bitmap,TwPixelType.RGB);

                var image=source.RaiseNativeXfer();

                Assert.Same(bitmap,image);
                Assert.Equal(PixelFormat.Format24bppRgb,image.PixelFormat);
                Assert.Equal(2,image.Width);
                Assert.Equal(2,image.Height);
            } finally {
                source.Dispose();
            }
        }

        [Fact]
        public void Native_Rgb48_ConvertsToRgb24() {
            var source=new RecordingBitmapDataSource();
            var bitmap=TestImages.CreateRgb48(
                2,
                1,
                new byte[] { 0x11,0x22,0x33,0x44,0x55,0x66 },
                new byte[] { 0x77,0x88,0x99,0xAA,0xBB,0xCC });
            try {
                TestImages.Acquire(source,bitmap,TwPixelType.RGB);

                var image=source.RaiseNativeXfer();
                try {
                    Assert.NotSame(bitmap,image);
                    Assert.Equal(PixelFormat.Format24bppRgb,image.PixelFormat);
                    Assert.Equal(2,image.Width);
                    Assert.Equal(1,image.Height);
                } finally {
                    image.Dispose();
                }
            } finally {
                source.Dispose();
            }
        }

        [Fact]
        public void Native_Palette_ReturnsIndexedImage() {
            var source=new RecordingBitmapDataSource();
            var bitmap=TestImages.CreateIndexed(
                PixelFormat.Format8bppIndexed,
                2,
                1,
                new[] { Color.Red,Color.Lime },
                new byte[] { 0,1 });
            try {
                TestImages.Acquire(source,bitmap,TwPixelType.Palette,8);

                var image=source.RaiseNativeXfer();

                Assert.Same(bitmap,image);
                Assert.Equal(PixelFormat.Format8bppIndexed,image.PixelFormat);
                Assert.Equal(Color.Red.ToArgb(),((Bitmap)image).Palette.Entries[0].ToArgb());
                Assert.Equal(Color.Lime.ToArgb(),((Bitmap)image).Palette.Entries[1].ToArgb());
            } finally {
                source.Dispose();
            }
        }

        [Fact]
        public void Native_Gray_ReturnsIdentityGrayImage() {
            var source=new RecordingBitmapDataSource();
            var bitmap=TestImages.CreateGray8(2,2);
            try {
                TestImages.Acquire(source,bitmap,TwPixelType.Gray);

                var image=source.RaiseNativeXfer();

                Assert.Same(bitmap,image);
                Assert.Equal(PixelFormat.Format8bppIndexed,image.PixelFormat);
                Assert.True(BitmapNormalizer.IsIdentityGrayscale((Bitmap)image));
            } finally {
                source.Dispose();
            }
        }

        [Fact]
        public void Native_BeforeAcquire_FailsWithBummer() {
            using(var source=new RecordingBitmapDataSource()) {
                var ex=Assert.Throws<DataSourceException>(() => source.RaiseNativeXfer());

                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.Bummer,ex.ConditionCode);
            }
        }
    }
}
