using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    [Trait("Specification","TWAIN 2.4")]
    public sealed class TwainSpecificationTests {

        [Fact]
        public void TwElement8_Layout_MatchesTwainElement8() {
            Assert.Equal(4,Marshal.SizeOf(typeof(TwElement8)));
            Assert.Equal(0,(int)Marshal.OffsetOf(typeof(TwElement8),nameof(TwElement8.Index)));
            Assert.Equal(1,(int)Marshal.OffsetOf(typeof(TwElement8),nameof(TwElement8.Channel1)));
            Assert.Equal(2,(int)Marshal.OffsetOf(typeof(TwElement8),nameof(TwElement8.Channel2)));
            Assert.Equal(3,(int)Marshal.OffsetOf(typeof(TwElement8),nameof(TwElement8.Channel3)));
        }

        [Fact]
        public void TwPalette8_Layout_MatchesTwainPalette8() {
            Assert.Equal(1028,Marshal.SizeOf(typeof(TwPalette8)));
            Assert.Equal(0,(int)Marshal.OffsetOf(typeof(TwPalette8),nameof(TwPalette8.NumColors)));
            Assert.Equal(2,(int)Marshal.OffsetOf(typeof(TwPalette8),nameof(TwPalette8.PaletteType)));
            Assert.Equal(4,(int)Marshal.OffsetOf(typeof(TwPalette8),nameof(TwPalette8.Colors)));
        }

        [Fact]
        public void TwPalette8_FromColors_SetsIndexAndRgbChannels() {
            var palette=TwPalette8.FromColors(new[] { Color.FromArgb(1,2,3),Color.FromArgb(4,5,6) });

            Assert.Equal((ushort)2,palette.NumColors);
            Assert.Equal(TwPA.RGB,palette.PaletteType);
            Assert.Equal((byte)0,palette.Colors[0].Index);
            Assert.Equal((byte)1,palette.Colors[0].Channel1);
            Assert.Equal((byte)2,palette.Colors[0].Channel2);
            Assert.Equal((byte)3,palette.Colors[0].Channel3);
            Assert.Equal((byte)1,palette.Colors[1].Index);
            Assert.Equal((byte)4,palette.Colors[1].Channel1);
            Assert.Equal((byte)5,palette.Colors[1].Channel2);
            Assert.Equal((byte)6,palette.Colors[1].Channel3);
            Assert.Equal((byte)2,palette.Colors[2].Index);
            Assert.Equal((byte)0,palette.Colors[2].Channel1);
        }

        [Fact]
        public void TwPalette8_FromColors_TruncatesToMaxColors() {
            var colors=new Color[TwPalette8.MaxColors+10];
            for(var i=0; i<colors.Length; i++) {
                colors[i]=Color.FromArgb(i&0xFF,(i+1)&0xFF,(i+2)&0xFF);
            }

            var palette=TwPalette8.FromColors(colors);

            Assert.Equal((ushort)TwPalette8.MaxColors,palette.NumColors);
            Assert.Equal((byte)(TwPalette8.MaxColors-1),palette.Colors[TwPalette8.MaxColors-1].Index);
        }

        [Fact]
        public void TwPalette8_FromColors_Null_ProducesEmptyPalette() {
            var palette=TwPalette8.FromColors(null);

            Assert.Equal((ushort)0,palette.NumColors);
            Assert.Equal(TwPA.RGB,palette.PaletteType);
            Assert.Equal(TwPalette8.MaxColors,palette.Colors.Length);
            Assert.All(palette.Colors,entry => Assert.Equal((byte)0,entry.Channel1));
        }

        [Fact]
        public void TwPalette8_CreateDefaultColors_For1Bit_IsBlackAndWhite() {
            var colors=TwPalette8.CreateDefaultColors(1);

            Assert.Equal(2,colors.Length);
            Assert.Equal(Color.Black.ToArgb(),colors[0].ToArgb());
            Assert.Equal(Color.White.ToArgb(),colors[1].ToArgb());
        }

        [Fact]
        public void TwPalette8_CreateDefaultColors_For4Bit_IsSixteenGrayscaleEntries() {
            var colors=TwPalette8.CreateDefaultColors(4);

            Assert.Equal(16,colors.Length);
            for(var i=0; i<colors.Length; i++) {
                Assert.Equal(i*17,colors[i].R);
                Assert.Equal(i*17,colors[i].G);
                Assert.Equal(i*17,colors[i].B);
            }
        }

        [Fact]
        public void TwPalette8_CreateDefaultColors_For8Bit_Is256GrayscaleEntries() {
            var colors=TwPalette8.CreateDefaultColors(8);

            Assert.Equal(256,colors.Length);
            for(var i=0; i<colors.Length; i++) {
                Assert.Equal(i,colors[i].R);
                Assert.Equal(i,colors[i].G);
                Assert.Equal(i,colors[i].B);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(24)]
        [InlineData(48)]
        public void TwPalette8_CreateDefaultColors_ForNonPaletteDepth_FallsBackTo256Grayscale(int bitsPerPixel) {
            var colors=TwPalette8.CreateDefaultColors(bitsPerPixel);

            Assert.Equal(256,colors.Length);
            Assert.Equal(255,colors[255].R);
        }

        [Fact]
        public void ImageInfo_SerializesToTwainImageInfoSize() {
            var bytes=MarshalImageInfo(new ImageInfo {
                BitsPerPixel=24,
                BitsPerSample=new short[] { 8,8,8 },
                Compression=TwCompression.None,
                ImageLength=10,
                ImageWidth=20,
                PixelType=TwPixelType.RGB,
                Planar=false,
                XResolution=300f,
                YResolution=150f
            });

            Assert.Equal(42,bytes.Length);
        }

        [Fact]
        public void ImageInfo_Rgb_SerializesToTwainImageInfoLayout() {
            var bytes=MarshalImageInfo(new ImageInfo {
                BitsPerPixel=24,
                BitsPerSample=new short[] { 8,8,8 },
                Compression=TwCompression.None,
                ImageLength=10,
                ImageWidth=20,
                PixelType=TwPixelType.RGB,
                Planar=false,
                XResolution=300f,
                YResolution=150f
            });

            Assert.Equal(300,ReadUInt16(bytes,0));
            Assert.Equal(0,ReadInt16(bytes,2));
            Assert.Equal(150,ReadUInt16(bytes,4));
            Assert.Equal(0,ReadInt16(bytes,6));
            Assert.Equal(20,ReadInt32(bytes,8));
            Assert.Equal(10,ReadInt32(bytes,12));
            Assert.Equal(8,ReadInt16(bytes,16));
            Assert.Equal(8,ReadInt16(bytes,18));
            Assert.Equal(8,ReadInt16(bytes,20));
            Assert.Equal(0,ReadInt16(bytes,22));
            Assert.Equal(0,ReadInt16(bytes,24));
            Assert.Equal(3,ReadInt16(bytes,32));
            Assert.Equal(24,ReadInt16(bytes,34));
            Assert.Equal(0,ReadInt16(bytes,36));
            Assert.Equal((short)TwPixelType.RGB,ReadInt16(bytes,38));
            Assert.Equal((ushort)TwCompression.None,ReadUInt16(bytes,40));
        }

        [Fact]
        public void ImageInfo_Gray_SerializesWithOneSample() {
            var bytes=MarshalImageInfo(new ImageInfo {
                BitsPerPixel=8,
                BitsPerSample=new short[] { 8 },
                Compression=TwCompression.None,
                ImageLength=4,
                ImageWidth=5,
                PixelType=TwPixelType.Gray,
                Planar=false,
                XResolution=96f,
                YResolution=96f
            });

            Assert.Equal(8,ReadInt16(bytes,16));
            Assert.Equal(0,ReadInt16(bytes,18));
            Assert.Equal(1,ReadInt16(bytes,32));
            Assert.Equal(8,ReadInt16(bytes,34));
            Assert.Equal((short)TwPixelType.Gray,ReadInt16(bytes,38));
        }

        [Fact]
        public void ImageInfo_Rgb48_SerializesWithThree16BitSamples() {
            var bytes=MarshalImageInfo(new ImageInfo {
                BitsPerPixel=48,
                BitsPerSample=new short[] { 16,16,16 },
                Compression=TwCompression.None,
                ImageLength=2,
                ImageWidth=3,
                PixelType=TwPixelType.RGB,
                Planar=false,
                XResolution=96f,
                YResolution=96f
            });

            Assert.Equal(16,ReadInt16(bytes,16));
            Assert.Equal(16,ReadInt16(bytes,18));
            Assert.Equal(16,ReadInt16(bytes,20));
            Assert.Equal(0,ReadInt16(bytes,22));
            Assert.Equal(3,ReadInt16(bytes,32));
            Assert.Equal(48,ReadInt16(bytes,34));
        }

        [Fact]
        public void ImageInfo_Palette_SerializesAsSingleSample() {
            var bytes=MarshalImageInfo(new ImageInfo {
                BitsPerPixel=4,
                BitsPerSample=new short[] { 4 },
                Compression=TwCompression.None,
                ImageLength=2,
                ImageWidth=3,
                PixelType=TwPixelType.Palette,
                Planar=false,
                XResolution=96f,
                YResolution=96f
            });

            Assert.Equal(4,ReadInt16(bytes,16));
            Assert.Equal(0,ReadInt16(bytes,18));
            Assert.Equal(1,ReadInt16(bytes,32));
            Assert.Equal(4,ReadInt16(bytes,34));
            Assert.Equal((short)TwPixelType.Palette,ReadInt16(bytes,38));
        }

        [Fact]
        public void SetupFileXferLayoutMatchesTwain24() {
            var _type=typeof(DataSource).Assembly.GetType("Saraff.Twain.DS.TwSetupFileXfer",true);

            Assert.NotNull(_type);
            Assert.Equal(260,Marshal.SizeOf(_type));
            Assert.Equal(0,(int)Marshal.OffsetOf(_type,"FileName"));
            Assert.Equal(256,(int)Marshal.OffsetOf(_type,"Format"));
            Assert.Equal(258,(int)Marshal.OffsetOf(_type,"VrefNum"));
        }

        [Fact]
        public void BitmapFormat_RowBytesAre32BitAlignedForAllFormats() {
            var formats=new[] {
                BitmapFormat.Rgb24,
                BitmapFormat.Rgb48,
                BitmapFormat.Gray8,
                BitmapFormat.Palette1,
                BitmapFormat.Palette4,
                BitmapFormat.Palette8
            };

            foreach(var format in formats) {
                for(var width=1; width<=64; width++) {
                    var packed=(int)(((long)width*format.BitsPerPixel+7)/8);
                    var aligned=(packed+3)&~3;

                    Assert.Equal(packed,format.GetPackedRowBytes(width));
                    Assert.Equal(aligned,format.GetRowBytes(width));
                    Assert.Equal(0,format.GetRowBytes(width)%4);
                }
            }
        }

        [Theory]
        [InlineData(PixelFormat.Format24bppRgb,TwPixelType.RGB)]
        [InlineData(PixelFormat.Format8bppIndexed,TwPixelType.Gray)]
        public void MemXfer_UsesTwainImageMemXferSemantics(PixelFormat pixelFormat,TwPixelType pixelType) {
            const int width=7;
            const int height=3;

            using(var bitmap=TestImages.Create(pixelFormat,width,height))
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,bitmap,pixelType);

                var info=source.ImageInfo;
                var packedRowBytes=(info.BitsPerPixel*info.ImageWidth+7)/8;
                var rowBytes=(packedRowBytes+3)&~3;
                var yOffset=0;

                while(true) {
                    var xfer=source.RaiseMemXfer(rowBytes);

                    Assert.Equal(1U,xfer.Rows);
                    Assert.Equal((uint)rowBytes,xfer.BytesPerRow);
                    Assert.Equal(0U,xfer.BytesPerRow%4);
                    Assert.Equal((uint)yOffset,xfer.YOffset);
                    Assert.Equal(0U,xfer.XOffset);
                    Assert.Equal((uint)info.ImageWidth,xfer.Columns);
                    Assert.Equal(TwCompression.None,xfer.Compression);
                    Assert.Equal(xfer.Rows*xfer.BytesPerRow,(uint)xfer.ImageData.Length);

                    for(var i=packedRowBytes; i<rowBytes; i++) {
                        Assert.Equal((byte)0,xfer.ImageData[i]);
                    }

                    yOffset+=(int)xfer.Rows;

                    if(xfer.IsXferDone) {
                        break;
                    }
                }

                Assert.Equal(height,yOffset);
                Assert.Equal(0U,source.RaiseMemXfer(rowBytes).Rows);
            }
        }

        private static byte[] MarshalImageInfo(ImageInfo info) {
            var method=typeof(ImageInfo).GetMethod(
                "ToTwImageInfo",
                BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            Assert.NotNull(method);

            var marshaled=method.Invoke(info,null);
            var size=Marshal.SizeOf(marshaled);
            var buffer=Marshal.AllocHGlobal(size);
            try {
                Marshal.StructureToPtr(marshaled,buffer,false);
                var result=new byte[size];
                Marshal.Copy(buffer,result,0,size);
                return result;
            } finally {
                Marshal.FreeHGlobal(buffer);
            }
        }

        private static short ReadInt16(byte[] buffer,int offset) {
            return BitConverter.ToInt16(buffer,offset);
        }

        private static ushort ReadUInt16(byte[] buffer,int offset) {
            return BitConverter.ToUInt16(buffer,offset);
        }

        private static int ReadInt32(byte[] buffer,int offset) {
            return BitConverter.ToInt32(buffer,offset);
        }
    }
}
