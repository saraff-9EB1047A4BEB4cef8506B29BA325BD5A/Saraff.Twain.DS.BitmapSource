using System;
using System.Drawing;
using System.Drawing.Imaging;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class BitmapFormatTests {

        [Fact]
        public void FromBitmap_Rgb24_ReturnsRgbFormat() {
            using(var bitmap=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                var format=BitmapFormat.FromBitmap(bitmap,TwPixelType.RGB);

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
                var format=BitmapFormat.FromBitmap(bitmap,TwPixelType.RGB);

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
                var format=BitmapFormat.FromBitmap(bitmap,TwPixelType.Gray);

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

                Assert.Throws<System.NotSupportedException>(() => BitmapFormat.FromBitmap(bitmap,TwPixelType.RGB));
            }
        }

        [Fact]
        public void FromBitmap_ColoredIndexed_Palette_ReturnsPaletteFormat() {
            using(var bitmap=new Bitmap(1,1,PixelFormat.Format8bppIndexed)) {
                var palette=bitmap.Palette;
                palette.Entries[0]=Color.Red;
                bitmap.Palette=palette;

                var format=BitmapFormat.FromBitmap(bitmap,TwPixelType.Palette);

                Assert.Equal(TwPixelType.Palette,format.PixelType);
                Assert.Equal(8,format.BitsPerPixel);
                Assert.Equal(new short[] { 8 },format.BitsPerSample);
                Assert.Equal(1,format.BytesPerPixel);
                Assert.False(format.ReverseChannels);
            }
        }

        [Fact]
        public void FromBitmap_IdentityGray8_Palette_ReturnsPaletteFormat() {
            using(var bitmap=CreateGray8Bitmap()) {
                var format=BitmapFormat.FromBitmap(bitmap,TwPixelType.Palette);

                Assert.Equal(TwPixelType.Palette,format.PixelType);
                Assert.Equal(8,format.BitsPerPixel);
            }
        }

        [Fact]
        public void FromBitmap_Indexed1_Palette_ReturnsPalette1Format() {
            using(var bitmap=CreateIndexedBitmap(PixelFormat.Format1bppIndexed,Color.Black,Color.White)) {
                var format=BitmapFormat.FromBitmap(bitmap,TwPixelType.Palette);

                Assert.Equal(TwPixelType.Palette,format.PixelType);
                Assert.Equal(1,format.BitsPerPixel);
                Assert.Equal(new short[] { 1 },format.BitsPerSample);
            }
        }

        [Fact]
        public void FromBitmap_Indexed4_Palette_ReturnsPalette4Format() {
            using(var bitmap=CreateIndexedBitmap(PixelFormat.Format4bppIndexed,Color.Black,Color.White)) {
                var format=BitmapFormat.FromBitmap(bitmap,TwPixelType.Palette);

                Assert.Equal(TwPixelType.Palette,format.PixelType);
                Assert.Equal(4,format.BitsPerPixel);
                Assert.Equal(new short[] { 4 },format.BitsPerSample);
            }
        }

        [Theory]
        [InlineData(1,1,1)]
        [InlineData(7,1,1)]
        [InlineData(8,1,1)]
        [InlineData(9,1,2)]
        [InlineData(17,1,3)]
        [InlineData(33,1,5)]
        [InlineData(1,4,1)]
        [InlineData(2,4,1)]
        [InlineData(3,4,2)]
        [InlineData(9,4,5)]
        public void GetPackedRowBytes_PaletteFormats_ReturnsPackedRows(int width,int bitsPerPixel,int expected) {
            var format=bitsPerPixel==1?BitmapFormat.Palette1:BitmapFormat.Palette4;

            Assert.Equal(expected,format.GetPackedRowBytes(width));
        }

        [Theory]
        [InlineData(1,1,4)]
        [InlineData(7,1,4)]
        [InlineData(8,1,4)]
        [InlineData(9,1,4)]
        [InlineData(17,1,4)]
        [InlineData(33,1,8)]
        [InlineData(1,4,4)]
        [InlineData(2,4,4)]
        [InlineData(3,4,4)]
        [InlineData(7,4,4)]
        [InlineData(9,4,8)]
        public void GetRowBytes_PaletteFormats_AlignsRowsTo32BitBoundary(int width,int bitsPerPixel,int expected) {
            var format=bitsPerPixel==1?BitmapFormat.Palette1:BitmapFormat.Palette4;

            Assert.Equal(expected,format.GetRowBytes(width));
            Assert.Equal(0,format.GetRowBytes(width)%4);
        }

        [Fact]
        public void FromBitmap_Null_Throws() {
            Assert.Throws<ArgumentNullException>(() => BitmapFormat.FromBitmap(null,TwPixelType.RGB));
        }

        [Theory]
        [InlineData(PixelFormat.Format32bppArgb)]
        [InlineData(PixelFormat.Format32bppPArgb)]
        [InlineData(PixelFormat.Format16bppRgb555)]
        [InlineData(PixelFormat.Format16bppGrayScale)]
        public void FromBitmap_UnsupportedPixelFormat_Throws(PixelFormat pixelFormat) {
            using(var bitmap=new Bitmap(1,1,pixelFormat)) {
                Assert.Throws<NotSupportedException>(() => BitmapFormat.FromBitmap(bitmap,TwPixelType.RGB));
            }
        }

        [Fact]
        public void GetPackedRowBytes_Overflow_Throws() {
            Assert.Throws<OverflowException>(() => BitmapFormat.Rgb48.GetPackedRowBytes(int.MaxValue));
            Assert.Throws<OverflowException>(() => BitmapFormat.Rgb48.GetRowBytes(int.MaxValue));
        }

        internal static Bitmap CreateIndexedBitmap(PixelFormat format, params Color[] colors) {            var bitmap=new Bitmap(4,1,format);
            var palette=bitmap.Palette;
            for(var i=0; i<colors.Length && i<palette.Entries.Length; i++) {
                palette.Entries[i]=colors[i];
            }
            bitmap.Palette=palette;
            return bitmap;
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
