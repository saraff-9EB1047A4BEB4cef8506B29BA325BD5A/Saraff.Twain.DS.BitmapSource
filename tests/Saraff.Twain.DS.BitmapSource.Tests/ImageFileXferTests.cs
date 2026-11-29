using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class ImageFileXferTests {

        [Theory]
        [InlineData(TwFF.Bmp)]
        [InlineData(TwFF.Jfif)]
        [InlineData(TwFF.Png)]
        [InlineData(TwFF.Tiff)]
        public void FileXfer_SupportedFormat_WritesReadableImage(TwFF format) {
            using(var temp=new TempFile())
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(4,3),TwPixelType.RGB);
                source.SetFileXfer(format,temp.FileName);

                source.RaiseFileXfer();

                Assert.True(File.Exists(temp.FileName));
                var bytes=File.ReadAllBytes(temp.FileName);
                Assert.NotEmpty(bytes);
                AssertMagic(format,bytes);

                using(var image=Image.FromFile(temp.FileName)) {
                    Assert.Equal(4,image.Width);
                    Assert.Equal(3,image.Height);
                }
            }
        }

        [Fact]
        public void FileXfer_BmpFromRgb48_ConvertsToRgb24() {
            using(var temp=new TempFile())
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(
                    source,
                    TestImages.CreateRgb48(1,1,new byte[] { 0x11,0x22,0x33,0x44,0x55,0x66 }),
                    TwPixelType.RGB);
                source.SetFileXfer(TwFF.Bmp,temp.FileName);

                source.RaiseFileXfer();

                using(var image=Image.FromFile(temp.FileName)) {
                    Assert.Equal(PixelFormat.Format24bppRgb,image.PixelFormat);
                    Assert.Equal(1,image.Width);
                    Assert.Equal(1,image.Height);
                }
            }
        }

        [Fact]
        public void FileXfer_Palette_EmbedsPaletteAndIndices() {
            using(var temp=new TempFile())
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(
                    source,
                    TestImages.CreateIndexed(
                        PixelFormat.Format8bppIndexed,
                        2,
                        2,
                        new[] { Color.Red,Color.Lime },
                        new byte[] { 0,1 },
                        new byte[] { 1,0 }),
                    TwPixelType.Palette,
                    8);
                source.SetFileXfer(TwFF.Bmp,temp.FileName);

                source.RaiseFileXfer();

                using(var image=Image.FromFile(temp.FileName)) {
                    var bitmap=(Bitmap)image;
                    Assert.Equal(PixelFormat.Format8bppIndexed,bitmap.PixelFormat);
                    Assert.Equal(Color.Red.ToArgb(),bitmap.GetPixel(0,0).ToArgb());
                    Assert.Equal(Color.Lime.ToArgb(),bitmap.GetPixel(1,0).ToArgb());
                    Assert.Equal(Color.Lime.ToArgb(),bitmap.GetPixel(0,1).ToArgb());
                    Assert.Equal(Color.Red.ToArgb(),bitmap.GetPixel(1,1).ToArgb());
                }
            }
        }

        [Theory]
        [InlineData(TwFF.Exif)]
        [InlineData(TwFF.TiffMulti)]
        [InlineData(TwFF.Jp2)]
        public void FileXfer_UnsupportedFormat_FailsWithBadValue(TwFF format) {
            using(var temp=new TempFile())
            using(var source=new RecordingBitmapDataSource()) {
                source.SetFileXfer(format,temp.FileName);

                var ex=Assert.Throws<DataSourceException>(() => source.RaiseFileXfer());

                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.BadValue,ex.ConditionCode);
                Assert.Contains(format.ToString(),ex.Message);
                Assert.False(File.Exists(temp.FileName));
            }
        }

        [Fact]
        public void FileXfer_BeforeAcquire_FailsWithBummer() {
            using(var temp=new TempFile())
            using(var source=new RecordingBitmapDataSource()) {
                source.SetFileXfer(TwFF.Bmp,temp.FileName);

                var ex=Assert.Throws<DataSourceException>(() => source.RaiseFileXfer());

                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.Bummer,ex.ConditionCode);
            }
        }

        [Fact]
        public void FileXfer_InvalidFileName_FailsWithBummer() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(1,1),TwPixelType.RGB);
                source.SetFileXfer(TwFF.Bmp,"\0invalid.bmp");

                var ex=Assert.Throws<DataSourceException>(() => source.RaiseFileXfer());

                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.Bummer,ex.ConditionCode);
            }
        }

        [Fact]
        public void FileXfer_OverwritesExistingFile() {
            using(var temp=new TempFile())
            using(var source=new RecordingBitmapDataSource()) {
                File.WriteAllBytes(temp.FileName,new byte[] { 1,2,3,4,5,6,7,8 });
                TestImages.Acquire(source,TestImages.CreateRgb24(2,2),TwPixelType.RGB);
                source.SetFileXfer(TwFF.Bmp,temp.FileName);

                source.RaiseFileXfer();

                AssertMagic(TwFF.Bmp,File.ReadAllBytes(temp.FileName));
                using(var image=Image.FromFile(temp.FileName)) {
                    Assert.Equal(2,image.Width);
                    Assert.Equal(2,image.Height);
                }
            }
        }

        private static void AssertMagic(TwFF format,byte[] bytes) {
            switch(format) {
                case TwFF.Bmp:
                    Assert.True(bytes.Length>=2);
                    Assert.Equal((byte)'B',bytes[0]);
                    Assert.Equal((byte)'M',bytes[1]);
                    break;
                case TwFF.Jfif:
                    Assert.True(bytes.Length>=3);
                    Assert.Equal(0xFF,bytes[0]);
                    Assert.Equal(0xD8,bytes[1]);
                    Assert.Equal(0xFF,bytes[2]);
                    break;
                case TwFF.Png:
                    Assert.True(bytes.Length>=8);
                    Assert.Equal(
                        new byte[] { 0x89,0x50,0x4E,0x47,0x0D,0x0A,0x1A,0x0A },
                        bytes.Take(8).ToArray());
                    break;
                case TwFF.Tiff:
                    Assert.True(bytes.Length>=4);
                    var littleEndian=
                        bytes[0]==(byte)'I' &&
                        bytes[1]==(byte)'I' &&
                        bytes[2]==0x2A &&
                        bytes[3]==0x00;
                    var bigEndian=
                        bytes[0]==(byte)'M' &&
                        bytes[1]==(byte)'M' &&
                        bytes[2]==0x00 &&
                        bytes[3]==0x2A;
                    Assert.True(littleEndian||bigEndian);
                    break;
                default:
                    throw new InvalidOperationException(string.Format("No magic signature defined for {0}.",format));
            }
        }

        private sealed class TempFile:IDisposable {
            public TempFile() {
                this.FileName=Path.Combine(
                    Path.GetTempPath(),
                    "Saraff.Twain.DS.BitmapSource.Tests",
                    Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path.GetDirectoryName(this.FileName));
            }

            public string FileName {
                get;
            }

            public void Dispose() {
                try {
                    if(File.Exists(this.FileName)) {
                        File.Delete(this.FileName);
                    }
                } catch(IOException) {
                } catch(UnauthorizedAccessException) {
                }
            }
        }
    }
}
