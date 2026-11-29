using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class BitmapDataSourceBehaviorTests {

        [Fact]
        public void Acquire_Throws_WrappedAsBummer() {
            using(var source=new RecordingBitmapDataSource()) {
                source.SetAcquire(() => throw new InvalidOperationException("boom"));
                source.Configure(indeterminate:false,pending:1);

                var ex=Assert.Throws<DataSourceException>(() => source.RaiseEndXfer());

                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.Bummer,ex.ConditionCode);
                Assert.Equal("boom",ex.Message);
            }
        }

        [Fact]
        public void ImageInfo_Rgb24_DescribesChunkyUncompressedImage() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(3,2),TwPixelType.RGB);

                var info=source.ImageInfo;

                Assert.Equal(TwPixelType.RGB,info.PixelType);
                Assert.Equal(24,info.BitsPerPixel);
                Assert.Equal(new short[] { 8,8,8 },info.BitsPerSample);
                Assert.Equal(TwCompression.None,info.Compression);
                Assert.False(info.Planar);
                Assert.Equal(3,info.ImageWidth);
                Assert.Equal(2,info.ImageLength);
                Assert.True(info.XResolution>0);
                Assert.True(info.YResolution>0);
            }
        }

        [Fact]
        public void ImageInfo_Rgb48_DescribesThree16BitSamples() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(
                    source,
                    TestImages.CreateRgb48(1,1,new byte[] { 0x11,0x22,0x33,0x44,0x55,0x66 }),
                    TwPixelType.RGB);

                var info=source.ImageInfo;

                Assert.Equal(TwPixelType.RGB,info.PixelType);
                Assert.Equal(48,info.BitsPerPixel);
                Assert.Equal(new short[] { 16,16,16 },info.BitsPerSample);
            }
        }

        [Fact]
        public void ImageInfo_Gray_DescribesSingleSample() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateGray8(2,2),TwPixelType.Gray);

                var info=source.ImageInfo;

                Assert.Equal(TwPixelType.Gray,info.PixelType);
                Assert.Equal(8,info.BitsPerPixel);
                Assert.Equal(new short[] { 8 },info.BitsPerSample);
            }
        }

        [Fact]
        public void ImageInfo_Resolution_ComesFromBitmapDpi() {
            var bitmap=TestImages.CreateRgb24(2,2);
            bitmap.SetResolution(300f,150f);

            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,bitmap,TwPixelType.RGB);

                Assert.Equal(300f,source.ImageInfo.XResolution,0);
                Assert.Equal(150f,source.ImageInfo.YResolution,0);
            }
        }

        [Fact]
        public void ImageInfo_BitsPerSample_IsNotSharedBetweenAcquisitions() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(1,1),TwPixelType.RGB);
                source.ImageInfo.BitsPerSample[0]=99;

                source.Reset();
                TestImages.Acquire(source,TestImages.CreateRgb24(1,1),TwPixelType.RGB);

                Assert.Equal(new short[] { 8,8,8 },source.ImageInfo.BitsPerSample);
            }
        }

        [Fact]
        public void MemXferBufferSize_GrowsToHoldTwoRows() {
            using(var source=new RecordingBitmapDataSource()) {
                source.MemXferBufferSize=1;

                TestImages.Acquire(source,TestImages.CreateRgb24(10,1),TwPixelType.RGB);

                var packedRowBytes=(10*24+7)/8;
                var rowBytes=(packedRowBytes+3)&~3;
                Assert.True(source.MemXferBufferSize>=rowBytes*2);
            }
        }

        [Fact]
        public void MemXferBufferSize_IsNotShrunk() {
            using(var source=new RecordingBitmapDataSource()) {
                source.MemXferBufferSize=1_000_000;

                TestImages.Acquire(source,TestImages.CreateRgb24(1,1),TwPixelType.RGB);

                Assert.Equal(1_000_000U,source.MemXferBufferSize);
            }
        }

        [Fact]
        public void PaletteGet_AfterNonPaletteImage_ReturnsDefaultGrayscale() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(1,1),TwPixelType.RGB);

                var palette=ReadPalette(source,TwMSG.Get);

                Assert.Equal((ushort)256,palette.NumColors);
                Assert.Equal(TwPA.RGB,palette.PaletteType);
                Assert.Equal(255,palette.Colors[255].Channel1);
            }
        }

        [Fact]
        public void Reset_ReleasesAcquiredImage() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(1,1),TwPixelType.RGB);

                source.Reset();

                var ex=Assert.Throws<DataSourceException>(() => source.RaiseNativeXfer());
                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.Bummer,ex.ConditionCode);
            }
        }

        [Fact]
        public void Acquire_Argb32_ConvertsToRgb24() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,new Bitmap(3,2,PixelFormat.Format32bppArgb),TwPixelType.RGB);

                Assert.Equal(TwPixelType.RGB,source.ImageInfo.PixelType);
                Assert.Equal(24,source.ImageInfo.BitsPerPixel);

                var xfer=source.RaiseMemXfer(1000);
                Assert.Equal(12U,xfer.BytesPerRow);
                Assert.Equal(24,xfer.ImageData.Length);
                Assert.True(xfer.IsXferDone);
            }
        }

        [Fact]
        public void Acquire_RgbForPalette_ProducesPaletteImage() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(2,2),TwPixelType.Palette);

                Assert.Equal(TwPixelType.Palette,source.ImageInfo.PixelType);
                Assert.Equal(8,source.ImageInfo.BitsPerPixel);

                var palette=ReadPalette(source,TwMSG.Get);
                Assert.Equal((ushort)256,palette.NumColors);
            }
        }

        [Fact]
        public void Acquire_RgbForGray_ProducesGrayImage() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(2,2),TwPixelType.Gray);

                Assert.Equal(TwPixelType.Gray,source.ImageInfo.PixelType);
                Assert.Equal(8,source.ImageInfo.BitsPerPixel);
                Assert.Equal(new short[] { 8 },source.ImageInfo.BitsPerSample);
            }
        }

        private static TwPalette8 ReadPalette(RecordingBitmapDataSource source,TwMSG msg) {
            var data=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(TwPalette8)));
            try {
                var rc=source.RaiseProcessRequest(TwDG.Image,TwDAT.Palette8,msg,data);
                Assert.Equal(TwRC.Success,rc);
                return (TwPalette8)Marshal.PtrToStructure(data,typeof(TwPalette8));
            } finally {
                Marshal.FreeHGlobal(data);
            }
        }
    }
}
