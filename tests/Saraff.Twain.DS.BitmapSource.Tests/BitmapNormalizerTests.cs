using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class BitmapNormalizerTests {

        [Fact]
        public void Prepare_Rgb24_ReturnsSameInstance() {
            using(var source=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.RGB);

                Assert.Same(source,result);
            }
        }

        [Fact]
        public void Prepare_Rgb48_ReturnsSameInstance() {
            using(var source=new Bitmap(1,1,PixelFormat.Format48bppRgb)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.RGB);

                Assert.Same(source,result);
            }
        }

        [Fact]
        public void Prepare_Argb32_ConvertsToRgb24() {
            using(var source=new Bitmap(2,2,PixelFormat.Format32bppArgb)) {
                source.SetPixel(0,0,Color.FromArgb(128,10,20,30));

                var result=BitmapNormalizer.Prepare(source,TwPixelType.RGB);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format24bppRgb,result.PixelFormat);
                    Assert.Equal(source.Width,result.Width);
                    Assert.Equal(source.Height,result.Height);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_GrayRequest_ConvertsRgb24ToGray8() {
            using(var source=new Bitmap(1,1,PixelFormat.Format24bppRgb)) {
                source.SetPixel(0,0,Color.FromArgb(255,0,0));

                var result=BitmapNormalizer.Prepare(source,TwPixelType.Gray);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format8bppIndexed,result.PixelFormat);

                    var color=result.GetPixel(0,0);
                    Assert.Equal(color.R,color.G);
                    Assert.Equal(color.R,color.B);
                    Assert.InRange(color.R,75,77);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_IdentityGray8_ReturnsSameInstance() {
            using(var source=BitmapFormatTests.CreateGray8Bitmap()) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Gray);

                Assert.Same(source,result);
            }
        }

        [Fact]
        public void Prepare_ColoredIndexed_ConvertsToRgb24() {
            using(var source=new Bitmap(1,1,PixelFormat.Format8bppIndexed)) {
                var palette=source.Palette;
                palette.Entries[0]=Color.Red;
                source.Palette=palette;

                var result=BitmapNormalizer.Prepare(source,TwPixelType.RGB);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format24bppRgb,result.PixelFormat);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_BilevelForGrayRequest_ConvertsToGray8() {
            using(var source=new Bitmap(2,2,PixelFormat.Format1bppIndexed)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Gray);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format8bppIndexed,result.PixelFormat);
                    Assert.True(BitmapNormalizer.IsIdentityGrayscale(result));
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_BilevelRequest_ReturnsRgb24() {
            using(var source=new Bitmap(2,2,PixelFormat.Format1bppIndexed)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.BW);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format24bppRgb,result.PixelFormat);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_Indexed8ForPaletteRequest_ReturnsSameInstance() {
            using(var source=BitmapFormatTests.CreateGray8Bitmap()) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette);

                Assert.Same(source,result);
            }
        }

        [Fact]
        public void Prepare_Rgb24ForPaletteRequest_ConvertsToIndexed8() {
            using(var source=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                source.SetPixel(0,0,Color.Red);

                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format8bppIndexed,result.PixelFormat);
                    Assert.InRange(result.Palette.Entries.Length,2,256);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_BilevelForPalette8Request_ConvertsToIndexed8() {
            using(var source=new Bitmap(2,2,PixelFormat.Format1bppIndexed)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette,8);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format8bppIndexed,result.PixelFormat);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_Indexed1ForPaletteRequest_PreservesDepth() {
            using(var source=BitmapFormatTests.CreateIndexedBitmap(PixelFormat.Format1bppIndexed,Color.Black,Color.White)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette);

                Assert.Same(source,result);
            }
        }

        [Fact]
        public void Prepare_Indexed4ForPaletteRequest_PreservesDepth() {
            using(var source=BitmapFormatTests.CreateIndexedBitmap(PixelFormat.Format4bppIndexed,Color.Black,Color.White)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette);

                Assert.Same(source,result);
            }
        }

        [Fact]
        public void Prepare_Indexed1ForPalette4Request_ConvertsToIndexed4() {
            using(var source=BitmapFormatTests.CreateIndexedBitmap(PixelFormat.Format1bppIndexed,Color.Red,Color.Blue)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette,4);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format4bppIndexed,result.PixelFormat);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_Indexed1ForPalette8Request_ConvertsToIndexed8() {
            using(var source=BitmapFormatTests.CreateIndexedBitmap(PixelFormat.Format1bppIndexed,Color.Red,Color.Blue)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette,8);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format8bppIndexed,result.PixelFormat);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_Rgb24ForPalette1Request_ConvertsToIndexed1() {
            using(var source=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette,1);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format1bppIndexed,result.PixelFormat);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_Rgb24ForPalette4Request_ConvertsToIndexed4() {
            using(var source=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette,4);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format4bppIndexed,result.PixelFormat);
                } finally {
                    if(!ReferenceEquals(source,result)) {
                        result.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Prepare_InvalidPaletteDepthForIndexed4_PreservesDepth() {
            using(var source=BitmapFormatTests.CreateIndexedBitmap(PixelFormat.Format4bppIndexed,Color.Black,Color.White)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette,24);

                Assert.Same(source,result);
            }
        }

        [Fact]
        public void Prepare_Null_Throws() {
            Assert.Throws<ArgumentNullException>(() => BitmapNormalizer.Prepare(null,TwPixelType.RGB));
        }

        [Fact]
        public void ToRgb24_Null_Throws() {
            Assert.Throws<ArgumentNullException>(() => BitmapNormalizer.ToRgb24(null));
        }

        [Fact]
        public void ToGrayscale8_Null_Throws() {
            Assert.Throws<ArgumentNullException>(() => BitmapNormalizer.ToGrayscale8(null));
        }

        [Fact]
        public void ToIndexed_Null_Throws() {
            Assert.Throws<ArgumentNullException>(() => BitmapNormalizer.ToIndexed(null,8));
        }

        [Fact]
        public void IsIdentityGrayscale_Null_ReturnsFalse() {
            Assert.False(BitmapNormalizer.IsIdentityGrayscale(null));
        }

        [Fact]
        public void IsIdentityGrayscale_Rgb_ReturnsFalse() {
            using(var bitmap=new Bitmap(1,1,PixelFormat.Format24bppRgb)) {
                Assert.False(BitmapNormalizer.IsIdentityGrayscale(bitmap));
            }
        }

        [Fact]
        public void IsIdentityGrayscale_NonIdentityPalette_ReturnsFalse() {
            using(var bitmap=new Bitmap(1,1,PixelFormat.Format8bppIndexed)) {
                var palette=bitmap.Palette;
                palette.Entries[0]=Color.Red;
                bitmap.Palette=palette;

                Assert.False(BitmapNormalizer.IsIdentityGrayscale(bitmap));
            }
        }

        [Fact]
        public void ToRgb24_Gray16_UsesHighByteAsGrayLevel() {
            using(var source=new Bitmap(2,1,PixelFormat.Format16bppGrayScale)) {
                var data=source.LockBits(
                    new Rectangle(0,0,2,1),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format16bppGrayScale);
                try {
                    Marshal.Copy(new byte[] { 0x00,0x80,0xFF,0xFF },0,data.Scan0,4);
                } finally {
                    source.UnlockBits(data);
                }

                var result=BitmapNormalizer.ToRgb24(source);
                try {
                    Assert.Equal(PixelFormat.Format24bppRgb,result.PixelFormat);

                    var first=result.GetPixel(0,0);
                    Assert.Equal(128,first.R);
                    Assert.Equal(128,first.G);
                    Assert.Equal(128,first.B);

                    var second=result.GetPixel(1,0);
                    Assert.Equal(255,second.R);
                } finally {
                    result.Dispose();
                }
            }
        }

        [Fact]
        public void ToRgb24_PreservesResolution() {
            using(var source=new Bitmap(2,2,PixelFormat.Format32bppArgb)) {
                source.SetResolution(300f,150f);

                var result=BitmapNormalizer.ToRgb24(source);
                try {
                    Assert.Equal(300f,result.HorizontalResolution,0);
                    Assert.Equal(150f,result.VerticalResolution,0);
                } finally {
                    result.Dispose();
                }
            }
        }

        [Fact]
        public void ToGrayscale8_PreservesResolution() {
            using(var source=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                source.SetResolution(300f,150f);

                var result=BitmapNormalizer.Prepare(source,TwPixelType.Gray);
                try {
                    Assert.Equal(300f,result.HorizontalResolution,0);
                    Assert.Equal(150f,result.VerticalResolution,0);
                } finally {
                    result.Dispose();
                }
            }
        }

        [Fact]
        public void ToIndexed_PreservesResolution() {
            using(var source=new Bitmap(2,2,PixelFormat.Format24bppRgb)) {
                source.SetResolution(300f,150f);

                var result=BitmapNormalizer.ToIndexed(source,8);
                try {
                    Assert.Equal(300f,result.HorizontalResolution,0);
                    Assert.Equal(150f,result.VerticalResolution,0);
                } finally {
                    result.Dispose();
                }
            }
        }

        [Fact]
        public void Prepare_ColoredIndexedForGray_ProducesIdentityGrayscale() {
            using(var source=new Bitmap(1,1,PixelFormat.Format8bppIndexed)) {
                var palette=source.Palette;
                palette.Entries[0]=Color.Red;
                source.Palette=palette;

                var result=BitmapNormalizer.Prepare(source,TwPixelType.Gray);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format8bppIndexed,result.PixelFormat);
                    Assert.True(BitmapNormalizer.IsIdentityGrayscale(result));
                } finally {
                    result.Dispose();
                }
            }
        }

        [Fact]
        public void Prepare_Argb32ForPalette_ConvertsToIndexed8() {
            using(var source=new Bitmap(2,2,PixelFormat.Format32bppArgb)) {
                var result=BitmapNormalizer.Prepare(source,TwPixelType.Palette);
                try {
                    Assert.NotSame(source,result);
                    Assert.Equal(PixelFormat.Format8bppIndexed,result.PixelFormat);
                } finally {
                    result.Dispose();
                }
            }
        }
    }
}
