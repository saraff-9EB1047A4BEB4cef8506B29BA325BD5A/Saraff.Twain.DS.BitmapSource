using System;
using System.Drawing;
using System.Drawing.Imaging;
using Saraff.Twain.DS;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class ImageMemXferTests {

        [Fact]
        public void MemXfer_MemFile_ThrowsNotSupported() {
            using(var source=new RecordingBitmapDataSource()) {
                Assert.Throws<NotSupportedException>(() => source.RaiseMemXfer(16,true));
            }
        }

        [Fact]
        public void MemXfer_BeforeAcquire_FailsWithBummer() {
            using(var source=new RecordingBitmapDataSource()) {
                var ex=Assert.Throws<DataSourceException>(() => source.RaiseMemXfer(16));

                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.Bummer,ex.ConditionCode);
            }
        }

        [Fact]
        public void MemXfer_BufferSmallerThanOneRow_FailsWithBadValue() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(2,2),TwPixelType.RGB);

                var ex=Assert.Throws<DataSourceException>(() => source.RaiseMemXfer(7));

                Assert.Equal(TwRC.Failure,ex.ReturnCode);
                Assert.Equal(TwCC.BadValue,ex.ConditionCode);
            }
        }

        [Fact]
        public void MemXfer_Rgb24_DeliversRgbOrderTopDown() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(3,2),TwPixelType.RGB);

                var first=source.RaiseMemXfer(12);

                Assert.Equal(12U,first.BytesPerRow);
                Assert.Equal(3U,first.Columns);
                Assert.Equal(1U,first.Rows);
                Assert.Equal(0U,first.XOffset);
                Assert.Equal(0U,first.YOffset);
                Assert.Equal(TwCompression.None,first.Compression);
                Assert.False(first.IsXferDone);
                Assert.Equal(
                    new byte[] { 10,20,30,11,20,31,12,20,32,0,0,0 },
                    first.ImageData);

                var second=source.RaiseMemXfer(12);

                Assert.Equal(1U,second.Rows);
                Assert.Equal(1U,second.YOffset);
                Assert.True(second.IsXferDone);
                Assert.Equal(
                    new byte[] { 10,21,31,11,21,32,12,21,33,0,0,0 },
                    second.ImageData);
            }
        }

        [Fact]
        public void MemXfer_ChunksByWholeRowsAndIgnoresRemainder() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(3,4),TwPixelType.RGB);

                var xfer=source.RaiseMemXfer(12*2+5);

                Assert.Equal(2U,xfer.Rows);
                Assert.Equal(0U,xfer.YOffset);
                Assert.Equal(24,xfer.ImageData.Length);
                Assert.False(xfer.IsXferDone);

                var rest=source.RaiseMemXfer(1000);

                Assert.Equal(2U,rest.Rows);
                Assert.Equal(2U,rest.YOffset);
                Assert.Equal(24,rest.ImageData.Length);
                Assert.True(rest.IsXferDone);
            }
        }

        [Fact]
        public void MemXfer_AfterDone_ReturnsEmptyAndDone() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateRgb24(3,2),TwPixelType.RGB);

                source.RaiseMemXfer(1000);
                var xfer=source.RaiseMemXfer(1000);

                Assert.Equal(0U,xfer.Rows);
                Assert.Equal(2U,xfer.YOffset);
                Assert.Empty(xfer.ImageData);
                Assert.True(xfer.IsXferDone);
            }
        }

        [Fact]
        public void MemXfer_Gray8_TransfersRawGrayValues() {
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,TestImages.CreateGray8(2,2),TwPixelType.Gray);

                var xfer=source.RaiseMemXfer(8);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0,1,0,0,2,3,0,0 },xfer.ImageData);
                Assert.True(xfer.IsXferDone);
            }
        }

        [Fact]
        public void MemXfer_Rgb48_ReversesSamplesAndZeroPadsRows() {
            using(var bitmap=TestImages.CreateRgb48(
                1,
                1,
                new byte[] { 0x03,0x04,0x02,0x03,0x01,0x02 }))
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,bitmap,TwPixelType.RGB);

                var xfer=source.RaiseMemXfer(8);

                Assert.Equal(8U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0x01,0x02,0x02,0x03,0x03,0x04,0,0 },xfer.ImageData);
                Assert.True(xfer.IsXferDone);
            }
        }

        [Fact]
        public void MemXfer_1bppMsbFirst_KeepsPackedBits() {
            using(var bitmap=TestImages.CreateIndexed(
                PixelFormat.Format1bppIndexed,
                8,
                1,
                new[] { Color.Black,Color.White },
                new byte[] { 0x01 }))
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,bitmap,TwPixelType.Palette,1);

                var xfer=source.RaiseMemXfer(4);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0x01,0,0,0 },xfer.ImageData);
            }
        }

        [Fact]
        public void MemXfer_1bppLsbFirst_ReversesBitsButNotPadding() {
            using(var bitmap=TestImages.CreateIndexed(
                PixelFormat.Format1bppIndexed,
                8,
                1,
                new[] { Color.Black,Color.White },
                new byte[] { 0x01 }))
            using(var source=new RecordingBitmapDataSource()) {
                source.SetBitOrder(TwBO.LsbFirst);
                TestImages.Acquire(source,bitmap,TwPixelType.Palette,1);

                var xfer=source.RaiseMemXfer(4);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0x80,0,0,0 },xfer.ImageData);
            }
        }

        [Fact]
        public void MemXfer_Palette8LsbFirst_DoesNotReverseBits() {
            using(var bitmap=TestImages.CreateIndexed(
                PixelFormat.Format8bppIndexed,
                2,
                1,
                new[] { Color.Red,Color.Lime },
                new byte[] { 0x81,0x02 }))
            using(var source=new RecordingBitmapDataSource()) {
                source.SetBitOrder(TwBO.LsbFirst);
                TestImages.Acquire(source,bitmap,TwPixelType.Palette,8);

                var xfer=source.RaiseMemXfer(4);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0x81,0x02,0,0 },xfer.ImageData);
            }
        }

        [Fact]
        public void MemXfer_Palette4_TransfersPackedNibbles() {
            using(var bitmap=TestImages.CreateIndexed(
                PixelFormat.Format4bppIndexed,
                3,
                1,
                new[] { Color.Black,Color.White },
                new byte[] { 0x12,0x30 }))
            using(var source=new RecordingBitmapDataSource()) {
                TestImages.Acquire(source,bitmap,TwPixelType.Palette,4);

                var xfer=source.RaiseMemXfer(4);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0x12,0x30,0,0 },xfer.ImageData);
                Assert.True(xfer.IsXferDone);
            }
        }
    }
}
