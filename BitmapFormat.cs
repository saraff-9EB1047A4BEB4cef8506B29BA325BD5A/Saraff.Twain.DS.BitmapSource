using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Saraff.Twain.DS.BitmapSource {

    internal sealed class BitmapFormat {
        private BitmapFormat(
            TwPixelType pixelType,
            short bitsPerPixel,
            short[] bitsPerSample,
            int bytesPerPixel,
            int sampleSize,
            bool reverseChannels) {

            this.PixelType=pixelType;
            this.BitsPerPixel=bitsPerPixel;
            this.BitsPerSample=bitsPerSample;
            this.BytesPerPixel=bytesPerPixel;
            this.SampleSize=sampleSize;
            this.ReverseChannels=reverseChannels;
        }

        public static readonly BitmapFormat Rgb24=new BitmapFormat(
            TwPixelType.RGB,
            24,
            new short[] { 8, 8, 8 },
            3,
            1,
            true);

        public static readonly BitmapFormat Rgb48=new BitmapFormat(
            TwPixelType.RGB,
            48,
            new short[] { 16, 16, 16 },
            6,
            2,
            true);

        public static readonly BitmapFormat Gray8=new BitmapFormat(
            TwPixelType.Gray,
            8,
            new short[] { 8 },
            1,
            1,
            false);

        public TwPixelType PixelType {
            get;
        }

        public short BitsPerPixel {
            get;
        }

        public short[] BitsPerSample {
            get;
        }

        public int BytesPerPixel {
            get;
        }

        public int SampleSize {
            get;
        }

        public bool ReverseChannels {
            get;
        }

        public int GetRowBytes(int width) {
            return checked(width*this.BytesPerPixel);
        }

        public static BitmapFormat FromBitmap(Bitmap bitmap) {
            if(bitmap==null) {
                throw new ArgumentNullException(nameof(bitmap));
            }

            switch(bitmap.PixelFormat) {
                case PixelFormat.Format24bppRgb:
                    return Rgb24;
                case PixelFormat.Format48bppRgb:
                    return Rgb48;
                case PixelFormat.Format8bppIndexed:
                    if(BitmapNormalizer.IsIdentityGrayscale(bitmap)) {
                        return Gray8;
                    }
                    break;
            }

            throw new NotSupportedException(string.Format("Pixel format {0} is not supported for transfer.",bitmap.PixelFormat));
        }
    }
}
