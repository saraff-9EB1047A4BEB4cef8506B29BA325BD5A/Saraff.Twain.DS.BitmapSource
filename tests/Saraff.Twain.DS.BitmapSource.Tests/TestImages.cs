using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Saraff.Twain.DS;

namespace Saraff.Twain.DS.BitmapSource.Tests {

    internal static class TestImages {

        public static Bitmap Create(PixelFormat format,int width,int height) {
            switch(format) {
                case PixelFormat.Format24bppRgb:
                    return CreateRgb24(width,height);
                case PixelFormat.Format8bppIndexed:
                    return CreateGray8(width,height);
                default:
                    throw new NotSupportedException(string.Format("Test pattern for {0} is not defined.",format));
            }
        }

        public static Bitmap CreateRgb24(int width,int height) {
            var bitmap=new Bitmap(width,height,PixelFormat.Format24bppRgb);
            for(var y=0; y<height; y++) {
                for(var x=0; x<width; x++) {
                    bitmap.SetPixel(x,y,Color.FromArgb(10+x,20+y,30+x+y));
                }
            }
            return bitmap;
        }

        public static Bitmap CreateGray8(int width,int height) {
            var bitmap=new Bitmap(width,height,PixelFormat.Format8bppIndexed);
            ApplyIdentityPalette(bitmap);

            var data=bitmap.LockBits(
                new Rectangle(0,0,width,height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format8bppIndexed);
            try {
                for(var y=0; y<height; y++) {
                    for(var x=0; x<width; x++) {
                        Marshal.WriteByte(data.Scan0,y*data.Stride+x,(byte)((x+y*width)&0xFF));
                    }
                }
            } finally {
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }

        public static Bitmap CreateIndexed(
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

        public static Bitmap CreateRgb48(int width,int height,params byte[][] rows) {
            var bitmap=new Bitmap(width,height,PixelFormat.Format48bppRgb);
            var data=bitmap.LockBits(
                new Rectangle(0,0,width,height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format48bppRgb);
            try {
                for(var y=0; y<height; y++) {
                    Marshal.Copy(rows[y],0,IntPtr.Add(data.Scan0,y*data.Stride),rows[y].Length);
                }
            } finally {
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }

        public static void Acquire(
            RecordingBitmapDataSource source,
            Bitmap bitmap,
            TwPixelType pixelType,
            ushort? bitDepth=null) {

            source.SetPixelType(pixelType);
            if(bitDepth.HasValue) {
                source.SetBitDepth(bitDepth.Value,1,4,8);
            }
            source.Enqueue(bitmap);
            source.Configure(indeterminate:false,pending:1);
            source.RaiseEndXfer();
        }

        private static void ApplyIdentityPalette(Bitmap bitmap) {
            var palette=bitmap.Palette;
            for(var i=0; i<256; i++) {
                palette.Entries[i]=Color.FromArgb(i,i,i);
            }
            bitmap.Palette=palette;
        }
    }
}
