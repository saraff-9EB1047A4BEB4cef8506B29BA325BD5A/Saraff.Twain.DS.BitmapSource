using System.Drawing;
using System.Drawing.Imaging;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class BitmapFormatTests {

        [Fact]
        public void FromBitmap_Rgb24_ReturnsRgbFormat() {
            using(var bitmap=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                var format=BitmapFormat.FromBitmap(bitmap);

                Assert.Equal(TwPixelType.RGB,format.PixelType);
                Assert.Equal(24,format.BitsPerPixel);
                Assert.Equal(new short[] { 8,8,8 },format.BitsPerSample);
                Assert.Equal(3,format.BytesPerPixel);
                Assert.True(format.ReverseChannels);
            }
        }

        [Fact]
        public void FromBitmap_Rgb48_ReturnsRgb48Format() {
            using(var bitmap=new Bitmap(1,1,PixelFormat.Format48bppRgb)) {
                var format=BitmapFormat.FromBitmap(bitmap);

                Assert.Equal(TwPixelType.RGB,format.PixelType);
                Assert.Equal(48,format.BitsPerPixel);
                Assert.Equal(new short[] { 16,16,16 },format.BitsPerSample);
                Assert.Equal(6,format.BytesPerPixel);
                Assert.Equal(2,format.SampleSize);
            }
        }

        [Fact]
        public void FromBitmap_IdentityGray8_ReturnsGrayFormat() {
            using(var bitmap=CreateGray8Bitmap()) {
                var format=BitmapFormat.FromBitmap(bitmap);

                Assert.Equal(TwPixelType.Gray,format.PixelType);
                Assert.Equal(8,format.BitsPerPixel);
                Assert.Equal(new short[] { 8 },format.BitsPerSample);
                Assert.Equal(1,format.BytesPerPixel);
                Assert.False(format.ReverseChannels);
            }
        }

        [Fact]
        public void FromBitmap_ColoredIndexed_Throws() {
            using(var bitmap=new Bitmap(1,1,PixelFormat.Format8bppIndexed)) {
                var palette=bitmap.Palette;
                palette.Entries[0]=Color.Red;
                bitmap.Palette=palette;

                Assert.Throws<System.NotSupportedException>(() => BitmapFormat.FromBitmap(bitmap));
            }
        }

        internal static Bitmap CreateGray8Bitmap() {
            var bitmap=new Bitmap(2,2,PixelFormat.Format8bppIndexed);
            var palette=bitmap.Palette;
            for(var i=0; i<256; i++) {
                palette.Entries[i]=Color.FromArgb(i,i,i);
            }
            bitmap.Palette=palette;
            return bitmap;
        }
    }
}
