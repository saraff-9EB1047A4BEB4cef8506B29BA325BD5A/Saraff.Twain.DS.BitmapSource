using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.BitmapSource {

    internal static class BitmapNormalizer {

        public static Bitmap Prepare(Bitmap source, TwPixelType requestedPixelType) {
            return Prepare(source,requestedPixelType,0);
        }

        public static Bitmap Prepare(Bitmap source, TwPixelType requestedPixelType, int requestedBitDepth) {
            if(source==null) {
                throw new ArgumentNullException(nameof(source));
            }

            if(requestedPixelType==TwPixelType.Palette) {
                return ToIndexed(source,GetPaletteDepth(source,requestedBitDepth));
            }

            if(requestedPixelType==TwPixelType.Gray) {
                if(source.PixelFormat==PixelFormat.Format8bppIndexed && IsIdentityGrayscale(source)) {
                    return source;
                }
                return ToGrayscale8(source);
            }

            switch(source.PixelFormat) {
                case PixelFormat.Format24bppRgb:
                case PixelFormat.Format48bppRgb:
                    return source;
            }

            return ToRgb24(source);
        }

        public static bool IsIdentityGrayscale(Bitmap bitmap) {
            if(bitmap==null || bitmap.PixelFormat!=PixelFormat.Format8bppIndexed) {
                return false;
            }

            var entries=bitmap.Palette.Entries;
            if(entries.Length<256) {
                return false;
            }

            for(var i=0; i<256; i++) {
                var color=entries[i];
                if(color.R!=i || color.G!=i || color.B!=i) {
                    return false;
                }
            }

            return true;
        }

        public static Bitmap ToRgb24(Bitmap source) {
            if(source==null) {
                throw new ArgumentNullException(nameof(source));
            }

            if(source.PixelFormat==PixelFormat.Format16bppGrayScale) {
                return FromGray16(source);
            }

            var result=CreateBitmap(source,PixelFormat.Format24bppRgb);
            try {
                using(var graphics=Graphics.FromImage(result)) {
                    graphics.Clear(Color.White);
                    graphics.DrawImage(source,new Rectangle(0,0,source.Width,source.Height));
                }
                return result;
            } catch {
                result.Dispose();
                throw;
            }
        }

        public static Bitmap ToIndexed(Bitmap source, int bitsPerPixel) {
            if(source==null) {
                throw new ArgumentNullException(nameof(source));
            }

            var pixelFormat=GetIndexedFormat(bitsPerPixel);
            if(source.PixelFormat==pixelFormat) {
                return source;
            }

            var rgb=source.PixelFormat==PixelFormat.Format24bppRgb?source:ToRgb24(source);
            try {
                var result=rgb.Clone(
                    new Rectangle(0,0,rgb.Width,rgb.Height),
                    pixelFormat);
                if(source.HorizontalResolution>0 && source.VerticalResolution>0) {
                    result.SetResolution(source.HorizontalResolution,source.VerticalResolution);
                }
                return result;
            } finally {
                if(!ReferenceEquals(rgb,source)) {
                    rgb.Dispose();
                }
            }
        }

        public static Bitmap ToGrayscale8(Bitmap source) {
            if(source==null) {
                throw new ArgumentNullException(nameof(source));
            }

            var rgb=source.PixelFormat==PixelFormat.Format24bppRgb?source:ToRgb24(source);
            try {
                var result=CreateBitmap(source,PixelFormat.Format8bppIndexed);
                try {
                    var palette=result.Palette;
                    for(var i=0; i<256; i++) {
                        palette.Entries[i]=Color.FromArgb(i,i,i);
                    }
                    result.Palette=palette;

                    var rectangle=new Rectangle(0,0,result.Width,result.Height);
                    var sourceData=rgb.LockBits(rectangle,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                    try {
                        var targetData=result.LockBits(rectangle,ImageLockMode.WriteOnly,PixelFormat.Format8bppIndexed);
                        try {
                            var sourceRow=new byte[Math.Abs(sourceData.Stride)];
                            var targetRow=new byte[Math.Abs(targetData.Stride)];

                            for(var y=0; y<result.Height; y++) {
                                Marshal.Copy(RowAddress(sourceData,y,result.Height),sourceRow,0,sourceRow.Length);
                                for(var x=0; x<result.Width; x++) {
                                    var offset=x*3;
                                    var blue=sourceRow[offset];
                                    var green=sourceRow[offset+1];
                                    var red=sourceRow[offset+2];
                                    targetRow[x]=(byte)((red*299+green*587+blue*114)/1000);
                                }
                                Marshal.Copy(targetRow,0,RowAddress(targetData,y,result.Height),targetRow.Length);
                            }
                        } finally {
                            result.UnlockBits(targetData);
                        }
                    } finally {
                        rgb.UnlockBits(sourceData);
                    }

                    return result;
                } catch {
                    result.Dispose();
                    throw;
                }
            } finally {
                if(!ReferenceEquals(rgb,source)) {
                    rgb.Dispose();
                }
            }
        }

        private static Bitmap FromGray16(Bitmap source) {
            var result=CreateBitmap(source,PixelFormat.Format24bppRgb);
            try {
                var rectangle=new Rectangle(0,0,source.Width,source.Height);
                var sourceData=source.LockBits(rectangle,ImageLockMode.ReadOnly,PixelFormat.Format16bppGrayScale);
                try {
                    var targetData=result.LockBits(rectangle,ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);
                    try {
                        var sourceRow=new byte[Math.Abs(sourceData.Stride)];
                        var targetRow=new byte[Math.Abs(targetData.Stride)];

                        for(var y=0; y<source.Height; y++) {
                            Marshal.Copy(RowAddress(sourceData,y,source.Height),sourceRow,0,sourceRow.Length);
                            for(var x=0; x<source.Width; x++) {
                                var gray=(byte)(sourceRow[x*2+1]);
                                var offset=x*3;
                                targetRow[offset]=gray;
                                targetRow[offset+1]=gray;
                                targetRow[offset+2]=gray;
                            }
                            Marshal.Copy(targetRow,0,RowAddress(targetData,y,result.Height),targetRow.Length);
                        }
                    } finally {
                        result.UnlockBits(targetData);
                    }
                } finally {
                    source.UnlockBits(sourceData);
                }

                return result;
            } catch {
                result.Dispose();
                throw;
            }
        }

        private static int GetPaletteDepth(Bitmap source, int requestedBitDepth) {
            if(requestedBitDepth==1 || requestedBitDepth==4 || requestedBitDepth==8) {
                return requestedBitDepth;
            }

            switch(source.PixelFormat) {
                case PixelFormat.Format1bppIndexed:
                    return 1;
                case PixelFormat.Format4bppIndexed:
                    return 4;
                case PixelFormat.Format8bppIndexed:
                    return 8;
            }

            return 8;
        }

        private static PixelFormat GetIndexedFormat(int bitsPerPixel) {
            switch(bitsPerPixel) {
                case 1:
                    return PixelFormat.Format1bppIndexed;
                case 4:
                    return PixelFormat.Format4bppIndexed;
                default:
                    return PixelFormat.Format8bppIndexed;
            }
        }

        private static Bitmap CreateBitmap(Bitmap source, PixelFormat format) {
            var result=new Bitmap(source.Width,source.Height,format);
            if(source.HorizontalResolution>0 && source.VerticalResolution>0) {
                result.SetResolution(source.HorizontalResolution,source.VerticalResolution);
            }
            return result;
        }

        private static IntPtr RowAddress(BitmapData data, int row, int height) {
            var stride=data.Stride;
            var offset=stride>=0
                ?row*stride
                :(height-1-row)*Math.Abs(stride);
            return IntPtr.Add(data.Scan0,offset);
        }
    }
}
