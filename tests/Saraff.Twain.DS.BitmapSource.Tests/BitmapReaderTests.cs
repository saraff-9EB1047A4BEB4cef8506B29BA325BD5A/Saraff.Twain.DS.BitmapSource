using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class BitmapReaderTests {

        [Fact]
        public void ReadRows_Rgb24_ReversesChannels() {
            using(var bitmap=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                bitmap.SetPixel(0,0,Color.FromArgb(10,20,30));
                bitmap.SetPixel(1,0,Color.FromArgb(40,50,60));
                bitmap.SetPixel(0,1,Color.FromArgb(70,80,90));
                bitmap.SetPixel(1,1,Color.FromArgb(100,110,120));

                using(var reader=new BitmapReader(bitmap,BitmapFormat.Rgb24)) {
                    var row=reader.ReadRows(1);

                    Assert.Equal(6,reader.BytesPerRow);
                    Assert.Equal(new byte[] { 10,20,30,40,50,60 },row);
                    Assert.Equal(1,reader.RowsAffected);
                    Assert.Equal(1,reader.RowsOffset);
                    Assert.False(reader.IsDone);
                }
            }
        }

        [Fact]
        public void ReadRows_Rgb48_ReversesSamples() {
            using(var bitmap=new Bitmap(1,1,PixelFormat.Format48bppRgb)) {
                var data=bitmap.LockBits(
                    new Rectangle(0,0,1,1),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format48bppRgb);
                try {
                    Marshal.Copy(
                        new byte[] { 0x11,0x11,0x22,0x22,0x33,0x33 },
                        0,
                        data.Scan0,
                        6);
                } finally {
                    bitmap.UnlockBits(data);
                }

                using(var reader=new BitmapReader(bitmap,BitmapFormat.Rgb48)) {
                    var row=reader.ReadRows(1);

                    Assert.Equal(new byte[] { 0x33,0x33,0x22,0x22,0x11,0x11 },row);
                }
            }
        }

        [Fact]
        public void ReadRows_Gray8_KeepsValues() {
            using(var bitmap=BitmapFormatTests.CreateGray8Bitmap()) {
                var data=bitmap.LockBits(
                    new Rectangle(0,0,2,2),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format8bppIndexed);
                try {
                    Marshal.Copy(new byte[] { 10,20,30,40 },0,data.Scan0,4);
                } finally {
                    bitmap.UnlockBits(data);
                }

                using(var reader=new BitmapReader(bitmap,BitmapFormat.Gray8)) {
                    Assert.Equal(new byte[] { 10,20 },reader.ReadRows(1));
                    Assert.Equal(2,reader.BytesPerRow);
                }
            }
        }

        [Fact]
        public void ReadRows_ReadsRemainingRowsAndMarksDone() {
            using(var bitmap=BitmapFormatTests.CreateGray8Bitmap()) {
                using(var reader=new BitmapReader(bitmap,BitmapFormat.Gray8)) {
                    var data=reader.ReadRows(10);

                    Assert.Equal(2,reader.RowsAffected);
                    Assert.Equal(2,reader.RowsOffset);
                    Assert.True(reader.IsDone);
                    Assert.Equal(4,data.Length);
                    Assert.Empty(reader.ReadRows(1));
                }
            }
        }

        [Fact]
        public void ReadRows_Zero_ReturnsEmpty() {
            using(var bitmap=BitmapFormatTests.CreateGray8Bitmap()) {
                using(var reader=new BitmapReader(bitmap,BitmapFormat.Gray8)) {
                    var data=reader.ReadRows(0);

                    Assert.Empty(data);
                    Assert.Equal(0,reader.RowsAffected);
                    Assert.Equal(0,reader.RowsOffset);
                    Assert.False(reader.IsDone);
                }
            }
        }
    }
}
