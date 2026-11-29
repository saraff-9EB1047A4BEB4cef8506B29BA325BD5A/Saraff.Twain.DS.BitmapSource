using System;
using System.Collections.Generic;
using System.Drawing;
using Saraff.Twain.DS;
using Saraff.Twain.DS.Capabilities;
using Saraff.Twain.DS.IoC;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    [PixelType(TwPixelType.RGB,TwPixelType.Gray,TwPixelType.Palette)]
    internal sealed class RecordingBitmapDataSource:BitmapDataSource,IDisposable {
        private readonly Queue<Bitmap> _images=new Queue<Bitmap>();
        private Func<Bitmap> _acquire;

        public RecordingBitmapDataSource() {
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

        public uint MemXferBufferSize {
            get {
                return this.XferEnvironment.MemXferBufferSize;
            }
            set {
                this.XferEnvironment.MemXferBufferSize=value;
            }
        }

        public void Enqueue(Bitmap image) {
            this._images.Enqueue(image);
        }

        public void SetAcquire(Func<Bitmap> acquire) {
            this._acquire=acquire;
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

        public void SetFileXfer(TwFF format, string fileName) {
            this.XferEnvironment.FileXferFormat=format;
            this.XferEnvironment.FileXferName=fileName;
        }

        public TwRC RaiseProcessRequest(TwDG dg, TwDAT dat, TwMSG msg, IntPtr data) {
            return base.OnProcessRequest(dg,dat,msg,data);
        }

        public Image RaiseNativeXfer() {
            return base.OnImageNativeXfer();
        }

        public ImageMemXfer RaiseMemXfer(long length, bool isMemFile=false) {
            return base.OnImageMemXfer(length,isMemFile);
        }

        public void RaiseFileXfer() {
            base.OnImageFileXfer();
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
            if(this._acquire!=null) {
                return this._acquire();
            }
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
