using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace LetterBox;

internal static class ProfileImage
{
    internal static byte[] Load(string path)
    {
        try
        {
            using var input = File.OpenRead(path);
            if (input.Length > 10 * 1024 * 1024)
                throw new InvalidOperationException("En fazla 10 MB boyutunda bir fotoğraf seç.");

            using var original = Image.FromStream(input, false, true);
            if (original.RawFormat.Guid != ImageFormat.Jpeg.Guid && original.RawFormat.Guid != ImageFormat.Png.Guid)
                throw new InvalidOperationException("JPG veya PNG biçiminde bir fotoğraf seç.");

            const int size = 160;
            int crop = Math.Min(original.Width, original.Height);
            using var thumbnail = new Bitmap(size, size, PixelFormat.Format24bppRgb);
            using (var graphics = Graphics.FromImage(thumbnail))
            {
                graphics.Clear(FilmUi.Surface);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(original, new Rectangle(0, 0, size, size),
                    (original.Width - crop) / 2, (original.Height - crop) / 2, crop, crop, GraphicsUnit.Pixel);
            }

            using var buffer = new MemoryStream();
            thumbnail.Save(buffer, ImageFormat.Jpeg);
            return buffer.ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or System.Runtime.InteropServices.ExternalException or OutOfMemoryException)
        {
            throw new InvalidOperationException("Fotoğraf açılamadı. Başka bir JPG veya PNG dosyası seç.", ex);
        }
    }
}
