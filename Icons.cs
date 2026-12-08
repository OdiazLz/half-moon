using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace HalfMoon;

static class Icons
{
    public static BitmapSource FromFile(string path)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bmp.DecodePixelWidth = 240;
            bmp.UriSource = new Uri(path);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch (Exception) { return null; }
    }

    public static BitmapSource FromShell(string path)
    {
        var image = Shell(path, 128);
        if (image != null && IsTiny(image)) image = Shell(path, 48) ?? image;
        return image != null && !IsBlank(image) ? image : null;
    }

    static bool IsBlank(BitmapSource source)
    {
        var bmp = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        var px = new byte[bmp.PixelWidth * bmp.PixelHeight * 4];
        bmp.CopyPixels(px, bmp.PixelWidth * 4, 0);
        for (int i = 3; i < px.Length; i += 4)
            if (px[i] > 10) return false;
        return true;
    }

    static bool IsTiny(BitmapSource source)
    {
        var bmp = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int w = bmp.PixelWidth, h = bmp.PixelHeight, inset = w * 15 / 100;
        var px = new byte[w * h * 4];
        bmp.CopyPixels(px, w * 4, 0);
        bool Solid(int x, int y) => px[(y * w + x) * 4 + 3] > 10;
        for (int i = inset; i < Math.Min(w, h) - inset; i++)
            if (Solid(i, inset) || Solid(i, h - 1 - inset) || Solid(inset, i) || Solid(w - 1 - inset, i)) return false;
        return true;
    }

    static BitmapSource Shell(string path, int size)
    {
        IntPtr h = IntPtr.Zero;
        try
        {
            Native.SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(Native.IShellItemImageFactory).GUID, out var item);
            if (item.GetImage(new Native.SIZE { W = size, H = size }, 4, out h) != 0) return null;
            var bmp = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bmp.Freeze();
            return bmp;
        }
        catch (Exception) { return null; }
        finally { if (h != IntPtr.Zero) Native.DeleteObject(h); }
    }
}
