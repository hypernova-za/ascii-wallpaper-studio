using System.Runtime.InteropServices;
using ASCIIWallpaperStudio.App.Imaging;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class DecodedImageBitmapFactoryTests
{
    [Fact]
    public void CopyRgbaRows_CopiesEachRowRespectingPaddedDestinationStride()
    {
        const int width = 3;
        const int height = 2;
        const int sourceRowBytes = width * 4;
        const int paddingBytes = 8; // simulates a platform-padded destination stride wider than width * 4
        const int destinationRowBytes = sourceRowBytes + paddingBytes;
        const byte sentinel = 0xAA;

        var source = new byte[sourceRowBytes * height];
        for (var i = 0; i < source.Length; i++)
        {
            source[i] = (byte)(i + 1); // distinct, non-zero, non-sentinel values
        }

        var destination = Marshal.AllocHGlobal(destinationRowBytes * height);
        try
        {
            FillWithSentinel(destination, destinationRowBytes * height, sentinel);

            DecodedImageBitmapFactory.CopyRgbaRows(source, width, height, destination, destinationRowBytes);

            var actual = new byte[destinationRowBytes * height];
            Marshal.Copy(destination, actual, 0, actual.Length);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < sourceRowBytes; x++)
                {
                    Assert.Equal(source[y * sourceRowBytes + x], actual[y * destinationRowBytes + x]);
                }

                for (var x = sourceRowBytes; x < destinationRowBytes; x++)
                {
                    Assert.Equal(sentinel, actual[y * destinationRowBytes + x]);
                }
            }
        }
        finally
        {
            Marshal.FreeHGlobal(destination);
        }
    }

    private static void FillWithSentinel(IntPtr buffer, int length, byte value)
    {
        var sentinelBytes = new byte[length];
        Array.Fill(sentinelBytes, value);
        Marshal.Copy(sentinelBytes, 0, buffer, length);
    }
}
