using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.BitmapSource {

    internal sealed class BitmapReader:IDisposable {
        private static readonly byte[] _reverseBitsTable=CreateReverseBitsTable();

        private readonly Bitmap _bitmap;
        private readonly BitmapData _bitmapData;
        private readonly BitmapFormat _format;
        private readonly int _rowBytes;
        private readonly int _packedRowBytes;
        private readonly bool _reverseBits;
        private bool _disposed;

        public BitmapReader(Bitmap bitmap, BitmapFormat format, bool reverseBits=false) {
            if(bitmap==null) {
                throw new ArgumentNullException(nameof(bitmap));
            }
            if(format==null) {
                throw new ArgumentNullException(nameof(format));
            }

            this._bitmap=bitmap;
            this._format=format;
            this._packedRowBytes=format.GetPackedRowBytes(bitmap.Width);
            this._rowBytes=format.GetRowBytes(bitmap.Width);
            this._reverseBits=reverseBits;
            this._bitmapData=bitmap.LockBits(
                new Rectangle(0,0,bitmap.Width,bitmap.Height),
                ImageLockMode.ReadOnly,
                bitmap.PixelFormat);

            if(Math.Abs(this._bitmapData.Stride)<this._packedRowBytes) {
                bitmap.UnlockBits(this._bitmapData);
                this._bitmapData=null;
                throw new InvalidOperationException("The bitmap stride is smaller than a row of transferred data.");
            }
        }

        public int BytesPerRow {
            get {
                return this._rowBytes;
            }
        }

        public int RowsAffected {
            get;
            private set;
        }

        public int RowsOffset {
            get;
            private set;
        }

        public bool IsDone {
            get {
                return this.RowsOffset>=this._bitmap.Height;
            }
        }

        public byte[] ReadRows(int count) {
            if(count<=0 || this.IsDone) {
                this.RowsAffected=0;
                return Array.Empty<byte>();
            }

            count=Math.Min(count,this._bitmap.Height-this.RowsOffset);
            var result=new byte[checked(count*this._rowBytes)];

            for(var row=0; row<count; row++) {
                var offset=row*this._rowBytes;
                Marshal.Copy(this._RowAddress(this.RowsOffset+row),result,offset,this._packedRowBytes);
                if(this._format.ReverseChannels) {
                    ReverseChannels(result,offset,this._bitmap.Width);
                }
                if(this._reverseBits) {
                    ReverseBits(result,offset,this._packedRowBytes);
                }
            }

            this.RowsOffset+=count;
            this.RowsAffected=count;
            return result;
        }

        public void Dispose() {
            if(this._disposed) {
                return;
            }
            if(this._bitmapData!=null) {
                this._bitmap.UnlockBits(this._bitmapData);
            }
            this._disposed=true;
        }

        private void ReverseChannels(byte[] buffer, int offset, int width) {
            var bytesPerPixel=this._format.BytesPerPixel;
            var sampleSize=this._format.SampleSize;

            for(var x=0; x<width; x++) {
                var pixel=offset+x*bytesPerPixel;
                for(int left=0, right=bytesPerPixel-sampleSize; left<right; left+=sampleSize, right-=sampleSize) {
                    for(var i=0; i<sampleSize; i++) {
                        var temp=buffer[pixel+left+i];
                        buffer[pixel+left+i]=buffer[pixel+right+i];
                        buffer[pixel+right+i]=temp;
                    }
                }
            }
        }

        private static void ReverseBits(byte[] buffer, int offset, int count) {
            for(var i=0; i<count; i++) {
                buffer[offset+i]=_reverseBitsTable[buffer[offset+i]];
            }
        }

        private static byte[] CreateReverseBitsTable() {
            var result=new byte[256];
            for(var value=0; value<256; value++) {
                var reversed=0;
                for(var bit=0; bit<8; bit++) {
                    if((value&(1<<bit))!=0) {
                        reversed|=1<<(7-bit);
                    }
                }
                result[value]=(byte)reversed;
            }
            return result;
        }

        private IntPtr _RowAddress(int row) {
            var stride=this._bitmapData.Stride;
            var offset=stride>=0
                ?row*stride
                :(this._bitmap.Height-1-row)*Math.Abs(stride);
            return IntPtr.Add(this._bitmapData.Scan0,offset);
        }
    }
}
