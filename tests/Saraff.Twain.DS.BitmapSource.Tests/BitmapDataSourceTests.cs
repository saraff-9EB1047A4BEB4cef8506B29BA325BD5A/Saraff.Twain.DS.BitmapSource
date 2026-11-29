using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using Saraff.Twain.DS;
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

