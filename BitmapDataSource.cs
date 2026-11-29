using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.BitmapSource {

    /// <summary>
    /// Provide a Data Source that controls the bitmap image acquisition device and is written by the device developer to
    /// comply with TWAIN specifications. Traditional device drivers are now included with the
    /// Source software and do not need to be shipped by applications.
    /// </summary>
    /// <seealso cref="Saraff.Twain.DS.ImageDataSource" />
    [SupportedDataCodes(TwDAT.Palette8)]
    public abstract class BitmapDataSource:ImageDataSource {
        private static readonly IReadOnlyDictionary<TwFF, ImageFormat> _fileFormats=
            new Dictionary<TwFF, ImageFormat> {
                { TwFF.Bmp, ImageFormat.Bmp },
                { TwFF.Jfif, ImageFormat.Jpeg },
                { TwFF.Png, ImageFormat.Png },
                { TwFF.Tiff, ImageFormat.Tiff }
            };

        private Bitmap _currentImage;
        private BitmapReader _bitmapReader;
        private BitmapFormat _currentFormat;
        private Color[] _palette;
        private bool _reverseBits;

        /// <summary>
        /// Invoked to processing a TWAIN operations (Triplets).
        /// </summary>
        /// <param name="dg">The Data Group of the operation triplet.</param>
        /// <param name="dat">The Data Argument Type of the operation triplet.</param>
        /// <param name="msg">The Message of the operation triplet.</param>
        /// <param name="data">The data parameter is a pointer to the data that will be used according to the action specified by the operation triplet.</param>
        /// <returns>
        /// TWAIN Return Codes.
        /// </returns>
        /// <exception cref="DataSourceException">
        /// </exception>
        protected override TwRC OnProcessRequest(TwDG dg, TwDAT dat, TwMSG msg, IntPtr data) {
            if(dg==TwDG.Image && dat==TwDAT.Palette8) {
                return this._PaletteProcessRequest(msg, data);
            }
            return base.OnProcessRequest(dg, dat, msg, data);
        }

        /// <summary>
        /// Causes the transfer of an image’s data from the Source to the application, via the Native transfer
        /// mechanism, to begin. The resulting data is stored in main memory in a single block. The data is
        /// stored in the Operating Systems native image format. The size of the image that can be transferred
        /// is limited to the size of the memory block that can be allocated by the Source. If the image is too
        /// large to fit, the Source may resize or crop the image.
        /// </summary>
        /// <returns>
        /// A image to transfer.
        /// </returns>
        protected override Image OnImageNativeXfer() {
            var image=this._GetCurrentImage();
            if(image.PixelFormat==PixelFormat.Format48bppRgb) {
                return BitmapNormalizer.ToRgb24(image);
            }
            return image;
        }

        /// <summary>
        /// This operation is used to initiate the transfer of an image from the Source to the application via the
        /// Buffered Memory transfer mechanism.
        /// This operation supports the transfer of successive blocks of image data (in strips or,optionally,
        /// tiles) from the Source into one or more main memory transfer buffers. These buffers(for strips)
        /// are allocated and owned by the application. For tiled transfers, the source allocates the buffers.
        /// The application should repeatedly invoke this operation while TWRC_SUCCESS is returned by the Source.
        /// </summary>
        /// <param name="length">The length.</param>
        /// <param name="isMemFile">If set to <c>true</c> that transfer a MemFile.</param>
        /// <returns>
        /// Information about transmitting data.
        /// </returns>
        /// <exception cref="System.NotSupportedException"></exception>
        protected override ImageMemXfer OnImageMemXfer(long length, bool isMemFile) {
            if(isMemFile) {
                throw new NotSupportedException();
            }

            var reader=this._GetBitmapReader();
            if(length<reader.BytesPerRow) {
                throw new DataSourceException(
                    TwRC.Failure,
                    TwCC.BadValue,
                    "The memory transfer buffer is smaller than one row of the image.");
            }

            var offset=reader.RowsOffset;
            var rows=(int)Math.Min((long)int.MaxValue,length/reader.BytesPerRow);
            var data=reader.ReadRows(rows);
            var rowsAffected=reader.RowsAffected;

            return new ImageMemXfer {
                YOffset=(uint)offset,
                XOffset=0U,
                BytesPerRow=(uint)reader.BytesPerRow,
                Compression=TwCompression.None,
                ImageData=data,
                Columns=(uint)this._GetCurrentImage().Width,
                Rows=(uint)rowsAffected,
                IsXferDone=reader.IsDone
            };
        }

        /// <summary>
        /// This operation is used to initiate the transfer of an image from the Source to the application via the
        /// disk-file transfer mechanism. It causes the transfer to begin.
        /// </summary>
        protected override void OnImageFileXfer() {
            var format=this.XferEnvironment.FileXferFormat;
            if(!_fileFormats.TryGetValue(format,out var imageFormat)) {
                throw new DataSourceException(
                    TwRC.Failure,
                    TwCC.BadValue,
                    string.Format("File transfer format {0} is not supported.",format));
            }

            var image=this._GetCurrentImage();
            Bitmap converted=null;
            try {
                if(format==TwFF.Bmp && image.PixelFormat==PixelFormat.Format48bppRgb) {
                    converted=BitmapNormalizer.ToRgb24(image);
                    image=converted;
                }

                using(var stream=File.Open(this.XferEnvironment.FileXferName,FileMode.Create,FileAccess.Write,FileShare.None)) {
                    image.Save(stream,imageFormat);
                }
            } catch(Exception ex) when(ex is ArgumentException || ex is ExternalException) {
                throw new DataSourceException(TwRC.Failure,TwCC.Bummer,ex.Message);
            } finally {
                converted?.Dispose();
            }
        }

        /// <summary>
        /// Invoked to indicate that the Source has data that is ready to be transferred.
        /// </summary>
        protected override void OnXferReady() {
            this._Acquire(false);

            base.OnXferReady();
        }

        /// <summary>
        /// Invoked at the end of every transfer to signal that the application has received all the data it expected.
        /// </summary>
        protected override void OnEndXfer() {
            this._ResetTransfer();
            if(this.XferEnvironment.PendingXfersIndeterminate || this.XferEnvironment.PendingXfers>0) {
                this._Acquire(true);
            }

            base.OnEndXfer();
        }

        /// <summary>
        /// Invoked when the pending transfers discarded.
        /// </summary>
        protected override void OnResetXfer() {
            this._ResetTransfer();

            base.OnResetXfer();
        }

        /// <summary>
        /// Acquire bitmap image.
        /// </summary>
        /// <returns>The bitmap image.</returns>
        protected abstract Bitmap Acquire();

        /// <summary>
        /// Gets the palette that is reported before an image is acquired.
        /// </summary>
        /// <param name="bitsPerPixel">The palette bit depth: 1, 4 or 8.</param>
        /// <returns>The default palette.</returns>
        protected virtual Color[] GetDefaultPalette(int bitsPerPixel) {
            return TwPalette8.CreateDefaultColors(bitsPerPixel);
        }

        private Bitmap _GetCurrentImage() {
            if(this._currentImage==null) {
                throw new DataSourceException(TwRC.Failure,TwCC.Bummer,"The image has not been acquired.");
            }
            return this._currentImage;
        }

        private BitmapReader _GetBitmapReader() {
            if(this._bitmapReader==null) {
                var image=this._GetCurrentImage();
                this._bitmapReader=new BitmapReader(image,this._currentFormat,this._reverseBits);
            }
            return this._bitmapReader;
        }

        private bool _Acquire(bool allowEndOfXfers) {
            this._ResetTransfer();

            Bitmap source;
            try {
                source=this.Acquire();
            } catch(Exception ex) when(!(ex is DataSourceException)) {
                throw new DataSourceException(TwRC.Failure,TwCC.Bummer,ex.Message);
            }
            if(source==null) {
                if(allowEndOfXfers && this.XferEnvironment.PendingXfersIndeterminate) {
                    this.EndOfXfers();
                    return false;
                }
                if(allowEndOfXfers && this.XferEnvironment.PendingXfers==0) {
                    return false;
                }
                throw new DataSourceException(TwRC.Failure,TwCC.Bummer,"Acquire() returned null.");
            }

            Bitmap image=null;
            var sourceDisposed=false;
            try {
                var requestedPixelType=this._GetRequestedPixelType();
                var requestedBitDepth=this._GetRequestedBitDepth();
                image=BitmapNormalizer.Prepare(source,requestedPixelType,requestedBitDepth);
                if(!ReferenceEquals(image,source)) {
                    source.Dispose();
                    sourceDisposed=true;
                }

                var format=BitmapFormat.FromBitmap(image,requestedPixelType);
                this._currentImage=image;
                this._currentFormat=format;
                this._palette=CopyPalette(image,format);
                this._reverseBits=format.BitsPerPixel==1 && this._GetRequestedBitOrder()==TwBO.LsbFirst;
                this.XferEnvironment.ImageInfo=this._CreateImageInfo(image,format);
                this._UpdateMemXferBufferSize(image,format);
            } catch(Exception ex) {
                if(image!=null && !ReferenceEquals(image,source)) {
                    image.Dispose();
                }
                if(!sourceDisposed) {
                    source.Dispose();
                }
                this._currentImage=null;
                this._currentFormat=null;
                if(ex is DataSourceException) {
                    throw;
                }
                throw new DataSourceException(TwRC.Failure,TwCC.Bummer,ex.Message);
            }

            return true;
        }

        private ImageInfo _CreateImageInfo(Bitmap image, BitmapFormat format) {
            return new ImageInfo {
                BitsPerPixel=format.BitsPerPixel,
                BitsPerSample=(short[])format.BitsPerSample.Clone(),
                Compression=TwCompression.None,
                ImageLength=image.Height,
                ImageWidth=image.Width,
                PixelType=format.PixelType,
                Planar=false,
                XResolution=NormalizeResolution(image.HorizontalResolution),
                YResolution=NormalizeResolution(image.VerticalResolution)
            };
        }

        private void _UpdateMemXferBufferSize(Bitmap image, BitmapFormat format) {
            var rowBytes=(long)format.GetRowBytes(image.Width);
            var required=rowBytes*2;
            if(required>uint.MaxValue) {
                throw new DataSourceException(
                    TwRC.Failure,
                    TwCC.LowMemory,
                    "The image row is too large for the memory transfer mechanism.");
            }
            if(this.XferEnvironment.MemXferBufferSize<required) {
                this.XferEnvironment.MemXferBufferSize=(uint)required;
            }
        }

        private TwPixelType _GetRequestedPixelType() {
            try {
                return (TwPixelType)this[TwCap.IPixelType].Value;
            } catch {
                return TwPixelType.RGB;
            }
        }

        private int _GetRequestedBitDepth() {
            try {
                return (ushort)this[TwCap.BitDepth].Value;
            } catch {
                return 0;
            }
        }

        private TwBO _GetRequestedBitOrder() {
            try {
                return (TwBO)this[TwCap.BitOrder].Value;
            } catch {
                return TwBO.MsbFirst;
            }
        }

        private int _GetPaletteDepth() {
            var bitsPerPixel=this._GetRequestedBitDepth();
            if(bitsPerPixel==1 || bitsPerPixel==4 || bitsPerPixel==8) {
                return bitsPerPixel;
            }
            if(this._currentFormat!=null && this._currentFormat.PixelType==TwPixelType.Palette) {
                return this._currentFormat.BitsPerPixel;
            }
            return 8;
        }

        private Color[] _GetPalette(bool current) {
            if(current && this._palette!=null) {
                return this._palette;
            }

            var bitsPerPixel=this._GetPaletteDepth();
            var count=1<<bitsPerPixel;
            var palette=this.GetDefaultPalette(bitsPerPixel);
            if(palette!=null && palette.Length==count) {
                return palette;
            }

            var result=new Color[count];
            if(palette!=null) {
                Array.Copy(palette,result,Math.Min(palette.Length,count));
            }
            return result;
        }

        private TwRC _PaletteProcessRequest(TwMSG msg, IntPtr data) {
            switch(msg) {
                case TwMSG.Get:
                    Marshal.StructureToPtr(
                        TwPalette8.FromColors(this._GetPalette(true)),
                        data,
                        false);
                    return TwRC.Success;
                case TwMSG.GetDefault:
                    Marshal.StructureToPtr(
                        TwPalette8.FromColors(this._GetPalette(false)),
                        data,
                        false);
                    return TwRC.Success;
            }
            throw new DataSourceException(TwRC.Failure,TwCC.BadProtocol);
        }

        private void _ResetTransfer() {
            if(this._bitmapReader!=null) {
                this._bitmapReader.Dispose();
                this._bitmapReader=null;
            }
            this._currentFormat=null;
            this._reverseBits=false;
            if(this._currentImage!=null) {
                this._currentImage.Dispose();
                this._currentImage=null;
            }
        }

        private static Color[] CopyPalette(Bitmap image, BitmapFormat format) {
            if(format.PixelType!=TwPixelType.Palette) {
                return null;
            }
            var entries=image.Palette.Entries;
            var result=new Color[Math.Min(1<<format.BitsPerPixel,TwPalette8.MaxColors)];
            Array.Copy(entries,result,Math.Min(entries.Length,result.Length));
            return result;
        }

        private static float NormalizeResolution(float value) {
            return value>0?value:96f;
        }
    }
}
