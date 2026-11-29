using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Saraff.Twain.DS;
using Saraff.Twain.DS.Capabilities;
using Saraff.Twain.DS.IoC;
using Xunit;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    public sealed class BitmapDataSourceTests {

        [Fact]
        public void OnEndXfer_IndeterminateWithoutImage_EndsSeries() {
            using(var source=new TestDataSource()) {
                source.Configure(indeterminate:true,pending:0);

                source.RaiseEndXfer();

                Assert.False(source.PendingIndeterminate);
                Assert.Equal(0,source.PendingCount);
                Assert.Null(source.ImageInfo);
                Assert.Equal(1,source.AcquireCount);
            }
        }

        [Fact]
        public void OnEndXfer_IndeterminateWithImage_AcquiresNextImage() {
            using(var source=new TestDataSource()) {
                source.Enqueue(new Bitmap(1,1,PixelFormat.Format24bppRgb));
                source.Configure(indeterminate:true,pending:0);

                source.RaiseEndXfer();

                Assert.True(source.PendingIndeterminate);
                Assert.Equal(0,source.PendingCount);
                Assert.NotNull(source.ImageInfo);
                Assert.Equal(1,source.AcquireCount);
            }
        }

        [Fact]
        public void OnEndXfer_FiniteWithImage_AcquiresNextImage() {
            using(var source=new TestDataSource()) {
                source.Enqueue(new Bitmap(1,1,PixelFormat.Format24bppRgb));
                source.Configure(indeterminate:false,pending:1);

                source.RaiseEndXfer();

                Assert.False(source.PendingIndeterminate);
                Assert.Equal(1,source.PendingCount);
                Assert.NotNull(source.ImageInfo);
                Assert.Equal(1,source.AcquireCount);
            }
        }

        [Fact]
        public void OnEndXfer_FiniteWithoutImage_Throws() {
            using(var source=new TestDataSource()) {
                source.Configure(indeterminate:false,pending:1);

                Assert.Throws<DataSourceException>(() => source.RaiseEndXfer());
            }
        }

        [Fact]
        public void OnXferReady_WithoutImage_Throws() {
            using(var source=new TestDataSource()) {
                Assert.Throws<DataSourceException>(() => source.RaiseXferReady());
            }
        }

        [Fact]
        public void Palette8_HasTwainLayout() {
            Assert.Equal(1028,Marshal.SizeOf(typeof(TwPalette8)));
        }

        [Fact]
        public void SupportedDataCodes_ContainsPalette8() {
            using(var source=new TestDataSource()) {
                Assert.Contains(TwDAT.Palette8,source.SupportedDataCodes);
            }
        }

        [Fact]
        public void PaletteGet_WithoutImage_ReturnsDefaultGrayscale() {
            using(var source=new TestDataSource()) {
                var palette=ReadPalette(source,TwMSG.Get);

                Assert.Equal((ushort)256,palette.NumColors);
                Assert.Equal(TwPA.RGB,palette.PaletteType);
                Assert.Equal(0,palette.Colors[0].Channel1);
                Assert.Equal(255,palette.Colors[255].Channel1);
                Assert.Equal(255,palette.Colors[255].Channel2);
                Assert.Equal(255,palette.Colors[255].Channel3);
            }
        }

        [Fact]
        public void PaletteGetDefault_ReturnsDefaultGrayscale() {
            using(var source=new TestDataSource())
            using(var bitmap=CreateIndexedBitmap()) {
                Acquire(source,bitmap,TwPixelType.Palette);

                var palette=ReadPalette(source,TwMSG.GetDefault);

                Assert.Equal(0,palette.Colors[0].Channel1);
                Assert.Equal(255,palette.Colors[255].Channel1);
            }
        }

        [Fact]
        public void PaletteGet_AfterAcquire_ReturnsImagePalette() {
            using(var source=new TestDataSource())
            using(var bitmap=CreateIndexedBitmap()) {
                Acquire(source,bitmap,TwPixelType.Palette);

                var palette=ReadPalette(source,TwMSG.Get);

                Assert.Equal((ushort)256,palette.NumColors);
                Assert.Equal(TwPA.RGB,palette.PaletteType);
                Assert.Equal(0,palette.Colors[0].Index);
                Assert.Equal(255,palette.Colors[0].Channel1);
                Assert.Equal(0,palette.Colors[0].Channel2);
                Assert.Equal(0,palette.Colors[0].Channel3);
                Assert.Equal(1,palette.Colors[1].Index);
                Assert.Equal(0,palette.Colors[1].Channel1);
                Assert.Equal(255,palette.Colors[1].Channel2);
                Assert.Equal(0,palette.Colors[1].Channel3);
            }
        }

        [Fact]
        public void PaletteGet_AfterEndXfer_KeepsLastPalette() {
            using(var source=new TestDataSource())
            using(var bitmap=CreateIndexedBitmap()) {
                Acquire(source,bitmap,TwPixelType.Palette);
                source.Configure(indeterminate:false,pending:0);
                source.RaiseEndXfer();

                var palette=ReadPalette(source,TwMSG.Get);

                Assert.Equal(255,palette.Colors[0].Channel1);
                Assert.Equal(0,palette.Colors[0].Channel2);
            }
        }

        [Fact]
        public void PaletteSet_IsNotSupported() {
            using(var source=new TestDataSource()) {
                var data=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(TwPalette8)));
                try {
                    var ex=Assert.Throws<DataSourceException>(
                        () => source.RaiseProcessRequest(TwDG.Image,TwDAT.Palette8,TwMSG.Set,data));

                    Assert.Equal(TwRC.Failure,ex.ReturnCode);
                    Assert.Equal(TwCC.BadProtocol,ex.ConditionCode);
                } finally {
                    Marshal.FreeHGlobal(data);
                }
            }
        }

        [Fact]
        public void PaletteReset_IsNotSupported() {
            using(var source=new TestDataSource()) {
                var data=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(TwPalette8)));
                try {
                    var ex=Assert.Throws<DataSourceException>(
                        () => source.RaiseProcessRequest(TwDG.Image,TwDAT.Palette8,TwMSG.Reset,data));

                    Assert.Equal(TwRC.Failure,ex.ReturnCode);
                    Assert.Equal(TwCC.BadProtocol,ex.ConditionCode);
                } finally {
                    Marshal.FreeHGlobal(data);
                }
            }
        }

        [Fact]
        public void ImageInfo_ForPaletteRequest_DescribesPaletteImage() {
            using(var source=new TestDataSource())
            using(var bitmap=CreateIndexedBitmap()) {
                Acquire(source,bitmap,TwPixelType.Palette);

                var info=source.ImageInfo;

                Assert.Equal(TwPixelType.Palette,info.PixelType);
                Assert.Equal(8,info.BitsPerPixel);
                Assert.Equal(new short[] { 8 },info.BitsPerSample);
            }
        }

        [Fact]
        public void MemXfer_ForPaletteRequest_TransfersIndices() {
            using(var bitmap=CreateIndexedBitmap())
            using(var source=new TestDataSource()) {
                Acquire(source,bitmap,TwPixelType.Palette);

                var xfer=source.RaiseMemXfer(8);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0,1,0,0,2,3,0,0 },xfer.ImageData);
                Assert.True(xfer.IsXferDone);
            }
        }

        [Fact]
        public void PaletteGet_1bpp_ReturnsTwoColors() {
            using(var bitmap=CreateIndexedBitmap(
                PixelFormat.Format1bppIndexed,
                8,
                1,
                new[] { Color.Red,Color.Lime },
                new byte[] { 0xA0 }))
            using(var source=new TestDataSource()) {
                Acquire(source,bitmap,TwPixelType.Palette,1);

                var palette=ReadPalette(source,TwMSG.Get);

                Assert.Equal((ushort)2,palette.NumColors);
                Assert.Equal(TwPA.RGB,palette.PaletteType);
                Assert.Equal(0,palette.Colors[0].Index);
                Assert.Equal(255,palette.Colors[0].Channel1);
                Assert.Equal(0,palette.Colors[0].Channel2);
                Assert.Equal(0,palette.Colors[0].Channel3);
                Assert.Equal(1,palette.Colors[1].Index);
                Assert.Equal(0,palette.Colors[1].Channel1);
                Assert.Equal(255,palette.Colors[1].Channel2);
                Assert.Equal(0,palette.Colors[1].Channel3);
                Assert.Equal(1,source.ImageInfo.BitsPerPixel);
                Assert.Equal(new short[] { 1 },source.ImageInfo.BitsPerSample);
            }
        }

        [Fact]
        public void PaletteGet_4bpp_ReturnsSixteenColors() {
            var colors=new Color[16];
            for(var i=0; i<colors.Length; i++) {
                colors[i]=Color.FromArgb(i*17,i*17,i*17);
            }
            using(var bitmap=CreateIndexedBitmap(
                PixelFormat.Format4bppIndexed,
                3,
                1,
                colors,
                new byte[] { 0x12,0x30 }))
            using(var source=new TestDataSource()) {
                Acquire(source,bitmap,TwPixelType.Palette,4);

                var palette=ReadPalette(source,TwMSG.Get);

                Assert.Equal((ushort)16,palette.NumColors);
                Assert.Equal(17,palette.Colors[1].Channel1);
                Assert.Equal(34,palette.Colors[2].Channel1);
                Assert.Equal(4,source.ImageInfo.BitsPerPixel);
                Assert.Equal(new short[] { 4 },source.ImageInfo.BitsPerSample);
            }
        }

        [Fact]
        public void PaletteGetDefault_1bpp_ReturnsBlackAndWhite() {
            using(var source=new TestDataSource()) {
                source.SetBitDepth(1,1,4,8);

                var palette=ReadPalette(source,TwMSG.GetDefault);

                Assert.Equal((ushort)2,palette.NumColors);
                Assert.Equal(0,palette.Colors[0].Channel1);
                Assert.Equal(255,palette.Colors[1].Channel1);
                Assert.Equal(255,palette.Colors[1].Channel2);
                Assert.Equal(255,palette.Colors[1].Channel3);
            }
        }

        [Fact]
        public void PaletteGetDefault_4bpp_ReturnsSixteenGrayscale() {
            using(var source=new TestDataSource()) {
                source.SetBitDepth(4,1,4,8);

                var palette=ReadPalette(source,TwMSG.GetDefault);

                Assert.Equal((ushort)16,palette.NumColors);
                Assert.Equal(0,palette.Colors[0].Channel1);
                Assert.Equal(255,palette.Colors[15].Channel1);
            }
        }

        [Fact]
        public void MemXfer_1bpp_TransfersPackedRows() {
            using(var bitmap=CreateIndexedBitmap(
                PixelFormat.Format1bppIndexed,
                10,
                2,
                new[] { Color.Black,Color.White },
                new byte[] { 0xA5,0x80 },
                new byte[] { 0x3C,0xC0 }))
            using(var source=new TestDataSource()) {
                Acquire(source,bitmap,TwPixelType.Palette,1);

                var xfer=source.RaiseMemXfer(8);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0xA5,0x80,0,0,0x3C,0xC0,0,0 },xfer.ImageData);
                Assert.True(xfer.IsXferDone);
            }
        }

        [Fact]
        public void MemXfer_1bppLsbFirst_ReversesBits() {
            using(var bitmap=CreateIndexedBitmap(
                PixelFormat.Format1bppIndexed,
                8,
                1,
                new[] { Color.Black,Color.White },
                new byte[] { 0xA0 }))
            using(var source=new TestDataSource()) {
                source.SetBitOrder(TwBO.LsbFirst);
                Acquire(source,bitmap,TwPixelType.Palette,1);

                var xfer=source.RaiseMemXfer(4);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0x05,0,0,0 },xfer.ImageData);
            }
        }

        [Fact]
        public void MemXfer_4bpp_TransfersPackedNibbles() {
            using(var bitmap=CreateIndexedBitmap(
                PixelFormat.Format4bppIndexed,
                3,
                1,
                new[] { Color.Black,Color.White },
                new byte[] { 0x12,0x30 }))
            using(var source=new TestDataSource()) {
                Acquire(source,bitmap,TwPixelType.Palette,4);

                var xfer=source.RaiseMemXfer(4);

                Assert.Equal(4U,xfer.BytesPerRow);
                Assert.Equal(new byte[] { 0x12,0x30,0,0 },xfer.ImageData);
                Assert.True(xfer.IsXferDone);
            }
        }

        private static TwPalette8 ReadPalette(TestDataSource source, TwMSG msg) {
            var data=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(TwPalette8)));
            try {
                var rc=source.RaiseProcessRequest(TwDG.Image,TwDAT.Palette8,msg,data);
                Assert.Equal(TwRC.Success,rc);
                return (TwPalette8)Marshal.PtrToStructure(data,typeof(TwPalette8));
            } finally {
                Marshal.FreeHGlobal(data);
            }
        }

        private static Bitmap CreateIndexedBitmap() {
            var bitmap=new Bitmap(2,2,PixelFormat.Format8bppIndexed);
            var palette=bitmap.Palette;
            palette.Entries[0]=Color.Red;
            palette.Entries[1]=Color.Lime;
            bitmap.Palette=palette;

            var data=bitmap.LockBits(
                new Rectangle(0,0,2,2),
                ImageLockMode.WriteOnly,
                PixelFormat.Format8bppIndexed);
            try {
                for(var y=0; y<2; y++) {
                    Marshal.WriteByte(data.Scan0,y*data.Stride,(byte)(y*2));
                    Marshal.WriteByte(data.Scan0,y*data.Stride+1,(byte)(y*2+1));
                }
            } finally {
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }

        private static Bitmap CreateIndexedBitmap(
            PixelFormat format,
            int width,
            int height,
            Color[] colors,
            params byte[][] rows) {

            var bitmap=new Bitmap(width,height,format);
            var palette=bitmap.Palette;
            for(var i=0; i<colors.Length && i<palette.Entries.Length; i++) {
                palette.Entries[i]=colors[i];
            }
            bitmap.Palette=palette;

            var data=bitmap.LockBits(
                new Rectangle(0,0,width,height),
                ImageLockMode.WriteOnly,
                format);
            try {
                for(var y=0; y<height; y++) {
                    Marshal.Copy(rows[y],0,IntPtr.Add(data.Scan0,y*data.Stride),rows[y].Length);
                }
            } finally {
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }

        private static void Acquire(TestDataSource source, Bitmap bitmap, TwPixelType pixelType, ushort? bitDepth=null) {
            source.SetPixelType(pixelType);
            if(bitDepth.HasValue) {
                source.SetBitDepth(bitDepth.Value,1,4,8);
            }
            source.Enqueue(bitmap);
            source.Configure(indeterminate:false,pending:1);
            source.RaiseEndXfer();
        }

        [PixelType(TwPixelType.RGB,TwPixelType.Gray,TwPixelType.Palette)]
        private sealed class TestDataSource:BitmapDataSource,IDisposable {
            private readonly Queue<Bitmap> _images=new Queue<Bitmap>();

            public TestDataSource() {
                this.Factory=new TestFactory(this);
            }

            public int AcquireCount {
                get;
                private set;
            }

            public bool PendingIndeterminate {
                get {
                    return this.XferEnvironment.PendingXfersIndeterminate;
                }
            }

            public ushort PendingCount {
                get {
                    return this.XferEnvironment.PendingXfers;
                }
            }

            public ImageInfo ImageInfo {
                get {
                    return this.XferEnvironment.ImageInfo;
                }
            }

            public void Enqueue(Bitmap image) {
                this._images.Enqueue(image);
            }

            public void Configure(bool indeterminate, ushort pending) {
                this.XferEnvironment.PendingXfersIndeterminate=indeterminate;
                this.XferEnvironment.PendingXfers=pending;
            }

            public void SetPixelType(TwPixelType pixelType) {
                this[TwCap.IPixelType].Value=pixelType;
            }

            public void SetBitDepth(ushort current, params ushort[] available) {
                this[TwCap.BitDepth].Value=available;
                this[TwCap.BitDepth].Value=current;
            }

            public void SetBitOrder(TwBO value) {
                this[TwCap.BitOrder].Value=new TwBO[] { TwBO.MsbFirst,TwBO.LsbFirst };
                this[TwCap.BitOrder].Value=value;
            }

            public TwRC RaiseProcessRequest(TwDG dg, TwDAT dat, TwMSG msg, IntPtr data) {
                return base.OnProcessRequest(dg,dat,msg,data);
            }

            public ImageMemXfer RaiseMemXfer(long length) {
                return base.OnImageMemXfer(length,false);
            }

            public void RaiseEndXfer() {
                base.OnEndXfer();
            }

            public void RaiseXferReady() {
                base.OnXferReady();
            }

            public void Reset() {
                base.OnResetXfer();
            }

            protected override Bitmap Acquire() {
                this.AcquireCount++;
                return this._images.Count>0?this._images.Dequeue():null;
            }

            void IDisposable.Dispose() {
                while(this._images.Count>0) {
                    this._images.Dequeue().Dispose();
                }
                this.Reset();
            }

            private sealed class TestFactory:IInstanceFactory {
                private readonly DataSource _source;

                public TestFactory(DataSource source) {
                    this._source=source;
                }

                public object CreateInstance(Type type, params CtorCallback[] args) {
                    var instance=Activator.CreateInstance(type);
                    if(instance is DataSourceCapability capability) {
                        capability.DataSource=this._source;
                    }
                    return instance;
                }

                public T CreateInstance<T>(params CtorCallback[] args) where T:class {
                    return (T)this.CreateInstance(typeof(T),args);
                }
            }
        }
    }
}

