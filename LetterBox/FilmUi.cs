using System.Drawing.Drawing2D;

namespace LetterBox;

internal static class FilmUi
{
    internal static readonly Color Surface = Color.FromArgb(39, 49, 61);
    internal static readonly Color Accent = Color.FromArgb(116, 211, 182);
    internal static readonly Color HoverBorderColor = Color.FromArgb(0, 224, 84);
    internal static readonly Color DefaultSlotColor = Color.FromArgb(34, 41, 50);
    internal static readonly Color HoverSlotColor = Color.FromArgb(44, 54, 66);
    internal static readonly Color DefaultCaptionBg = Color.FromArgb(215, 20, 25, 31);
    internal static readonly Color HoverCaptionBg = Color.FromArgb(235, 16, 24, 22);

    internal static Label Caption(string text, float size = 10) => new()
    {
        Text = text,
        UseMnemonic = false,
        AutoSize = true,
        Font = new Font("Segoe UI", size),
        Margin = new Padding(5, 7, 8, 5),
        ForeColor = Color.WhiteSmoke
    };

    internal static Button Action(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            UseMnemonic = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(8, 3, 8, 3),
            FlatStyle = FlatStyle.Flat,
            BackColor = Surface,
            ForeColor = Color.White
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) => action();
        return button;
    }

    private static readonly HttpClient PosterClient = new() { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly Dictionary<string, Task<byte[]>> PendingPosters = new();

    internal static void ClearPoster(PictureBox picture)
    {
        picture.Tag = null;
        var previous = picture.Image;
        picture.Image = null;
        previous?.Dispose();
    }

    internal static async void SetPoster(PictureBox picture, Film film)
    {
        if (picture.Tag is string current && current == film.Poster && picture.Image != null)
            return;
        ClearPoster(picture);
        picture.AccessibleName = film.Title;
        if (!System.Text.RegularExpressions.Regex.IsMatch(film.Poster, @"\A/[A-Za-z0-9_-]+\.(jpg|png|jpeg|webp)\z",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            return;
        picture.Tag = film.Poster;
        picture.Disposed -= DisposePoster;
        picture.Disposed += DisposePoster;
        try
        {
            if (!PendingPosters.TryGetValue(film.Poster, out var load))
            {
                load = LoadPoster(film.Poster);
                PendingPosters.Add(film.Poster, load);
            }
            byte[] bytes;
            try { bytes = await load; }
            finally
            {
                if (PendingPosters.TryGetValue(film.Poster, out var pending) && pending == load)
                    PendingPosters.Remove(film.Poster);
            }
            if (picture.IsDisposed || !Equals(picture.Tag, film.Poster) || picture.Image != null) return;
            using var stream = new MemoryStream(bytes);
            using var source = Image.FromStream(stream);
            picture.Image = new Bitmap(source);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or ArgumentException or OutOfMemoryException)
        {
            // The card title remains available when the poster cannot be loaded.
        }
    }

    private static void DisposePoster(object? sender, EventArgs args) =>
        ((PictureBox)sender!).Image?.Dispose();

    private static async Task<byte[]> LoadPoster(string path)
    {
        string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LetterBox", "Posters", "w185");
        string file = Path.Combine(directory, path[1..]);
        try
        {
            if (File.Exists(file)) return await File.ReadAllBytesAsync(file).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        var bytes = await PosterClient.GetByteArrayAsync("https://image.tmdb.org/t/p/w185" + path).ConfigureAwait(false);
        using (var stream = new MemoryStream(bytes))
        using (var image = Image.FromStream(stream)) { }
        string temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(directory);
            await File.WriteAllBytesAsync(temporary, bytes).ConfigureAwait(false);
            File.Move(temporary, file, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return bytes;
    }

    internal static void DrawCoverImage(Graphics g, Image? img, Rectangle destRect)
    {
        if (img is null || destRect.Width <= 0 || destRect.Height <= 0)
            return;

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.HighQuality;

        float scale = Math.Max((float)destRect.Width / img.Width, (float)destRect.Height / img.Height);
        int drawW = Math.Max(1, (int)Math.Round(img.Width * scale));
        int drawH = Math.Max(1, (int)Math.Round(img.Height * scale));
        int drawX = destRect.X + (destRect.Width - drawW) / 2;
        int drawY = destRect.Y + Math.Min(0, (destRect.Height - drawH) / 3);

        g.DrawImage(img, new Rectangle(drawX, drawY, drawW, drawH));
    }

    internal static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(2, radius * 2);
        d = Math.Min(d, Math.Min(Math.Max(2, rect.Width), Math.Max(2, rect.Height)));
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal static void AttachSlotHover(Panel slot, PictureBox poster, Label titleBar)
    {
        int borderW = Math.Max(2, slot.DeviceDpi / 48);
        bool hovered = false;

        void SetHovered(bool activeHover)
        {
            if (hovered == activeHover || slot.IsDisposed) return;
            hovered = activeHover;
            slot.BackColor = activeHover ? HoverSlotColor : DefaultSlotColor;
            titleBar.BackColor = activeHover ? HoverCaptionBg : DefaultCaptionBg;
            titleBar.ForeColor = activeHover ? HoverBorderColor : Color.White;
            slot.Invalidate();
        }

        void CheckLeave(object? sender, EventArgs e)
        {
            if (slot.IsDisposed) return;
            var screenRect = slot.RectangleToScreen(slot.ClientRectangle);
            if (!screenRect.Contains(Cursor.Position))
                SetHovered(false);
        }

        slot.Paint += (_, e) =>
        {
            if (!hovered) return;
            using var pen = new Pen(HoverBorderColor, borderW);
            var rect = slot.ClientRectangle;
            rect.Width -= borderW;
            rect.Height -= borderW;
            rect.X += borderW / 2;
            rect.Y += borderW / 2;
            e.Graphics.DrawRectangle(pen, rect);
        };

        foreach (Control c in new Control[] { slot, poster, titleBar })
        {
            c.MouseEnter += (_, _) => SetHovered(true);
            c.MouseLeave += CheckLeave;
        }
    }

    internal static void AttachCardHover(FilmCard card)
    {
        int borderW = Math.Max(2, card.DeviceDpi / 48);
        bool hovered = false;

        void SetHovered(bool activeHover)
        {
            if (hovered == activeHover || card.IsDisposed) return;
            hovered = activeHover;
            card.BackColor = activeHover ? HoverSlotColor : Color.Transparent;
            card.openFilm.ForeColor = activeHover ? HoverBorderColor : Color.WhiteSmoke;
            card.Invalidate();
        }

        void CheckLeave(object? sender, EventArgs e)
        {
            if (card.IsDisposed) return;
            var screenRect = card.RectangleToScreen(card.ClientRectangle);
            if (!screenRect.Contains(Cursor.Position))
                SetHovered(false);
        }

        card.Paint += (_, e) =>
        {
            if (!hovered) return;
            using var pen = new Pen(HoverBorderColor, borderW);
            var rect = card.ClientRectangle;
            rect.Width -= borderW;
            rect.Height -= borderW;
            rect.X += borderW / 2;
            rect.Y += borderW / 2;
            e.Graphics.DrawRectangle(pen, rect);
        };

        foreach (Control c in new Control[] { card, card.poster, card.openFilm })
        {
            c.MouseEnter += (_, _) => SetHovered(true);
            c.MouseLeave += CheckLeave;
        }
    }

    internal static void CenterDialogContent(Form dialog, int logicalWidth)
    {
        void Align()
        {
            int inset = Math.Max(0, (dialog.ClientSize.Width - dialog.LogicalToDeviceUnits(logicalWidth)) / 2);
            dialog.Padding = new Padding(inset, 0, inset, 0);
        }
        dialog.ClientSizeChanged += (_, _) => Align();
        dialog.DpiChanged += (_, _) => Align();
        Align();
    }

    internal static Film? Pick(IWin32Window owner, List<Film> archive)
    {
        using var picker = new FilmPickerDialog();
        if (owner is Form form) picker.Icon = form.Icon;
        picker.LoadArchive(archive);
        return picker.ShowDialog(owner) == DialogResult.OK ? picker.results.SelectedItem as Film : null;
    }
}