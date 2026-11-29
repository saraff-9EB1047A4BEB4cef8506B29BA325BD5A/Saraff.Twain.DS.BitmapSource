using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.BitmapSource {

    [StructLayout(LayoutKind.Sequential, Pack=2)]
    internal struct TwElement8 {
        public byte Index;
        public byte Channel1;
        public byte Channel2;
        public byte Channel3;
    }

    [StructLayout(LayoutKind.Sequential, Pack=2)]
    internal sealed class TwPalette8 {
        public const int MaxColors=256;

        public ushort NumColors;

        [MarshalAs(UnmanagedType.U2)]
        public TwPA PaletteType;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst=MaxColors)]
        public TwElement8[] Colors;

        public static TwPalette8 FromColors(IReadOnlyList<Color> colors) {
            var result=new TwPalette8 {
                PaletteType=TwPA.RGB,
                Colors=new TwElement8[MaxColors]
            };
            var count=colors==null?0:Math.Min(colors.Count,MaxColors);
            result.NumColors=(ushort)count;
            for(var i=0; i<count; i++) {
                var color=colors[i];
                result.Colors[i]=new TwElement8 {
                    Index=(byte)i,
                    Channel1=color.R,
                    Channel2=color.G,
                    Channel3=color.B
                };
            }
            for(var i=count; i<MaxColors; i++) {
                result.Colors[i]=new TwElement8 {
                    Index=(byte)i
                };
            }
            return result;
        }

        public static Color[] CreateDefaultColors(int bitsPerPixel) {
            switch(bitsPerPixel) {
                case 1:
                    return new Color[] { Color.Black, Color.White };
                case 4:
                    var palette4=new Color[16];
                    for(var i=0; i<palette4.Length; i++) {
                        palette4[i]=Color.FromArgb(i*17,i*17,i*17);
                    }
                    return palette4;
                default:
                    var palette8=new Color[MaxColors];
                    for(var i=0; i<palette8.Length; i++) {
                        palette8[i]=Color.FromArgb(i,i,i);
                    }
                    return palette8;
            }
        }
    }
}
