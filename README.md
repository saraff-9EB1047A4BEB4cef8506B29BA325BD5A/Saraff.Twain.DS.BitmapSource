# Saraff.Twain.DS.BitmapSource

Simplifies the creation of a TWAIN Data Source that returns a bitmap.

![license: LGPL 3.0 or later](https://img.shields.io/badge/license-LGPL%203.0%20or%20later-blue?style=flat&logo=git) ![build](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS.BitmapSource/actions/workflows/build.yml/badge.svg) ![NuGet version](https://img.shields.io/nuget/v/Saraff.Twain.DS.BitmapSource.svg?style=flat&logo=nuget) ![NuGet downloads](https://img.shields.io/nuget/dt/Saraff.Twain.DS.BitmapSource.svg?style=flat&logo=nuget)

## Installation

```
PM> Install-Package Saraff.Twain.DS.BitmapSource
```

## Compatibility

| Target | Supported |
| --- | --- |
| `net48` | Yes |
| `net8.0-windows` | Yes |
| `net5.0-windows` | No, use `net8.0-windows` or `net48` |

The package depends on `Saraff.Twain.DS 1.2.0`. Version 2.0.0 removes the `net5.0-windows` target and changes the assembly version to `2.0.0.0`; rebuild consumers against the new package.

## Usage

Derive from `BitmapDataSource` and implement `Acquire`:

```csharp
using System.Drawing;
using Saraff.Twain.DS.BitmapSource;

public sealed class SampleDataSource : BitmapDataSource {
    protected override Bitmap Acquire() {
        return new Bitmap("page.png");
    }
}
```

A production Data Source also needs the usual TWAIN entry point and capability attributes provided by `Saraff.Twain.DS`. See the [Saraff.Twain.DS wiki](https://saraff-9eb1047a4beb4cef8506b29ba325bd5a.github.io/sarafftwainds/wiki/) for a complete example.

## Transfer behavior

- Native and memory transfers support `24bppRgb`, `48bppRgb` and identity-grayscale `8bppIndexed`.
- A grayscale request is converted to `8bpp` grayscale; other formats are converted to `24bppRgb`.
- Bilevel and palette requests are transferred as `24bppRgb` because palette transfer (`DAT_PALETTE8`) is not provided by the base `ImageDataSource`.
- File transfer supports BMP, JPEG, PNG and TIFF. EXIF and multi-page TIFF are not supported.
- The memory transfer buffer is raised automatically when one image row does not fit into the default buffer.
- `ICAP_XFERCOUNT = -1` is supported. The indeterminate series ends when `Acquire()` returns `null` after a transfer; the source calls `EndOfXfers()` and returns to state 5.
- Image layout (crop/scale) and compression are not applied; the acquired bitmap is transferred as a whole and uncompressed.
- The image is released on end-of-transfer, reset and before the next acquisition.

## Build

```
dotnet build Saraff.Twain.DS.BitmapSource.sln -c Release
dotnet test Saraff.Twain.DS.BitmapSource.sln -c Release
dotnet pack Saraff.Twain.DS.BitmapSource.csproj -c Release -o artifacts
```
