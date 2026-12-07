using MySql.Data.MySqlClient;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using static LetterBox.FilmUi;

namespace LetterBox;

internal sealed class FilmDetailView : UserControl
{
    internal event Action? BackRequested;

    private readonly Panel root, contentPanel, topBar, posterCard, infoPanel;
    private readonly PictureBox posterView;
    private readonly Button btnBack, btnSaveReview, btnRemove;
    private readonly Label lblHeading, lblSynopsis, lblRatingTitle, lblReviewTitle;
    private readonly FlowLayoutPanel actionsPanel;
    private readonly HalfStarRatingControl ratingControl;
    private readonly TransparentReviewBox txtReview;

    private Film? _film;
    private FilmList? _list;
    private FilmArchive? _archive;
    private double _currentRating;
    private bool _owned;
    private Image? _hdPoster, _secondBannerImage;

    public FilmDetailView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.FromArgb(14, 18, 23);

        root = CreateBackdropPanel(new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(14, 18, 23), AutoScroll = false }, _ => Point.Empty);
        contentPanel = CreateBackdropPanel(new Panel { BackColor = Color.Transparent }, panel => panel.Location);
        topBar = CreateBackdropPanel(new Panel { Height = LogicalToDeviceUnits(34), BackColor = Color.Transparent },
            panel => new Point(contentPanel.Left + panel.Left, contentPanel.Top + panel.Top));

        btnBack = new Button
        {
            Text = "← Geri",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(24, 30, 38),
            ForeColor = Color.WhiteSmoke,
            Size = new Size(LogicalToDeviceUnits(86), LogicalToDeviceUnits(28)),
            Location = new Point(0, LogicalToDeviceUnits(3)),
            Cursor = Cursors.Hand
        };
        btnBack.FlatAppearance.BorderSize = 1;
        btnBack.FlatAppearance.BorderColor = Color.FromArgb(75, 90, 108);
        btnBack.Click += (_, _) => BackRequested?.Invoke();

        topBar.Controls.Add(btnBack);

        posterCard = new Panel { BackColor = Color.FromArgb(135, 20, 26, 34), Padding = new Padding(3) };
        posterView = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
        posterCard.Controls.Add(posterView);

        infoPanel = CreateBackdropPanel(new Panel { BackColor = Color.Transparent },
            panel => new Point(contentPanel.Left + panel.Left, contentPanel.Top + panel.Top));

        lblHeading = MakeBackdropLabel(15F, FontStyle.Bold, Color.FromArgb(175, 15, 19, 25), new Padding(10, 5, 12, 5));
        lblSynopsis = MakeBackdropLabel(9.5F, FontStyle.Regular, Color.FromArgb(175, 15, 19, 25), new Padding(10, 7, 12, 7));
        lblRatingTitle = MakeBackdropLabel(9.5F, FontStyle.Bold, Color.FromArgb(175, 15, 19, 25), new Padding(10, 4, 12, 4));
        lblRatingTitle.Text = "Puanım";

        ratingControl = new HalfStarRatingControl
        {
            Size = new Size(LogicalToDeviceUnits(245), LogicalToDeviceUnits(38)),
            BackdropPainter = (g, target) => PaintBackdropAligned(g, target,
                new Point(contentPanel.Left + infoPanel.Left + target.Left, contentPanel.Top + infoPanel.Top + target.Top))
        };
        ratingControl.RatingSelected += value =>
        {
            _currentRating = value;
            PersistArchive();
        };

        lblReviewTitle = MakeBackdropLabel(9.5F, FontStyle.Bold, Color.FromArgb(175, 15, 19, 25), new Padding(10, 4, 12, 4));
        lblReviewTitle.Text = "Yorumum";

        txtReview = new TransparentReviewBox
        {
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.White,
            PlaceholderText = "Film hakkındaki düşüncelerini yaz...",
            Size = new Size(LogicalToDeviceUnits(520), LogicalToDeviceUnits(76)),
            BackdropPainter = (g, target) => PaintBackdropAligned(g, target,
                new Point(contentPanel.Left + infoPanel.Left + target.Left, contentPanel.Top + infoPanel.Top + target.Top))
        };

        actionsPanel = CreateBackdropPanel(new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.Transparent, AutoSize = true },
            panel => new Point(contentPanel.Left + infoPanel.Left + panel.Left, contentPanel.Top + infoPanel.Top + panel.Top));

        btnSaveReview = new Button
        {
            Text = "Değerlendirmeyi kaydet",
            FlatStyle = FlatStyle.Flat,
            BackColor = Accent,
            ForeColor = Color.White,
            AutoSize = true,
            Padding = new Padding(12, 5, 12, 5),
            Margin = new Padding(0, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        btnSaveReview.FlatAppearance.BorderSize = 0;
        btnSaveReview.Click += (_, _) => PersistArchive();

        btnRemove = new Button
        {
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(36, 44, 54),
            ForeColor = Color.WhiteSmoke,
            AutoSize = true,
            Padding = new Padding(12, 5, 12, 5),
            Cursor = Cursors.Hand
        };
        btnRemove.FlatAppearance.BorderSize = 1;
        btnRemove.FlatAppearance.BorderColor = Color.FromArgb(80, 96, 114);
        btnRemove.Click += OnRemoveClick;

        actionsPanel.Controls.AddRange([btnSaveReview, btnRemove]);
        infoPanel.Controls.AddRange([lblHeading, lblSynopsis, lblRatingTitle, ratingControl, lblReviewTitle, txtReview, actionsPanel]);
        contentPanel.Controls.AddRange([topBar, posterCard, infoPanel]);
        root.Controls.Add(contentPanel);
        Controls.Add(root);

        root.SizeChanged += (_, _) => LayoutDetailPage();
        Disposed += (_, _) => { _hdPoster?.Dispose(); _secondBannerImage?.Dispose(); };
    }

    private T CreateBackdropPanel<T>(T panel, Func<T, Point> offsetProvider) where T : Control
    {
        typeof(Control).InvokeMember("DoubleBuffered",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty, null, panel, [true]);
        panel.Paint += (_, e) => PaintBackdropAligned(e.Graphics, panel, offsetProvider(panel));
        return panel;
    }

    private static Label MakeBackdropLabel(float size, FontStyle style, Color backColor, Padding padding) => new()
    {
        Font = new Font("Segoe UI", size, style),
        ForeColor = Color.White,
        BackColor = backColor,
        AutoSize = true,
        Padding = padding
    };

    private void PaintBackdropAligned(Graphics g, Control target, Point offsetInRoot)
    {
        var client = target.ClientRectangle;
        if (client.Width <= 0 || client.Height <= 0) return;

        g.Clear(Color.FromArgb(14, 18, 23));
        if (_secondBannerImage is not null)
        {
            var fullRect = new Rectangle(-offsetInRoot.X, -offsetInRoot.Y,
                Math.Max(320, root.ClientSize.Width), Math.Max(360, root.ClientSize.Height));
            DrawCoverImage(g, _secondBannerImage, fullRect);
        }

        using var overlay = new LinearGradientBrush(client, Color.FromArgb(22, 14, 18, 23), Color.FromArgb(78, 14, 18, 23), LinearGradientMode.Vertical);
        g.FillRectangle(overlay, client);
    }

    private void InvalidateAllBackdropSurfaces()
    {
        if (IsDisposed) return;
        foreach (Control c in new Control[] { root, contentPanel, topBar, infoPanel, ratingControl, txtReview, actionsPanel })
            c.Invalidate();
    }

    internal void Bind(Film film, FilmList? list, FilmArchive archive)
    {
        _film = film;
        _list = list;
        _archive = archive;

        var entry = archive.Movies().FirstOrDefault(e => e.Film.Id == film.Id);
        _currentRating = entry?.Rating ?? 0;
        _owned = entry is not null;

        lblHeading.Text = film.ToString();
        lblSynopsis.Text = string.IsNullOrWhiteSpace(film.Overview) ? "Özet bulunmuyor." : film.Overview;
        txtReview.Text = entry?.Review ?? "";
        btnRemove.Text = list != null ? "Bu listeden çıkar" : "Arşivden çıkar";
        btnRemove.Visible = _owned;

        ratingControl.Rating = _currentRating;
        SetPoster(posterView, film);
        LayoutDetailPage();

        _ = Task.Run(async () =>
        {
            var (posterHd, secondArt) = await Catalog.FetchHdFilmArtAsync(film);
            if (IsDisposed || !IsHandleCreated) { posterHd?.Dispose(); secondArt?.Dispose(); return; }

            BeginInvoke(() =>
            {
                if (IsDisposed || _film?.Id != film.Id) { posterHd?.Dispose(); secondArt?.Dispose(); return; }

                if (posterHd is not null)
                {
                    var oldPoster = posterView.Image;
                    posterView.Image = posterHd;
                    if (!ReferenceEquals(oldPoster, posterHd)) oldPoster?.Dispose();
                    _hdPoster = posterHd;
                }

                if (secondArt is not null)
                {
                    var oldSecond = _secondBannerImage;
                    _secondBannerImage = secondArt;
                    oldSecond?.Dispose();
                    InvalidateAllBackdropSurfaces();
                }
            });
        });
    }

    private void PersistArchive()
    {
        if (_film is null || _archive is null) return;
        try
        {
            if (!_owned) { _archive.Add(_film); _owned = true; }
            int dbRating = _currentRating > 0
                ? Math.Clamp((int)Math.Round(_currentRating, MidpointRounding.AwayFromZero), 1, 5)
                : 0;
            _archive.Review(_film, dbRating, txtReview.Text.Trim());
            btnRemove.Visible = true;
        }
        catch (MySqlException ex)
        {
            MessageBox.Show(this, ex.Number == 1062 ? "Bu isimde bir kayıt zaten var." : "Kayıt yapılamadı. MySQL bağlantısını kontrol et.");
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message);
        }
    }

    private void OnRemoveClick(object? sender, EventArgs e)
    {
        if (_film is null || _archive is null) return;
        try
        {
            string prompt = _list == null ? "Film, puanı ve yorumuyla arşivinden çıkarılsın mı?" : "Film bu listeden çıkarılsın mı?";
            if (MessageBox.Show(this, prompt, btnRemove.Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            _archive.Remove(_film, _list);
            if (_list == null)
            {
                _owned = false;
                _currentRating = 0;
                ratingControl.Rating = 0;
                txtReview.Text = "";
                btnRemove.Visible = false;
            }
            else BackRequested?.Invoke();
        }
        catch (MySqlException)
        {
            MessageBox.Show(this, "İşlem yapılamadı. MySQL bağlantısını kontrol et.");
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message);
        }
    }

    private void LayoutDetailPage()
    {
        if (root.IsDisposed) return;

        int screenW = Math.Max(320, root.ClientSize.Width);
        int screenH = Math.Max(360, root.ClientSize.Height);
        int outerPadX = Math.Max(LogicalToDeviceUnits(16), (int)(screenW * 0.03f));
        int outerPadY = Math.Max(LogicalToDeviceUnits(10), (int)(screenH * 0.025f));
        int contentW = Math.Max(280, screenW - outerPadX * 2);
        int contentH = Math.Max(320, screenH - outerPadY * 2);

        contentPanel.Bounds = new Rectangle(outerPadX, outerPadY, contentW, contentH);
        topBar.Bounds = new Rectangle(0, 0, contentW, LogicalToDeviceUnits(34));

        int bodyTop = topBar.Bottom + LogicalToDeviceUnits(8);
        int bodyH = Math.Max(220, contentH - bodyTop);
        bool compact = contentW < LogicalToDeviceUnits(740);
        int gap = LogicalToDeviceUnits(20);

        int posterW = compact
            ? Math.Min(LogicalToDeviceUnits(165), Math.Max(110, (int)(bodyH * 0.34f)))
            : Math.Min(LogicalToDeviceUnits(270), Math.Max(150, (int)Math.Min(contentW * 0.26f, bodyH * 0.64f)));
        int posterH = Math.Min((int)Math.Round(posterW * 1.5f), bodyH);
        posterW = (int)Math.Round(posterH / 1.5f);

        posterCard.Bounds = new Rectangle(compact ? (contentW - posterW) / 2 : 0, bodyTop, posterW, posterH);

        int infoX = compact ? 0 : posterW + gap;
        int infoY = compact ? posterCard.Bottom + LogicalToDeviceUnits(10) : bodyTop;
        int infoW = compact ? contentW : Math.Max(220, contentW - infoX);
        int infoH = Math.Max(160, contentH - infoY);
        infoPanel.Bounds = new Rectangle(infoX, infoY, infoW, infoH);

        int textMaxW = Math.Max(180, infoW - LogicalToDeviceUnits(12));
        float titleSize = Math.Clamp(screenH / 46f, 12.5f, 17f);
        float bodySize = Math.Clamp(screenH / 76f, 8.8f, 10.5f);

        lblHeading.Font = new Font("Segoe UI", titleSize, FontStyle.Bold);
        foreach (var lbl in new[] { lblSynopsis, lblRatingTitle, lblReviewTitle })
            lbl.Font = new Font("Segoe UI", bodySize, lbl == lblSynopsis ? FontStyle.Regular : FontStyle.Bold);
        txtReview.Font = new Font("Segoe UI", bodySize);

        int spacingY = Math.Max(LogicalToDeviceUnits(5), (int)(infoH * 0.015f));
        lblHeading.MaximumSize = new Size(textMaxW, 0);
        lblHeading.Location = new Point(0, 0);

        lblSynopsis.MaximumSize = new Size(textMaxW, Math.Max(LogicalToDeviceUnits(42), (int)(infoH * 0.24f)));
        lblSynopsis.Location = new Point(0, lblHeading.Bottom + spacingY);

        lblRatingTitle.MaximumSize = new Size(textMaxW, 0);
        lblRatingTitle.Location = new Point(0, lblSynopsis.Bottom + spacingY);

        ratingControl.Size = new Size(LogicalToDeviceUnits(245), LogicalToDeviceUnits(36));
        ratingControl.Location = new Point(0, lblRatingTitle.Bottom + Math.Max(3, spacingY / 2));

        lblReviewTitle.Location = new Point(0, ratingControl.Bottom + spacingY);

        int reviewTop = lblReviewTitle.Bottom + Math.Max(3, spacingY / 2);
        int reviewH = Math.Clamp(infoH - reviewTop - (actionsPanel.PreferredSize.Height + spacingY * 2),
            LogicalToDeviceUnits(48), LogicalToDeviceUnits(110));

        txtReview.Bounds = new Rectangle(0, reviewTop, textMaxW, reviewH);
        actionsPanel.Location = new Point(0, txtReview.Bottom + spacingY);

        InvalidateAllBackdropSurfaces();
    }

    private sealed class HalfStarRatingControl : Control
    {
        private double _rating;
        private double? _hoverRating;

        public event Action<double>? RatingSelected;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Action<Graphics, Control>? BackdropPainter { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Rating
        {
            get => _rating;
            set { _rating = ClampHalfStep(value); Invalidate(); }
        }

        public HalfStarRatingControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        private static double ClampHalfStep(double v) => Math.Clamp(Math.Round(v * 2.0) / 2.0, 0.0, 5.0);

        private double GetRatingAt(Point pt)
        {
            int starSize = Math.Max(20, Math.Min(Height - 4, (Width - LogicalToDeviceUnits(48)) / 5));
            int gap = LogicalToDeviceUnits(4);
            int totalStarsW = starSize * 5 + gap * 4;
            int startX = 2;
            int y0 = (Height - starSize) / 2;

            if (pt.Y < y0 - 4 || pt.Y > y0 + starSize + 4 || pt.X < startX || pt.X > startX + totalStarsW)
                return _hoverRating ?? 0.0;

            int relX = pt.X - startX;
            int starIndex = Math.Clamp(relX / (starSize + gap), 0, 4);
            int withinStar = relX - starIndex * (starSize + gap);
            if (withinStar > starSize) return starIndex + 1.0;

            return withinStar < starSize * 0.5 ? starIndex + 0.5 : starIndex + 1.0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            double next = GetRatingAt(e.Location);
            if (_hoverRating != next) { _hoverRating = next; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverRating is not null) { _hoverRating = null; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            double picked = GetRatingAt(e.Location);
            if (picked <= 0) return;
            _rating = picked;
            Invalidate();
            RatingSelected?.Invoke(_rating);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (BackdropPainter is not null) BackdropPainter(g, this);
            else g.Clear(Color.FromArgb(14, 18, 23));

            double active = _hoverRating is > 0 ? _hoverRating.Value : _rating;
            int starSize = Math.Max(20, Math.Min(Height - 4, (Width - LogicalToDeviceUnits(52)) / 5));
            int gap = LogicalToDeviceUnits(4);
            int y0 = (Height - starSize) / 2;

            using var emptyBrush = new SolidBrush(Color.FromArgb(52, 62, 74));
            using var fillBrush = new SolidBrush(Color.FromArgb(0, 224, 84));

            for (int i = 0; i < 5; i++)
            {
                int x0 = 2 + i * (starSize + gap);
                var starPath = CreateStarPath(x0, y0, starSize);
                g.FillPath(emptyBrush, starPath);

                double fillRatio = Math.Clamp(active - i, 0.0, 1.0);
                if (fillRatio > 0)
                {
                    var clipRect = new RectangleF(x0, y0 - 1, (float)(starSize * fillRatio), starSize + 2);
                    var state = g.Save();
                    g.SetClip(clipRect);
                    g.FillPath(fillBrush, starPath);
                    g.Restore(state);
                }
                starPath.Dispose();
            }

            if (active > 0)
            {
                int labelX = 2 + 5 * starSize + 4 * gap + LogicalToDeviceUnits(8);
                string labelText = active.ToString("0.#", CultureInfo.InvariantCulture);
                using var font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                TextRenderer.DrawText(g, labelText, font, new Point(labelX, (Height - font.Height) / 2),
                    Color.FromArgb(220, 232, 240), TextFormatFlags.NoPadding);
            }
        }

        private static GraphicsPath CreateStarPath(float x, float y, float size)
        {
            float cx = x + size / 2f;
            float cy = y + size / 2f;
            float outerR = size * 0.48f;
            float innerR = outerR * 0.42f;
            var pts = new PointF[10];

            for (int i = 0; i < 10; i++)
            {
                double angle = -Math.PI / 2.0 + i * (Math.PI / 5.0);
                float r = (i % 2 == 0) ? outerR : innerR;
                pts[i] = new PointF(cx + (float)(Math.Cos(angle) * r), cy + (float)(Math.Sin(angle) * r));
            }

            var path = new GraphicsPath();
            path.AddPolygon(pts);
            return path;
        }
    }

    private sealed class TransparentReviewBox : Control
    {
        private readonly System.Windows.Forms.Timer _caretTimer;
        private int _caretIndex, _selectionStart;
        private bool _caretVisible = true, _isDragging;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Action<Graphics, Control>? BackdropPainter { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PlaceholderText { get; set; } = "";

        private int SelMin => Math.Min(_caretIndex, _selectionStart);
        private int SelMax => Math.Max(_caretIndex, _selectionStart);
        private bool HasSelection => _selectionStart != _caretIndex;

        [AllowNull]
        public override string Text
        {
            get => base.Text;
            set
            {
                string next = Normalize(value ?? "");
                if (base.Text == next) return;
                base.Text = next;
                _caretIndex = _selectionStart = Math.Clamp(_caretIndex, 0, base.Text.Length);
                _caretVisible = true;
                Invalidate();
            }
        }

        public TransparentReviewBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.IBeam;
            _caretTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _caretTimer.Tick += (_, _) => { if (Focused) { _caretVisible = !_caretVisible; Invalidate(); } };
            Disposed += (_, _) => _caretTimer.Dispose();
        }

        private static string Normalize(string? s) => (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n');

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); _caretVisible = true; _caretTimer.Start(); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); _isDragging = _caretVisible = false; _caretTimer.Stop(); Invalidate(); }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            return k is Keys.Enter or Keys.Tab or Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.A
                   || base.IsInputKey(keyData);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            _isDragging = true;
            _caretIndex = GetCharIndexFromPoint(e.Location);
            if ((ModifierKeys & Keys.Shift) == 0) _selectionStart = _caretIndex;
            _caretVisible = true;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (_isDragging) { _caretIndex = GetCharIndexFromPoint(e.Location); _caretVisible = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _isDragging = false; }

        private void ApplyChange(string nextText, int caret)
        {
            base.Text = Normalize(nextText);
            _caretIndex = _selectionStart = Math.Clamp(caret, 0, base.Text.Length);
            _caretVisible = true;
            OnTextChanged(EventArgs.Empty);
            Invalidate();
        }

        private bool DeleteSelection()
        {
            if (!HasSelection) return false;
            ApplyChange(Text.Remove(SelMin, SelMax - SelMin), SelMin);
            return true;
        }

        private void MoveCaret(int idx, bool extend)
        {
            _caretIndex = Math.Clamp(idx, 0, Text.Length);
            if (!extend) _selectionStart = _caretIndex;
            _caretVisible = true;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            string cur = Text;
            _caretIndex = Math.Clamp(_caretIndex, 0, cur.Length);
            bool shift = e.Shift, ctrl = e.Control;

            if (ctrl && e.KeyCode == Keys.A)
            {
                _selectionStart = 0;
                _caretIndex = cur.Length;
                _caretVisible = true;
                Invalidate();
                e.Handled = e.SuppressKeyPress = true;
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Left: MoveCaret(_caretIndex > 0 ? _caretIndex - 1 : 0, shift); break;
                case Keys.Right: MoveCaret(_caretIndex < cur.Length ? _caretIndex + 1 : cur.Length, shift); break;
                case Keys.Home: MoveCaret(cur.LastIndexOf('\n', Math.Max(0, _caretIndex - 1)) + 1, shift); break;
                case Keys.End:
                    int nl = cur.IndexOf('\n', _caretIndex);
                    MoveCaret(nl >= 0 ? nl : cur.Length, shift);
                    break;
                case Keys.Back:
                    if (!DeleteSelection())
                    {
                        if (ctrl)
                        {
                            int w = _caretIndex;
                            while (w > 0 && (char.IsWhiteSpace(cur[w - 1]) || cur[w - 1] == '\n')) w--;
                            while (w > 0 && !char.IsWhiteSpace(cur[w - 1]) && cur[w - 1] != '\n') w--;
                            if (w < _caretIndex) ApplyChange(cur.Remove(w, _caretIndex - w), w);
                        }
                        else if (_caretIndex > 0) ApplyChange(cur.Remove(_caretIndex - 1, 1), _caretIndex - 1);
                    }
                    break;
                case Keys.Delete:
                    if (!DeleteSelection() && _caretIndex < cur.Length) ApplyChange(cur.Remove(_caretIndex, 1), _caretIndex);
                    break;
                case Keys.Enter:
                    if (HasSelection) { DeleteSelection(); cur = Text; }
                    ApplyChange(cur.Insert(_caretIndex, "\n"), _caretIndex + 1);
                    break;
                default: return;
            }
            e.Handled = e.SuppressKeyPress = true;
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if ((ModifierKeys & Keys.Control) == Keys.Control || (char.IsControl(e.KeyChar) && e.KeyChar != '\t')) return;
            if (HasSelection) DeleteSelection();
            string cur = Text;
            _caretIndex = Math.Clamp(_caretIndex, 0, cur.Length);
            string ins = e.KeyChar == '\t' ? "    " : e.KeyChar.ToString();
            ApplyChange(cur.Insert(_caretIndex, ins), _caretIndex + ins.Length);
            e.Handled = true;
        }

        private int GetCharIndexFromPoint(Point pt)
        {
            string text = Text;
            if (string.IsNullOrEmpty(text)) return 0;

            using var g = CreateGraphics();
            var lines = SplitWrappedLines(g, text, Math.Max(20, Width - 20));
            int lh = Math.Max(16, (int)Math.Ceiling(Font.GetHeight(g)));
            int row = Math.Clamp((pt.Y - 8) / lh, 0, lines.Count - 1);
            var line = lines[row];
            int best = line.StartIndex;
            float bestDist = float.MaxValue;

            for (int i = 0; i <= line.Text.Length; i++)
            {
                int w = TextRenderer.MeasureText(g, line.Text[..i], Font, new Size(int.MaxValue, lh), TextFormatFlags.NoPadding).Width;
                float d = Math.Abs(10 + w - pt.X);
                if (d < bestDist) { bestDist = d; best = line.StartIndex + i; }
            }
            return Math.Clamp(best, 0, text.Length);
        }

        private List<(string Text, int StartIndex)> SplitWrappedLines(Graphics g, string text, int maxWidth)
        {
            var result = new List<(string Text, int StartIndex)>();
            int lineStart = 0;
            while (lineStart <= text.Length)
            {
                int nl = text.IndexOf('\n', lineStart);
                string raw = nl >= 0 ? text[lineStart..nl] : text[lineStart..];
                if (raw.Length == 0) result.Add(("", lineStart));
                else
                {
                    int idx = 0;
                    while (idx < raw.Length)
                    {
                        int take = 1;
                        while (idx + take < raw.Length &&
                               TextRenderer.MeasureText(g, raw[idx..(idx + take + 1)], Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width <= maxWidth)
                            take++;
                        result.Add((raw[idx..(idx + take)], lineStart + idx));
                        idx += take;
                    }
                }
                if (nl < 0) break;
                lineStart = nl + 1;
            }
            return result;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            if (BackdropPainter is not null) BackdropPainter(g, this);
            else g.Clear(Color.FromArgb(18, 22, 28));

            var rect = ClientRectangle;
            if (rect.Width <= 2 || rect.Height <= 2) return;

            var inner = new Rectangle(0, 0, rect.Width - 1, rect.Height - 1);
            using var glass = new SolidBrush(Color.FromArgb(145, 16, 21, 28));
            using var border = new Pen(Focused ? HoverBorderColor : Color.FromArgb(115, 145, 165), Focused ? 1.5f : 1f);
            g.FillRectangle(glass, inner);
            g.DrawRectangle(border, inner);

            const int padX = 10, padY = 8;
            int lh = Math.Max(16, (int)Math.Ceiling(Font.GetHeight(g)));
            int maxW = Math.Max(20, rect.Width - padX * 2);

            string text = Text;
            if (string.IsNullOrEmpty(text) && !Focused && !string.IsNullOrEmpty(PlaceholderText))
            {
                TextRenderer.DrawText(g, PlaceholderText, Font, new Rectangle(padX, padY, maxW, Math.Max(lh, rect.Height - padY * 2)),
                    Color.FromArgb(185, 200, 212), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                return;
            }

            var lines = SplitWrappedLines(g, text ?? "", maxW);
            int caretIdx = Math.Clamp(_caretIndex, 0, (text ?? "").Length);
            int caretX = padX, caretY = padY;
            bool caretPlaced = false;
            using var selBrush = new SolidBrush(Color.FromArgb(110, 72, 145, 220));

            for (int r = 0; r < lines.Count; r++)
            {
                var line = lines[r];
                int y = padY + r * lh;
                if (y + lh > rect.Height - 4) break;

                int start = line.StartIndex, end = start + line.Text.Length;
                if (HasSelection && SelMax > start && SelMin < end)
                {
                    int s0 = Math.Clamp(SelMin - start, 0, line.Text.Length);
                    int s1 = Math.Clamp(SelMax - start, 0, line.Text.Length);
                    int x0 = padX + (s0 > 0 ? TextRenderer.MeasureText(g, line.Text[..s0], Font, new Size(int.MaxValue, lh), TextFormatFlags.NoPadding).Width : 0);
                    int x1 = padX + (s1 > 0 ? TextRenderer.MeasureText(g, line.Text[..s1], Font, new Size(int.MaxValue, lh), TextFormatFlags.NoPadding).Width : 0);
                    if (x1 > x0) g.FillRectangle(selBrush, x0, y, Math.Max(2, x1 - x0), lh);
                }

                if (!string.IsNullOrEmpty(line.Text))
                    TextRenderer.DrawText(g, line.Text, Font, new Point(padX, y), ForeColor, TextFormatFlags.NoPadding);

                if (!caretPlaced && caretIdx >= start && (caretIdx <= end || r == lines.Count - 1))
                {
                    int local = Math.Clamp(caretIdx - start, 0, line.Text.Length);
                    int pw = local > 0 ? TextRenderer.MeasureText(g, line.Text[..local], Font, new Size(int.MaxValue, lh), TextFormatFlags.NoPadding).Width : 0;
                    caretX = padX + pw;
                    caretY = y;
                    caretPlaced = true;
                }
            }

            if (Focused && _caretVisible && caretY + lh <= rect.Height - 2)
            {
                using var caretPen = new Pen(Color.White, 1.5f);
                g.DrawLine(caretPen, caretX, caretY, caretX, caretY + lh - 2);
            }
        }
    }
}