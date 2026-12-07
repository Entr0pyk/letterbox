using MySql.Data.MySqlClient;
using System.Drawing.Drawing2D;
using System.Text.Json;
using static LetterBox.FilmUi;

namespace LetterBox;

public partial class Main : Form
{
    private static List<Film>? _startupRandomSixFilms;
    private static readonly object _startupLock = new();

    internal bool LoggedOut { get; private set; }
    private readonly FilmArchive archive;
    private Control active;
    private FilmList? selectedList;
    private Profile? currentProfile;
    private TmdbGenre? selectedGenre;
    private Film? inspectedFilm;
    private FilmList? inspectedFilmList;
    private Control? previousActiveBeforeDetail;
    private readonly Button btnGenres;
    private readonly ToolStripDropDownMenu genresDropDown;

    private bool _inlineListBuilderOpen;
    private FilmList? _editingList;
    private string _draftListName = "";
    private string _draftListDescription = "";
    private readonly List<Film> _draftListFilms = [];
    private readonly Dictionary<int, string> _draftFilmNotes = [];
    private readonly Dictionary<int, string> _listDescriptions = [];
    private readonly Dictionary<int, Dictionary<int, string>> _listItemNotes = [];
    private readonly HashSet<int> _likedFilmIds = [];

    private bool _inlineFilmPickerOpen;
    private FilmList? _pickerTargetList;
    private bool _pickerAddingToDraftList;
    private CancellationTokenSource? _pickerCts;

    public Main() : this(0)
    {
    }

    public Main(int userId)
    {
        InitializeComponent();
        if (File.Exists("letterbox.ico"))
            Icon = new Icon("letterbox.ico");

        btnGenres = new Button
        {
            BackColor = panel1.BackColor,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.WhiteSmoke,
            Size = new Size(LogicalToDeviceUnits(105), btnMyList.Height),
            Location = new Point(btnMyList.Right + LogicalToDeviceUnits(8), btnMyList.Top),
            Text = "Türler ▾",
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        btnGenres.FlatAppearance.BorderSize = 0;
        panel1.Controls.Add(btnGenres);

        genresDropDown = new ToolStripDropDownMenu
        {
            AutoClose = true,
            BackColor = Color.FromArgb(32, 38, 46),
            Padding = new Padding(4),
            ShowImageMargin = false,
            ShowCheckMargin = false
        };

        void AlignContent()
        {
            int inset = Math.Max(0, (ClientSize.Width - LogicalToDeviceUnits(1070)) / 2);
            navigationBar.Padding = page.Padding = new Padding(inset, 0, inset, 0);
        }
        ClientSizeChanged += (_, _) => AlignContent();
        DpiChanged += (_, _) => AlignContent();
        AlignContent();

        archive = new(userId);
        active = lblTitle;
        btnProfile.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        btnProfile.AutoEllipsis = true;
        btnProfile.TextAlign = ContentAlignment.MiddleLeft;

        using (var circle = new GraphicsPath())
        {
            circle.AddEllipse(menuAvatar.ClientRectangle);
            menuAvatar.Region = new Region(circle);
        }
        menuAvatar.Click += (_, _) => btnProfile.PerformClick();
        menuAvatar.Disposed += (_, _) => menuAvatar.Image?.Dispose();
        menuAvatar.BringToFront();

        panel1.SizeChanged += (_, _) => LayoutProfileButton();
        btnProfile.TextChanged += (_, _) => LayoutProfileButton();
        btnProfile.FontChanged += (_, _) => LayoutProfileButton();
        LayoutProfileButton();
        btnProfile.AccessibleName = "Profilim";

        lblTitle.Cursor = Cursors.Hand;
        lblTitle.Click += (_, _) => Navigate(() =>
        {
            active = lblTitle;
            selectedList = null;
            selectedGenre = null;
            inspectedFilm = null;
            inspectedFilmList = null;
            previousActiveBeforeDetail = null;
        });

        Load += (_, _) =>
        {
            int frameWidth = Width - ClientSize.Width;
            MinimumSize = new Size(btnGenres.Right + btnProfile.Width + frameWidth + 64, 460);
            LayoutProfileButton();
        };

        foreach (var button in new[] { btnMyFilms, btnMyList, btnProfile })
        {
            button.Click += (_, _) => Navigate(() =>
            {
                active = button;
                selectedList = null;
                selectedGenre = null;
                inspectedFilm = null;
                inspectedFilmList = null;
                previousActiveBeforeDetail = null;
            });
        }

        btnGenres.MouseEnter += async (_, _) => await ShowGenresMenuAsync();
        btnGenres.Click += async (_, _) => await ShowGenresMenuAsync();
        btnGenres.MouseLeave += (_, _) => CloseGenresIfOutside();
        genresDropDown.MouseLeave += (_, _) => CloseGenresIfOutside();

        FormClosed += (_, _) => CancelPickerToken();
        Disposed += (_, _) => CancelPickerToken();
        Shown += (_, _) => RefreshPage();
    }

    private void Navigate(Action stateChange) => ResetInlineModes(() =>
    {
        stateChange();
        RefreshPage();
    });

    private void CloseGenresIfOutside()
    {
        var btnRect = btnGenres.RectangleToScreen(btnGenres.ClientRectangle);
        var menuRect = genresDropDown.Visible ? genresDropDown.Bounds : Rectangle.Empty;
        if (!btnRect.Contains(Cursor.Position) && !menuRect.Contains(Cursor.Position))
            genresDropDown.Close();
    }

    private void CancelPickerToken()
    {
        if (_pickerCts is null) return;
        try { _pickerCts.Cancel(); } catch { }
        _pickerCts.Dispose();
        _pickerCts = null;
    }

    private void ResetInlineModes(Action? after = null)
    {
        CancelPickerToken();
        _inlineListBuilderOpen = false;
        _editingList = null;
        _draftListName = "";
        _draftListDescription = "";
        _draftListFilms.Clear();
        _draftFilmNotes.Clear();
        _inlineFilmPickerOpen = false;
        _pickerTargetList = null;
        _pickerAddingToDraftList = false;
        after?.Invoke();
    }

    private static string FormatStarRating(double rating)
    {
        if (rating <= 0) return "";
        double clamped = Math.Clamp(Math.Round(rating * 2.0) / 2.0, 0.5, 5.0);
        int fullStars = (int)Math.Floor(clamped);
        bool hasHalf = (clamped - fullStars) >= 0.5;
        return new string('★', fullStars) + (hasHalf ? "½" : "");
    }

    private Dictionary<int, double> GetUserFilmRatings()
    {
        var map = new Dictionary<int, double>();
        foreach (var entry in archive.Movies())
        {
            if (entry.Rating > 0)
                map[entry.Film.Id] = entry.Rating;
        }
        return map;
    }

    private void WireDetailSaveReturn(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (c is Button btn && btn.Text.Contains("kaydet", StringComparison.OrdinalIgnoreCase))
            {
                btn.Click += (_, _) =>
                {
                    if (inspectedFilm is not null)
                        BeginInvoke(() => { if (!IsDisposed && inspectedFilm is not null) CloseFilmInline(); });
                };
            }
            if (c.HasChildren)
                WireDetailSaveReturn(c);
        }
    }

    private void RefreshPage()
    {
        page.SuspendLayout();
        try
        {
            ClearPage();
            Control navHighlight = active == btnGenres && inspectedFilm is not null && previousActiveBeforeDetail is not null
                ? previousActiveBeforeDetail
                : active;

            foreach (var button in new[] { btnMyFilms, btnMyList, btnProfile })
            {
                button.BackColor = button == navHighlight ? Surface : panel1.BackColor;
                button.ForeColor = button == navHighlight ? Accent : Color.WhiteSmoke;
            }
            bool genreActive = navHighlight == btnGenres;
            btnGenres.BackColor = genreActive ? Surface : panel1.BackColor;
            btnGenres.ForeColor = genreActive ? Accent : Color.WhiteSmoke;

            if (currentProfile is null)
            {
                var account = archive.Account();
                RefreshMenuAvatar();
                currentProfile = account;
            }
            if (!string.IsNullOrWhiteSpace(currentProfile.Name))
                btnProfile.Text = currentProfile.Name;

            if (inspectedFilm is not null)
            {
                Text = $"LetterBox • {inspectedFilm.Title}";
                var detailView = ShowView<FilmDetailView>();
                detailView.BackRequested += CloseFilmInline;
                detailView.Bind(inspectedFilm, inspectedFilmList, archive);
                WireDetailSaveReturn(detailView);
            }
            else if (active == lblTitle)
            {
                Text = "LetterBox • Ana Sayfa";
                HomePage();
            }
            else if (active == btnGenres && selectedGenre is not null)
            {
                Text = $"LetterBox • {selectedGenre.Name}";
                GenreMoviesPage(selectedGenre);
            }
            else if (active == btnProfile)
            {
                Text = "LetterBox • Profilim";
                ProfilePage();
            }
            else if (active == btnMyList)
            {
                Text = "LetterBox • Listelerim";
                ListsPage();
            }
            else
            {
                Text = "LetterBox • Filmlerim";
                MoviesPage();
            }
        }
        catch (MySqlException)
        {
            ClearPage();
            var error = ShowView<ErrorView>();
            error.retry.Click += (_, _) => RefreshPage();
        }
        finally
        {
            page.ResumeLayout();
        }
    }

    private void ClearPage()
    {
        while (page.Controls.Count > 0)
            page.Controls[0].Dispose();
    }

    private T ShowView<T>() where T : UserControl, new()
    {
        var view = new T { Dock = DockStyle.Fill };
        page.Controls.Add(view);
        return view;
    }

    private void OpenFilmInline(Film film, FilmList? list = null)
    {
        ResetInlineModes();
        previousActiveBeforeDetail = active;
        inspectedFilm = film;
        inspectedFilmList = list;
        active = btnGenres;
        RefreshPage();
    }

    private void CloseFilmInline()
    {
        inspectedFilm = null;
        inspectedFilmList = null;
        if (previousActiveBeforeDetail is not null)
        {
            active = previousActiveBeforeDetail;
            previousActiveBeforeDetail = null;
        }
        else if (selectedGenre is not null)
        {
            active = btnGenres;
        }
        else
        {
            active = lblTitle;
        }
        RefreshPage();
    }

    private async Task ShowGenresMenuAsync()
    {
        if (IsDisposed || btnGenres.IsDisposed) return;

        var genres = await Catalog.GetGenresAsync();
        if (IsDisposed || btnGenres.IsDisposed) return;

        genresDropDown.Items.Clear();
        if (genres.Count == 0)
        {
            genresDropDown.Items.Add(new ToolStripMenuItem("Türler yüklenemedi")
            {
                Enabled = false,
                ForeColor = Color.Silver
            });
        }
        else
        {
            foreach (var g in genres)
            {
                bool isCurrent = selectedGenre?.Id == g.Id;
                var item = new ToolStripMenuItem(g.Name)
                {
                    ForeColor = isCurrent ? HoverBorderColor : Color.WhiteSmoke,
                    BackColor = Color.FromArgb(32, 38, 46),
                    Font = new Font("Segoe UI", 9.5F, isCurrent ? FontStyle.Bold : FontStyle.Regular),
                    Padding = new Padding(10, 4, 16, 4)
                };
                item.Click += (_, _) => Navigate(() =>
                {
                    genresDropDown.Close();
                    selectedList = null;
                    inspectedFilm = null;
                    inspectedFilmList = null;
                    previousActiveBeforeDetail = null;
                    selectedGenre = g;
                    active = btnGenres;
                });
                genresDropDown.Items.Add(item);
            }
        }

        if (!genresDropDown.Visible)
            genresDropDown.Show(btnGenres, new Point(0, btnGenres.Height));
    }

    private Panel CreatePosterSlot(Film film, Action<Film> onOpen)
    {
        var slot = new Panel
        {
            BackColor = DefaultSlotColor,
            Cursor = Cursors.Hand
        };

        var poster = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(25, 30, 37),
            Cursor = Cursors.Hand
        };
        SetPoster(poster, film);

        var titleBar = new Label
        {
            Text = film.ToString(),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = DefaultCaptionBg,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        };

        void OnLeftClick(object? s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                onOpen(film);
        }

        slot.MouseDown += OnLeftClick;
        poster.MouseDown += OnLeftClick;
        titleBar.MouseDown += OnLeftClick;
        AttachSlotHover(slot, poster, titleBar);

        slot.Controls.Add(poster);
        slot.Controls.Add(titleBar);
        return slot;
    }

    private void GenreMoviesPage(TmdbGenre genre)
    {
        var host = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 14, 0, 24)
        };
        page.Controls.Add(host);

        var header = new Label
        {
            Text = $"{genre.Name} Türündeki Filmler",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(34),
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent
        };

        var status = new Label
        {
            Text = $"{genre.Name} türündeki filmler yükleniyor...",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(24),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
            ForeColor = Color.FromArgb(180, 192, 204),
            BackColor = Color.Transparent
        };

        var gridHost = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(320),
            BackColor = Color.Transparent,
            Margin = new Padding(0, 10, 0, 0)
        };

        host.Controls.Add(gridHost);
        host.Controls.Add(status);
        host.Controls.Add(header);
        gridHost.BringToFront();

        void LayoutSixColumnGrid()
        {
            if (gridHost.IsDisposed || gridHost.Controls.Count == 0) return;
            const int cols = 6;
            int gap = LogicalToDeviceUnits(10);
            int cardW = Math.Max(56, (gridHost.ClientSize.Width - gap * (cols - 1)) / cols);
            int captionH = LogicalToDeviceUnits(30);
            int posterH = Math.Max(85, (int)Math.Round(cardW * 1.5f));
            int cardH = posterH + captionH;
            int rowStride = cardH + gap;

            int totalItems = gridHost.Controls.Count;
            gridHost.Height = Math.Max(LogicalToDeviceUnits(140), ((totalItems + cols - 1) / cols) * rowStride);

            for (int i = 0; i < totalItems; i++)
            {
                if (gridHost.Controls[i] is Panel slot)
                {
                    slot.Location = new Point((i % cols) * (cardW + gap), (i / cols) * rowStride);
                    slot.Size = new Size(cardW, cardH);
                    foreach (Control child in slot.Controls)
                    {
                        if (child is Label lbl) { lbl.Location = new Point(0, posterH); lbl.Size = new Size(cardW, captionH); }
                        else if (child is PictureBox pb) { pb.Location = new Point(0, 0); pb.Size = new Size(cardW, posterH); }
                    }
                }
            }
        }

        gridHost.SizeChanged += (_, _) => LayoutSixColumnGrid();

        _ = Task.Run(async () =>
        {
            try
            {
                var collected = new List<Film>();
                var seenIds = new HashSet<int>();

                for (int p = 1; p <= 5; p++)
                {
                    string url = $"https://api.themoviedb.org/3/discover/movie?language=tr-TR&with_genres={genre.Id}&sort_by=popularity.desc&page={p}";
                    var pageFilms = await Catalog.FetchMoviesAsync(url);
                    if (pageFilms.Count == 0) break;
                    foreach (var f in pageFilms)
                        if (seenIds.Add(f.Id)) collected.Add(f);
                }

                if (IsDisposed || !IsHandleCreated || gridHost.IsDisposed) return;

                BeginInvoke(() =>
                {
                    if (gridHost.IsDisposed || inspectedFilm is not null || active != btnGenres || selectedGenre?.Id != genre.Id) return;
                    gridHost.SuspendLayout();
                    try
                    {
                        while (gridHost.Controls.Count > 0) gridHost.Controls[0].Dispose();
                        status.Text = $"{genre.Name} ({collected.Count} film) — Her satırda 6 film listeleniyor; tıklayınca detay sayfası açılır";
                        foreach (var film in collected)
                            gridHost.Controls.Add(CreatePosterSlot(film, f => OpenFilmInline(f)));
                    }
                    finally { gridHost.ResumeLayout(); }
                    LayoutSixColumnGrid();
                });
            }
            catch
            {
                if (!IsDisposed && IsHandleCreated && !status.IsDisposed)
                    BeginInvoke(() => status.Text = $"{genre.Name} türündeki filmler yüklenemedi.");
            }
        });
    }

    private void HomePage()
    {
        var view = ShowView<HomeView>();
        var movies = archive.Movies();
        var recommendations = archive.Recommendations();
        int index = 0;

        view.cards.Visible = false;
        if (view.cards.Parent != null)
        {
            foreach (Control ctrl in view.cards.Parent.Controls)
            {
                if (ctrl != view.cards && ctrl is Label lbl &&
                    (lbl.Text.Contains("eklediğim", StringComparison.OrdinalIgnoreCase) ||
                     (lbl.Text.Contains("film", StringComparison.OrdinalIgnoreCase) && !lbl.Text.Contains("Tür", StringComparison.OrdinalIgnoreCase))))
                    lbl.Visible = false;
            }
        }

        view.activity.Visible = false;
        if (view.activity.Parent != null)
        {
            foreach (Control ctrl in view.activity.Parent.Controls)
                if (ctrl != view.activity && ctrl is Label lbl && lbl.Text.Contains("etkinlik", StringComparison.OrdinalIgnoreCase))
                    lbl.Visible = false;
        }

        for (int i = view.Controls.Count - 1; i >= 0; i--)
        {
            if (view.Controls[i].Tag is "SixSection" or "GenresSection" or "LetterboxdFeaturesSection")
            {
                var old = view.Controls[i];
                view.Controls.RemoveAt(i);
                old.Dispose();
            }
        }

        var sixSection = new Panel
        {
            Tag = "SixSection",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(320),
            BackColor = Color.Transparent,
            Padding = new Padding(0, 6, 0, 12)
        };

        var sixHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(28),
            BackColor = Color.Transparent
        };

        var sixTitle = new Label
        {
            Text = "Popüler & Seçili Filmler",
            Dock = DockStyle.Left,
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent
        };

        var sixSubtitle = new Label
        {
            Text = "Detay sayfasını açmak için afişe tıkla",
            Dock = DockStyle.Right,
            AutoSize = true,
            Font = new Font("Segoe UI", 8.8F),
            ForeColor = Color.FromArgb(145, 162, 180),
            BackColor = Color.Transparent
        };
        sixHeader.Controls.AddRange([sixTitle, sixSubtitle]);

        var sixRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        sixSection.Controls.Add(sixRow);
        sixSection.Controls.Add(sixHeader);

        var featuresSection = new Panel
        {
            Tag = "LetterboxdFeaturesSection",
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 14)
        };

        var featuresHeading = new Label
        {
            Text = "LETTERBOXD TARZI HIZLI KEŞİF",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(22),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(135, 150, 166),
            BackColor = Color.Transparent
        };

        var featureCardsGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 4, 0, 0)
        };
        for (int c = 0; c < 3; c++)
            featureCardsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
        for (int r = 0; r < 2; r++)
            featureCardsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        (string Icon, string Title, string Desc, Action OnClick)[] quickItems =
        [
            ("★", "Filmlerini Puanla", "İzlediğin filmlere yıldız ver ve arşivini yönet.", () => Navigate(() => active = btnMyFilms)),
            ("♥", "Beğendiklerini Tut", "Favori ve beğendiğin filmleri hızla takip et.", () => Navigate(() => active = btnMyFilms)),
            ("☰", "Özel Listeler Kur", "Tematik listeler oluştur ve filmlere not ekle.", () => Navigate(() => active = btnMyList)),
            ("▾", "Türlere Göre Gez", "TMDB türlerinden popüler filmleri keşfet.", async () => await ShowGenresMenuAsync()),
            ("✎", "İnceleme & Aktivite", "Yazdığın yorumları ve son hareketlerini gör.", () => Navigate(() => active = btnProfile)),
            ("✦", "Profil & Favoriler", "İlk 4 favori filmini ve profilini düzenle.", () => Navigate(() => active = btnProfile))
        ];

        for (int i = 0; i < quickItems.Length; i++)
        {
            var item = quickItems[i];
            var box = new Panel
            {
                BackColor = Color.FromArgb(24, 29, 36),
                Margin = new Padding(0, 0, i % 3 < 2 ? 8 : 0, 8),
                Padding = new Padding(12, 10, 12, 10),
                Height = LogicalToDeviceUnits(74),
                Dock = DockStyle.Top,
                Cursor = Cursors.Hand
            };

            var lblTop = new Label
            {
                Text = $"{item.Icon}  {item.Title}",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = LogicalToDeviceUnits(22),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            var lblSub = new Label
            {
                Text = item.Desc,
                ForeColor = Color.FromArgb(165, 180, 196),
                Font = new Font("Segoe UI", 8.5F),
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            void Trigger(object? _, EventArgs __) => item.OnClick();
            box.Click += Trigger;
            lblTop.Click += Trigger;
            lblSub.Click += Trigger;

            box.MouseEnter += (_, _) => box.BackColor = Color.FromArgb(32, 39, 49);
            box.MouseLeave += (_, _) =>
            {
                if (!box.ClientRectangle.Contains(box.PointToClient(Cursor.Position)))
                    box.BackColor = Color.FromArgb(24, 29, 36);
            };

            box.Controls.Add(lblSub);
            box.Controls.Add(lblTop);
            featureCardsGrid.Controls.Add(box, i % 3, i / 3);
        }

        featuresSection.Controls.Add(featureCardsGrid);
        featuresSection.Controls.Add(featuresHeading);

        view.Controls.Add(featuresSection);
        view.Controls.Add(sixSection);
        sixSection.BringToFront();
        featuresSection.BringToFront();

        void FitSixRow()
        {
            if (sixRow.IsDisposed || sixRow.Controls.Count == 0) return;
            int count = sixRow.Controls.Count;
            int gap = LogicalToDeviceUnits(10);
            int cardW = Math.Max(60, (sixRow.ClientSize.Width - gap * Math.Max(0, count - 1)) / count);
            int captionH = LogicalToDeviceUnits(30);
            int posterH = Math.Max(90, (int)Math.Round(cardW * 1.5f));
            int cardH = posterH + captionH;

            sixRow.Height = cardH;
            sixSection.Height = cardH + sixHeader.Height + sixSection.Padding.Vertical + LogicalToDeviceUnits(6);

            for (int i = 0; i < count; i++)
            {
                if (sixRow.Controls[i] is Panel slot)
                {
                    slot.Location = new Point(i * (cardW + gap), 0);
                    slot.Size = new Size(cardW, cardH);
                    foreach (Control child in slot.Controls)
                    {
                        if (child is Label lbl) { lbl.Location = new Point(0, posterH); lbl.Size = new Size(cardW, captionH); }
                        else if (child is PictureBox pb) { pb.Location = new Point(0, 0); pb.Size = new Size(cardW, posterH); }
                    }
                }
            }
        }

        void RenderSixCards(List<Film> filmsToRender)
        {
            if (IsDisposed || sixRow.IsDisposed) return;
            sixRow.SuspendLayout();
            try
            {
                while (sixRow.Controls.Count > 0) sixRow.Controls[0].Dispose();
                for (int i = 0; i < Math.Min(6, filmsToRender.Count); i++)
                    sixRow.Controls.Add(CreatePosterSlot(filmsToRender[i], f => OpenFilmInline(f)));
            }
            finally { sixRow.ResumeLayout(); }
            FitSixRow();
        }

        List<Film>? existingStartupFilms;
        lock (_startupLock) { existingStartupFilms = _startupRandomSixFilms; }

        if (existingStartupFilms is { Count: > 0 })
            RenderSixCards(existingStartupFilms);
        else
        {
            if (movies.Count > 0)
                RenderSixCards(movies.OrderBy(_ => Random.Shared.Next()).Take(6).Select(e => e.Film).ToList());

            _ = EnsureStartupSixFilmsAsync(films =>
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(() =>
                {
                    if (inspectedFilm is null && active == lblTitle && !sixRow.IsDisposed)
                        RenderSixCards(films);
                });
            });
        }

        void FitColumns()
        {
            int width = Math.Max(200, view.content.ClientSize.Width - view.content.Padding.Horizontal - 24);
            int communityWidth = view.community.PreferredSize.Width;
            bool wide = width >= communityWidth + LogicalToDeviceUnits(340);
            view.columns.FlowDirection = wide ? FlowDirection.LeftToRight : FlowDirection.TopDown;
            view.columns.WrapContents = false;
            int recentWidth = wide ? width - communityWidth - 16 : width - 6;
            view.columns.MaximumSize = new Size(width, 0);
            view.cards.MinimumSize = view.cards.MaximumSize = new Size(Math.Max(170, recentWidth - 12), 0);
            FitSixRow();
        }

        bool hasReviews = recommendations.Count > 0;
        view.emptyFeed.Visible = !hasReviews;
        view.card.Visible = view.navigation.Visible = hasReviews;
        if (hasReviews)
        {
            void RenderCard()
            {
                var item = recommendations[index];
                SetPoster(view.poster, item.Film);
                string score = item.Rating > 0 ? $"  •  {FormatStarRating(item.Rating)} ({item.Rating}/5)" : "";
                view.filmTitle.Text = $"{item.Film}{score}";
                view.author.Text = $"Öneren: {item.UserName}";
                view.comment.Text = string.IsNullOrWhiteSpace(item.Review)
                    ? "Yorum yazılmamış, sadece puan verildi." : item.Review;
                view.counter.Text = $"{index + 1} / {recommendations.Count}";
                view.previous.Enabled = index > 0;
                view.next.Enabled = index + 1 < recommendations.Count;
            }
            void OpenFilm(object? sender, EventArgs args) => OpenFilmInline(recommendations[index].Film);
            view.poster.Click += OpenFilm;
            view.filmTitle.Click += OpenFilm;
            view.previous.Click += (_, _) => { index--; RenderCard(); };
            view.next.Click += (_, _) => { index++; RenderCard(); };
            RenderCard();
        }

        FitColumns();
        view.content.SizeChanged += (_, _) => FitColumns();
        sixRow.SizeChanged += (_, _) => FitSixRow();
    }

    private async Task EnsureStartupSixFilmsAsync(Action<List<Film>> onReady)
    {
        lock (_startupLock)
        {
            if (_startupRandomSixFilms is { Count: > 0 }) { onReady(_startupRandomSixFilms); return; }
        }
        try
        {
            var films = await Catalog.FetchMoviesAsync($"https://api.themoviedb.org/3/movie/popular?language=tr-TR&page={Random.Shared.Next(1, 20)}");
            if (films.Count < 6) return;
            var picked = films.OrderBy(_ => Random.Shared.Next()).Take(6).ToList();
            lock (_startupLock) { _startupRandomSixFilms ??= picked; picked = _startupRandomSixFilms; }
            onReady(picked);
        }
        catch { }
    }

    private void Edit(Action action)
    {
        try
        {
            action();
            RefreshPage();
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

    private void MoviesPage()
    {
        var view = ShowView<MoviesView>();
        var entries = archive.Movies();
        view.heading.Text += $" ({entries.Count})";
        view.addFilm.Click += (_, _) => OpenInlineFilmPicker(view.cards.Parent ?? view, null, addingToDraftList: false);
        Grid(
            view.cards,
            entries.Select(e => e.Film),
            "Henüz film eklemedin.",
            f => OpenFilmInline(f, null),
            showUserRatings: true,
            showFilmActions: true);

        if (_inlineFilmPickerOpen && !_pickerAddingToDraftList && _pickerTargetList is null)
            AttachInlineFilmPicker(view.cards.Parent ?? view, null, addingToDraftList: false);
    }

    private void Grid(
        FlowLayoutPanel host,
        IEnumerable<Film> movies,
        string empty,
        Action<Film> open,
        bool fitToPage = true,
        bool showUserRatings = false,
        bool showFilmActions = false)
    {
        var viewport = host.Parent!;
        var ratingsByFilmId = showUserRatings ? GetUserFilmRatings() : null;

        void Fit() => host.MinimumSize = host.MaximumSize = new Size(Math.Max(160, viewport.ClientSize.Width - viewport.Padding.Horizontal - host.Margin.Horizontal - SystemInformation.VerticalScrollBarWidth), 0);
        void OnResize(object? sender, EventArgs e) => Fit();
        if (fitToPage)
        {
            Fit();
            viewport.Resize += OnResize;
            host.Disposed += (_, _) => viewport.Resize -= OnResize;
        }

        foreach (var film in movies)
        {
            var card = new FilmCard { Margin = new Padding(4, 5, 10, 10) };
            SetPoster(card.poster, film);
            card.openFilm.Text = film.ToString();
            card.openFilm.Click += (_, _) => open(film);
            card.poster.Click += (_, _) => open(film);
            card.ratingLabel.Click += (_, _) => open(film);
            AttachCardHover(card);

            double currentRating = ratingsByFilmId is not null && ratingsByFilmId.TryGetValue(film.Id, out double r) ? r : 0;
            if (currentRating > 0)
            {
                card.ratingLabel.Text = FormatStarRating(currentRating);
                card.ratingLabel.Visible = true;
            }

            if (showFilmActions)
            {
                void SetMoreVisible(bool visible)
                {
                    if (!card.IsDisposed && !card.moreButton.IsDisposed)
                        card.moreButton.Visible = visible;
                }

                card.MouseEnter += (_, _) => SetMoreVisible(true);
                card.poster.MouseEnter += (_, _) => SetMoreVisible(true);
                card.openFilm.MouseEnter += (_, _) => SetMoreVisible(true);
                card.ratingLabel.MouseEnter += (_, _) => SetMoreVisible(true);
                card.moreButton.MouseEnter += (_, _) => SetMoreVisible(true);

                void OnLeave(object? _, EventArgs __)
                {
                    var pt = card.PointToClient(Cursor.Position);
                    if (!card.ClientRectangle.Contains(pt))
                        SetMoreVisible(false);
                }

                card.MouseLeave += OnLeave;
                card.poster.MouseLeave += OnLeave;
                card.openFilm.MouseLeave += OnLeave;
                card.moreButton.MouseLeave += OnLeave;

                card.moreButton.Click += (_, _) => ShowFilmCardMenu(card, film, currentRating);
            }

            if (string.IsNullOrEmpty(film.Poster))
            {
                var year = Caption(film.Year, 20);
                year.ForeColor = Accent;
                year.Location = new Point(10, 65);
                year.Click += (_, _) => open(film);
                card.poster.Controls.Add(year);
            }
            host.Controls.Add(card);
        }
        if (host.Controls.Count == 0)
            host.Controls.Add(Caption(empty));
    }

    private void ShowFilmCardMenu(FilmCard card, Film film, double currentRating)
    {
        var menu = new ContextMenuStrip
        {
            BackColor = Color.FromArgb(30, 36, 44),
            ForeColor = Color.WhiteSmoke,
            ShowImageMargin = false
        };

        menu.Items.Add(new ToolStripMenuItem(currentRating > 0 ? $"Puan: {FormatStarRating(currentRating)}" : "Puan ver")
        {
            Enabled = false
        });

        for (int star = 1; star <= 5; star++)
        {
            int chosenStar = star;
            bool isSelected = currentRating >= chosenStar;
            var starItem = new ToolStripMenuItem($"{new string('★', chosenStar)}  ({chosenStar}/5)")
            {
                ForeColor = isSelected ? Color.FromArgb(0, 224, 84) : Color.WhiteSmoke,
                Font = new Font("Segoe UI", 9F, isSelected ? FontStyle.Bold : FontStyle.Regular)
            };
            starItem.Click += (_, _) => Edit(() =>
            {
                RefreshPage();
            });
            menu.Items.Add(starItem);
        }

        menu.Items.Add(new ToolStripSeparator());

        bool isLiked = _likedFilmIds.Contains(film.Id);
        var likeItem = new ToolStripMenuItem(isLiked ? "♥  Liked" : "♡  Like")
        {
            ForeColor = isLiked ? Color.FromArgb(255, 90, 95) : Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5F, isLiked ? FontStyle.Bold : FontStyle.Regular)
        };
        likeItem.Click += (_, _) =>
        {
            if (!_likedFilmIds.Add(film.Id))
                _likedFilmIds.Remove(film.Id);
            RefreshPage();
        };
        menu.Items.Add(likeItem);

        var removeItem = new ToolStripMenuItem("Filmlerim'den kaldır")
        {
            ForeColor = Color.FromArgb(245, 130, 130)
        };
        removeItem.Click += (_, _) => Edit(() =>
        {
            archive.Remove(film, null);
            _likedFilmIds.Remove(film.Id);
        });
        menu.Items.Add(removeItem);

        menu.Show(card.moreButton, new Point(0, card.moreButton.Height));
    }

    private Panel CreateScrollHost()
    {
        var host = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 14, 0, 24)
        };
        page.Controls.Add(host);
        return host;
    }

    private void ListsPage()
    {
        if (_inlineListBuilderOpen)
        {
            AttachInlineListBuilder(CreateScrollHost(), _editingList);
            return;
        }

        if (selectedList is FilmList list)
        {
            RenderSelectedListPage(list);
            return;
        }

        RenderListsOverviewPage();
    }

    private void RenderSelectedListPage(FilmList list)
    {
        var ratingsByFilmId = GetUserFilmRatings();
        var listFilms = archive.InList(list.Id);
        _listItemNotes.TryGetValue(list.Id, out var notesForList);

        var host = CreateScrollHost();
        var container = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(18),
            Margin = new Padding(0, 4, 0, 16)
        };

        var topBar = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(38), BackColor = Color.Transparent };

        var btnBack = new Button
        {
            Text = "← Listelerim",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 36, 44),
            ForeColor = Color.WhiteSmoke,
            Size = new Size(LogicalToDeviceUnits(104), LogicalToDeviceUnits(30)),
            Location = new Point(0, 4),
            Cursor = Cursors.Hand
        };
        btnBack.FlatAppearance.BorderSize = 1;
        btnBack.FlatAppearance.BorderColor = Color.FromArgb(72, 86, 102);
        btnBack.Click += (_, _) => Navigate(() => selectedList = null);

        var lblListHeading = new Label
        {
            Text = list.Name,
            Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(btnBack.Right + 12, 6)
        };

        var rightActions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            BackColor = Color.Transparent,
            Height = LogicalToDeviceUnits(32)
        };

        var btnDeleteList = new Button
        {
            Text = "Sil",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(52, 28, 32),
            ForeColor = Color.FromArgb(245, 140, 140),
            Size = new Size(LogicalToDeviceUnits(62), LogicalToDeviceUnits(28)),
            Margin = new Padding(6, 2, 0, 0),
            Cursor = Cursors.Hand
        };
        btnDeleteList.FlatAppearance.BorderSize = 1;
        btnDeleteList.FlatAppearance.BorderColor = Color.FromArgb(115, 55, 62);
        btnDeleteList.Click += (_, _) => Edit(() =>
        {
            if (MessageBox.Show(this, $"{list.Name} listesi silinsin mi?", "Listeyi sil", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                archive.DeleteList(list);
                _listDescriptions.Remove(list.Id);
                _listItemNotes.Remove(list.Id);
                selectedList = null;
                ResetInlineModes();
            }
        });

        var btnEditList = new Button
        {
            Text = "Düzenle",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 42, 52),
            ForeColor = Color.WhiteSmoke,
            Size = new Size(LogicalToDeviceUnits(82), LogicalToDeviceUnits(28)),
            Margin = new Padding(6, 2, 0, 0),
            Cursor = Cursors.Hand
        };
        btnEditList.FlatAppearance.BorderSize = 1;
        btnEditList.FlatAppearance.BorderColor = Color.FromArgb(72, 92, 110);
        btnEditList.Click += (_, _) => OpenInlineListBuilder(list, prefillFilms: true);

        var btnAddFilmToList = new Button
        {
            Text = "+ Film ekle",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 176, 32),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Size = new Size(LogicalToDeviceUnits(98), LogicalToDeviceUnits(28)),
            Margin = new Padding(0, 2, 0, 0),
            Cursor = Cursors.Hand
        };
        btnAddFilmToList.FlatAppearance.BorderSize = 0;
        btnAddFilmToList.Click += (_, _) => OpenInlineFilmPicker(container, list, addingToDraftList: false);

        rightActions.Controls.AddRange([btnDeleteList, btnEditList, btnAddFilmToList]);
        topBar.SizeChanged += (_, _) => rightActions.Location = new Point(Math.Max(0, topBar.ClientSize.Width - rightActions.PreferredSize.Width), 2);
        rightActions.Location = new Point(Math.Max(0, topBar.ClientSize.Width - rightActions.PreferredSize.Width), 2);
        topBar.Controls.AddRange([btnBack, lblListHeading, rightActions]);

        var lblMeta = new Label
        {
            Text = $"{listFilms.Count} film",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(22),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(145, 162, 180),
            BackColor = Color.Transparent,
            Margin = new Padding(0, 6, 0, 0)
        };

        bool hasListDesc = _listDescriptions.TryGetValue(list.Id, out var descText) && !string.IsNullOrWhiteSpace(descText);
        var lblDesc = new Label
        {
            Text = hasListDesc ? descText! : "",
            Visible = hasListDesc,
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(205, 218, 230),
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 8)
        };

        var pickerHost = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 6, 0, 10) };
        var rowsPanel = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 6, 0, 0) };

        if (listFilms.Count == 0)
        {
            var emptyRow = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(56), BackColor = Color.FromArgb(24, 29, 36), Padding = new Padding(14, 0, 14, 0) };
            emptyRow.Controls.Add(new Label
            {
                Text = "Bu listede henüz film yok. \"+ Film ekle\" ile film ekleyebilirsin.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(155, 170, 185),
                BackColor = Color.Transparent
            });
            rowsPanel.Controls.Add(emptyRow);
        }
        else
        {
            for (int i = listFilms.Count - 1; i >= 0; i--)
            {
                var film = listFilms[i];
                string? itemNote = null;
                bool hasNote = notesForList is not null && notesForList.TryGetValue(film.Id, out itemNote) && !string.IsNullOrWhiteSpace(itemNote);

                var rowCard = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = hasNote ? LogicalToDeviceUnits(92) : LogicalToDeviceUnits(74),
                    BackColor = Color.FromArgb(24, 29, 36),
                    Padding = new Padding(10, 6, 12, 6)
                };

                var topBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(38, 46, 56) };
                var posterBox = new PictureBox
                {
                    Size = new Size(LogicalToDeviceUnits(38), LogicalToDeviceUnits(58)),
                    Location = new Point(8, 6),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.FromArgb(16, 20, 26),
                    Cursor = Cursors.Hand
                };
                SetPoster(posterBox, film);
                posterBox.Click += (_, _) => OpenFilmInline(film, list);

                var titleFlow = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.LeftToRight,
                    WrapContents = false,
                    AutoSize = false,
                    Location = new Point(posterBox.Right + 14, LogicalToDeviceUnits(14)),
                    Height = LogicalToDeviceUnits(28),
                    BackColor = Color.Transparent
                };

                var lblFilmTitle = new Label
                {
                    Text = film.Title,
                    ForeColor = Color.FromArgb(225, 234, 244),
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    AutoSize = true,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 2, 6, 0)
                };
                lblFilmTitle.Click += (_, _) => OpenFilmInline(film, list);

                var lblYear = new Label
                {
                    Text = film.Year,
                    ForeColor = Color.FromArgb(135, 150, 166),
                    Font = new Font("Segoe UI", 9.5F),
                    AutoSize = true,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0, 5, 8, 0)
                };
                titleFlow.Controls.AddRange([lblFilmTitle, lblYear]);

                if (ratingsByFilmId.TryGetValue(film.Id, out double userRating) && userRating > 0)
                {
                    titleFlow.Controls.Add(new Label
                    {
                        Text = FormatStarRating(userRating),
                        ForeColor = Color.FromArgb(0, 224, 84),
                        Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                        AutoSize = true,
                        BackColor = Color.Transparent,
                        Margin = new Padding(0, 4, 0, 0)
                    });
                }

                Label? lblNote = hasNote
                    ? new Label
                    {
                        Text = itemNote!,
                        ForeColor = Color.FromArgb(175, 190, 206),
                        Font = new Font("Segoe UI", 8.8F, FontStyle.Italic),
                        AutoEllipsis = true,
                        Location = new Point(posterBox.Right + 14, titleFlow.Bottom + 2),
                        Height = LogicalToDeviceUnits(20),
                        BackColor = Color.Transparent
                    }
                    : null;

                var btnRemoveFilm = new Button
                {
                    Text = "✕",
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(145, 158, 172),
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Size = new Size(LogicalToDeviceUnits(28), LogicalToDeviceUnits(24)),
                    Cursor = Cursors.Hand
                };
                btnRemoveFilm.FlatAppearance.BorderSize = 0;
                btnRemoveFilm.Click += (_, _) => Edit(() =>
                {
                    archive.Remove(film, list);
                    if (_listItemNotes.TryGetValue(list.Id, out var map)) map.Remove(film.Id);
                });

                void LayoutSavedRow()
                {
                    int rightEdge = rowCard.ClientSize.Width - rowCard.Padding.Right;
                    btnRemoveFilm.Location = new Point(rightEdge - btnRemoveFilm.Width, (rowCard.ClientSize.Height - btnRemoveFilm.Height) / 2);
                    int textW = Math.Max(120, btnRemoveFilm.Left - titleFlow.Left - 12);
                    titleFlow.Width = textW;
                    if (lblNote is not null) lblNote.Width = textW;
                }

                rowCard.SizeChanged += (_, _) => LayoutSavedRow();
                if (lblNote is not null) rowCard.Controls.Add(lblNote);
                rowCard.Controls.AddRange([topBorder, posterBox, titleFlow, btnRemoveFilm]);
                LayoutSavedRow();
                rowsPanel.Controls.Add(rowCard);
            }
        }

        container.Controls.Add(rowsPanel);
        container.Controls.Add(pickerHost);
        container.Controls.Add(lblDesc);
        container.Controls.Add(lblMeta);
        container.Controls.Add(topBar);
        host.Controls.Add(container);

        if (_inlineFilmPickerOpen && !_pickerAddingToDraftList && _pickerTargetList?.Id == list.Id)
            AttachInlineFilmPicker(pickerHost, list, addingToDraftList: false);
    }

    private void RenderListsOverviewPage()
    {
        var lists = archive.Lists();
        var allMovies = archive.Movies().Select(e => e.Film).ToList();
        var listsHost = CreateScrollHost();

        var headerBar = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(42), BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 10) };
        var lblListsTitle = new Label { Text = $"Listelerim ({lists.Count})", Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, AutoSize = true, Location = new Point(0, 8) };
        var btnNewList = new Button
        {
            Text = "+ Yeni Liste",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 176, 32),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Size = new Size(LogicalToDeviceUnits(112), LogicalToDeviceUnits(30)),
            Cursor = Cursors.Hand
        };
        btnNewList.FlatAppearance.BorderSize = 0;
        btnNewList.Click += (_, _) => OpenInlineListBuilder(null, prefillFilms: false);

        void PositionNewList() => btnNewList.Location = new Point(Math.Max(0, headerBar.ClientSize.Width - btnNewList.Width), 6);
        headerBar.SizeChanged += (_, _) => PositionNewList();
        PositionNewList();
        headerBar.Controls.AddRange([lblListsTitle, btnNewList]);

        var listCardsStack = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.Transparent };

        if (lists.Count == 0)
        {
            var emptyBox = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(64), BackColor = Color.FromArgb(24, 29, 36), Padding = new Padding(16, 0, 16, 0) };
            emptyBox.Controls.Add(new Label
            {
                Text = "Henüz liste oluşturmadın. Sağ üstteki \"+ Yeni Liste\" butonuyla ilk listeni oluşturabilirsin.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(160, 175, 190),
                BackColor = Color.Transparent
            });
            listCardsStack.Controls.Add(emptyBox);
        }
        else
        {
            for (int i = lists.Count - 1; i >= 0; i--)
            {
                var item = lists[i];
                var itemsInList = archive.InList(item.Id);
                int filmCount = itemsInList.Count > 0 ? itemsInList.Count : item.Count;
                var previewFilms = (itemsInList.Count > 0 ? itemsInList : allMovies).Take(4).ToList();

                var listCard = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(96), BackColor = Color.FromArgb(24, 29, 36), Padding = new Padding(14, 10, 14, 10), Cursor = Cursors.Hand };
                var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(38, 46, 56) };
                var miniStrip = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, Location = new Point(14, 14), BackColor = Color.Transparent, Cursor = Cursors.Hand };

                for (int p = 0; p < 4; p++)
                {
                    var miniPoster = new PictureBox
                    {
                        Size = new Size(LogicalToDeviceUnits(42), LogicalToDeviceUnits(64)),
                        Margin = new Padding(0, 0, 4, 0),
                        SizeMode = PictureBoxSizeMode.Zoom,
                        BackColor = Color.FromArgb(16, 20, 26),
                        Cursor = Cursors.Hand
                    };
                    if (p < previewFilms.Count) SetPoster(miniPoster, previewFilms[p]);
                    miniPoster.Click += (_, _) => Navigate(() => selectedList = item);
                    miniStrip.Controls.Add(miniPoster);
                }

                var infoFlow = new Panel { Location = new Point(miniStrip.Left + LogicalToDeviceUnits(192), 16), Height = LogicalToDeviceUnits(64), BackColor = Color.Transparent, Cursor = Cursors.Hand };
                var lblName = new Label { Text = item.Name, ForeColor = Color.White, Font = new Font("Segoe UI", 12F, FontStyle.Bold), Location = new Point(0, 0), Height = LogicalToDeviceUnits(26), AutoEllipsis = true, BackColor = Color.Transparent, Cursor = Cursors.Hand };
                var lblCount = new Label { Text = $"{filmCount} film", ForeColor = Color.FromArgb(145, 162, 180), Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(0, lblName.Bottom + 2), Height = LogicalToDeviceUnits(18), BackColor = Color.Transparent, Cursor = Cursors.Hand };

                string descText = _listDescriptions.TryGetValue(item.Id, out var d) ? d : "";
                var lblCardDesc = new Label
                {
                    Text = descText,
                    Visible = !string.IsNullOrWhiteSpace(descText),
                    ForeColor = Color.FromArgb(185, 198, 210),
                    Font = new Font("Segoe UI", 8.8F),
                    Location = new Point(0, lblCount.Bottom + 2),
                    Height = LogicalToDeviceUnits(18),
                    AutoEllipsis = true,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand
                };

                void OpenThisList(object? s, EventArgs e) => Navigate(() => selectedList = item);
                listCard.Click += OpenThisList;
                infoFlow.Click += OpenThisList;
                lblName.Click += OpenThisList;
                lblCount.Click += OpenThisList;
                lblCardDesc.Click += OpenThisList;

                listCard.SizeChanged += (_, _) =>
                {
                    int w = Math.Max(140, listCard.ClientSize.Width - infoFlow.Left - 12);
                    infoFlow.Width = lblName.Width = lblCount.Width = lblCardDesc.Width = w;
                };
                infoFlow.Controls.AddRange([lblName, lblCount, lblCardDesc]);
                listCard.Controls.AddRange([divider, miniStrip, infoFlow]);
                int initW = Math.Max(140, listCard.ClientSize.Width - infoFlow.Left - 12);
                infoFlow.Width = lblName.Width = lblCount.Width = lblCardDesc.Width = initW;
                listCardsStack.Controls.Add(listCard);
            }
        }

        listsHost.Controls.Add(listCardsStack);
        listsHost.Controls.Add(headerBar);
    }

    private void OpenInlineListBuilder(FilmList? list, bool prefillFilms)
    {
        CancelPickerToken();
        _inlineFilmPickerOpen = false;
        _pickerTargetList = null;
        _pickerAddingToDraftList = false;
        _inlineListBuilderOpen = true;
        _editingList = list;
        _draftListName = list?.Name ?? "";
        _draftListDescription = list is not null && _listDescriptions.TryGetValue(list.Id, out var d) ? d : "";
        _draftListFilms.Clear();
        _draftFilmNotes.Clear();

        if (prefillFilms && list is not null)
        {
            _draftListFilms.AddRange(archive.InList(list.Id));
            if (_listItemNotes.TryGetValue(list.Id, out var existingNotes))
                foreach (var kv in existingNotes) _draftFilmNotes[kv.Key] = kv.Value;
        }
        RefreshPage();
    }

    private void OpenInlineFilmPicker(Control container, FilmList? targetList, bool addingToDraftList)
    {
        CancelPickerToken();
        _inlineFilmPickerOpen = true;
        _pickerTargetList = targetList;
        _pickerAddingToDraftList = addingToDraftList;
        RefreshPage();
    }

    private void AttachInlineListBuilder(Control host, FilmList? list)
    {
        var ratingsByFilmId = GetUserFilmRatings();

        var card = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.FromArgb(20, 24, 29), Padding = new Padding(18), Margin = new Padding(0, 4, 0, 16) };
        var headerBar = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(38), BackColor = Color.Transparent };

        var btnClose = new Button
        {
            Text = "✕",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 36, 44),
            ForeColor = Color.WhiteSmoke,
            Size = new Size(LogicalToDeviceUnits(34), LogicalToDeviceUnits(30)),
            Location = new Point(0, 4),
            Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderSize = 1;
        btnClose.FlatAppearance.BorderColor = Color.FromArgb(72, 86, 102);

        var lblTitle = new Label { Text = list is null ? "Yeni Liste" : "Listeyi Düzenle", Font = new Font("Segoe UI", 13F, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, AutoSize = true, Location = new Point(btnClose.Right + 12, 7) };

        var btnSaveTick = new Button
        {
            Text = "✓ Save",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 176, 32),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Size = new Size(LogicalToDeviceUnits(98), LogicalToDeviceUnits(30)),
            Cursor = Cursors.Hand
        };
        btnSaveTick.FlatAppearance.BorderSize = 0;

        void PositionSaveButton() => btnSaveTick.Location = new Point(Math.Max(0, headerBar.ClientSize.Width - btnSaveTick.Width), 4);
        headerBar.SizeChanged += (_, _) => PositionSaveButton();
        PositionSaveButton();
        headerBar.Controls.AddRange([btnClose, lblTitle, btnSaveTick]);

        var lblName = new Label { Text = "Liste adı", Dock = DockStyle.Top, Height = LogicalToDeviceUnits(22), Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(185, 198, 210), BackColor = Color.Transparent, Margin = new Padding(0, 10, 0, 2) };
        var txtName = new TextBox { Text = _draftListName, Dock = DockStyle.Top, Font = new Font("Segoe UI", 10.5F), BackColor = Color.FromArgb(36, 43, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "Örn: İzlenecekler, Favoriler..." };
        var txtDesc = new TextBox { Text = _draftListDescription, Dock = DockStyle.Top, Multiline = true, Height = LogicalToDeviceUnits(58), Font = new Font("Segoe UI", 9.5F), BackColor = Color.FromArgb(16, 20, 26), ForeColor = Color.FromArgb(225, 233, 240), BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "Açıklama ekle..." };

        var entriesHeader = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(36), BackColor = Color.Transparent, Margin = new Padding(0, 14, 0, 6) };
        var lblEntries = new Label { Text = $"Filmler ({_draftListFilms.Count})", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, AutoSize = true, Location = new Point(0, 8) };
        var btnAddEntry = new Button
        {
            Text = "+ Film ekle",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 42, 52),
            ForeColor = HoverBorderColor,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Size = new Size(LogicalToDeviceUnits(108), LogicalToDeviceUnits(28)),
            Cursor = Cursors.Hand
        };
        btnAddEntry.FlatAppearance.BorderSize = 1;
        btnAddEntry.FlatAppearance.BorderColor = Color.FromArgb(72, 92, 110);

        void PositionAddEntry() => btnAddEntry.Location = new Point(Math.Max(0, entriesHeader.ClientSize.Width - btnAddEntry.Width), 4);
        entriesHeader.SizeChanged += (_, _) => PositionAddEntry();
        PositionAddEntry();
        entriesHeader.Controls.AddRange([lblEntries, btnAddEntry]);

        var entriesStack = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.Transparent };

        if (_draftListFilms.Count == 0)
        {
            var emptyCard = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(54), BackColor = Color.FromArgb(24, 29, 36), Padding = new Padding(14, 0, 14, 0) };
            emptyCard.Controls.Add(new Label
            {
                Text = "Henüz film eklenmedi. \"+ Film ekle\" ile harf harf arayarak listeye film ekleyebilirsin.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(155, 170, 185),
                BackColor = Color.Transparent
            });
            entriesStack.Controls.Add(emptyCard);
        }
        else
        {
            for (int i = _draftListFilms.Count - 1; i >= 0; i--)
            {
                var film = _draftListFilms[i];
                int rowIndex = i;

                var rowCard = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(74), BackColor = Color.FromArgb(24, 29, 36), Padding = new Padding(10, 6, 12, 6) };
                var topBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(38, 46, 56) };
                var grip = new Label { Text = "⋮⋮", ForeColor = Color.FromArgb(95, 108, 122), Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Size = new Size(LogicalToDeviceUnits(22), LogicalToDeviceUnits(58)), Location = new Point(0, 0), BackColor = Color.Transparent };

                var posterBox = new PictureBox { Size = new Size(LogicalToDeviceUnits(38), LogicalToDeviceUnits(58)), Location = new Point(grip.Right + 6, 0), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(16, 20, 26), Cursor = Cursors.Hand };
                SetPoster(posterBox, film);
                posterBox.Click += (_, _) => OpenFilmInline(film, list);

                var titleFlow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = false, Location = new Point(posterBox.Right + 14, LogicalToDeviceUnits(16)), Height = LogicalToDeviceUnits(28), BackColor = Color.Transparent };
                var lblFilmTitle = new Label { Text = film.Title, ForeColor = Color.FromArgb(220, 230, 240), Font = new Font("Segoe UI", 11F, FontStyle.Bold), AutoSize = true, BackColor = Color.Transparent, Cursor = Cursors.Hand, Margin = new Padding(0, 2, 6, 0) };
                lblFilmTitle.Click += (_, _) => OpenFilmInline(film, list);
                var lblYear = new Label { Text = film.Year, ForeColor = Color.FromArgb(135, 150, 166), Font = new Font("Segoe UI", 9.5F), AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 5, 8, 0) };
                titleFlow.Controls.AddRange([lblFilmTitle, lblYear]);

                if (ratingsByFilmId.TryGetValue(film.Id, out double userRating) && userRating > 0)
                {
                    titleFlow.Controls.Add(new Label
                    {
                        Text = FormatStarRating(userRating),
                        ForeColor = Color.FromArgb(0, 224, 84),
                        Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                        AutoSize = true,
                        BackColor = Color.Transparent,
                        Margin = new Padding(0, 4, 0, 0)
                    });
                }

                _draftFilmNotes.TryGetValue(film.Id, out string? existingNote);
                bool hasNote = !string.IsNullOrWhiteSpace(existingNote);

                var txtNote = new TextBox { Text = existingNote ?? "", Visible = hasNote, Width = LogicalToDeviceUnits(180), Height = LogicalToDeviceUnits(24), Font = new Font("Segoe UI", 8.8F), BackColor = Color.FromArgb(16, 20, 26), ForeColor = Color.FromArgb(215, 226, 236), BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "Not yaz..." };
                var btnNoteToggle = new Button { Text = hasNote ? "✎ Notu düzenle" : "✎ Add note", FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, ForeColor = hasNote ? HoverBorderColor : Color.FromArgb(130, 145, 160), Font = new Font("Segoe UI", 8.8F), Size = new Size(LogicalToDeviceUnits(92), LogicalToDeviceUnits(24)), Cursor = Cursors.Hand };
                btnNoteToggle.FlatAppearance.BorderSize = 0;

                var btnDeleteRow = new Button { Text = "✕", FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, ForeColor = Color.FromArgb(145, 158, 172), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Size = new Size(LogicalToDeviceUnits(28), LogicalToDeviceUnits(24)), Cursor = Cursors.Hand };
                btnDeleteRow.FlatAppearance.BorderSize = 0;

                btnNoteToggle.Click += (_, _) =>
                {
                    txtNote.Visible = !txtNote.Visible;
                    if (txtNote.Visible) { txtNote.Focus(); btnNoteToggle.Text = "✎ Gizle"; }
                    else
                    {
                        _draftFilmNotes[film.Id] = txtNote.Text.Trim();
                        btnNoteToggle.Text = string.IsNullOrWhiteSpace(txtNote.Text) ? "✎ Add note" : "✎ Notu düzenle";
                    }
                };
                txtNote.TextChanged += (_, _) =>
                {
                    if (string.IsNullOrWhiteSpace(txtNote.Text)) _draftFilmNotes.Remove(film.Id);
                    else _draftFilmNotes[film.Id] = txtNote.Text;
                };
                btnDeleteRow.Click += (_, _) =>
                {
                    _draftListFilms.RemoveAt(rowIndex);
                    _draftFilmNotes.Remove(film.Id);
                    RefreshPage();
                };

                void LayoutRowControls()
                {
                    int rightEdge = rowCard.ClientSize.Width - rowCard.Padding.Right;
                    int centerY = (rowCard.ClientSize.Height - btnDeleteRow.Height) / 2;
                    btnDeleteRow.Location = new Point(rightEdge - btnDeleteRow.Width, centerY);
                    btnNoteToggle.Location = new Point(btnDeleteRow.Left - btnNoteToggle.Width - 6, centerY);
                    if (txtNote.Visible)
                    {
                        txtNote.Location = new Point(btnNoteToggle.Left - txtNote.Width - 8, centerY);
                        titleFlow.Width = Math.Max(140, txtNote.Left - titleFlow.Left - 12);
                    }
                    else
                    {
                        titleFlow.Width = Math.Max(140, btnNoteToggle.Left - titleFlow.Left - 12);
                    }
                }

                rowCard.SizeChanged += (_, _) => LayoutRowControls();
                rowCard.Controls.AddRange([topBorder, grip, posterBox, titleFlow, txtNote, btnNoteToggle, btnDeleteRow]);
                LayoutRowControls();
                entriesStack.Controls.Add(rowCard);
            }
        }

        var pickerHost = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 10, 0, 0) };

        void CommitList()
        {
            string title = txtName.Text.Trim();
            if (title.Length == 0)
            {
                MessageBox.Show(this, "Liste adı gir.");
                txtName.Focus();
                return;
            }

            string desc = txtDesc.Text.Trim();
            var filmsToSave = _draftListFilms.ToList();
            var notesToSave = _draftFilmNotes.Where(kv => !string.IsNullOrWhiteSpace(kv.Value)).ToDictionary(kv => kv.Key, kv => kv.Value.Trim());
            var targetEdit = list;

            Edit(() =>
            {
                archive.SaveList(title, targetEdit);
                var savedList = archive.Lists().FirstOrDefault(x =>
                    targetEdit is not null ? x.Id == targetEdit.Id : string.Equals(x.Name, title, StringComparison.OrdinalIgnoreCase))
                    ?? new FilmList(targetEdit?.Id ?? 0, title, filmsToSave.Count);

                if (!string.IsNullOrWhiteSpace(desc)) _listDescriptions[savedList.Id] = desc;
                else _listDescriptions.Remove(savedList.Id);

                if (notesToSave.Count > 0) _listItemNotes[savedList.Id] = notesToSave;
                else _listItemNotes.Remove(savedList.Id);

                var existingIds = archive.InList(savedList.Id).Select(x => x.Id).ToHashSet();
                foreach (var f in filmsToSave)
                    if (!existingIds.Contains(f.Id)) archive.Add(f, savedList);

                selectedList = savedList;
                ResetInlineModes();
            });
        }

        btnClose.Click += (_, _) => ResetInlineModes(RefreshPage);
        btnSaveTick.Click += (_, _) => CommitList();
        txtName.TextChanged += (_, _) => _draftListName = txtName.Text;
        txtDesc.TextChanged += (_, _) => _draftListDescription = txtDesc.Text;
        txtName.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitList(); }
            else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; ResetInlineModes(RefreshPage); }
        };
        btnAddEntry.Click += (_, _) =>
        {
            _draftListName = txtName.Text;
            _draftListDescription = txtDesc.Text;
            OpenInlineFilmPicker(card, list, addingToDraftList: true);
        };

        card.Controls.Add(pickerHost);
        card.Controls.Add(entriesStack);
        card.Controls.Add(entriesHeader);
        card.Controls.Add(txtDesc);
        card.Controls.Add(txtName);
        card.Controls.Add(lblName);
        card.Controls.Add(headerBar);
        host.Controls.Add(card);

        if (_inlineFilmPickerOpen && _pickerAddingToDraftList)
            AttachInlineFilmPicker(pickerHost, list, addingToDraftList: true);

        txtName.Focus();
    }

    private void AttachInlineFilmPicker(Control host, FilmList? targetList, bool addingToDraftList)
    {
        CancelPickerToken();
        var cts = new CancellationTokenSource();
        _pickerCts = cts;

        var panel = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(320), BackColor = Color.FromArgb(23, 28, 36), Padding = new Padding(12), Margin = new Padding(0, 0, 0, 12) };
        var topRow = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(34), BackColor = Color.Transparent };

        var lblAddPrefix = new Label { Text = "Add", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.FromArgb(42, 48, 56), TextAlign = ContentAlignment.MiddleCenter, Size = new Size(LogicalToDeviceUnits(48), LogicalToDeviceUnits(28)), Location = new Point(0, 3) };
        var txtQuery = new TextBox { Font = new Font("Segoe UI", 9.5F), BackColor = Color.FromArgb(15, 19, 25), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Size = new Size(LogicalToDeviceUnits(230), LogicalToDeviceUnits(28)), Location = new Point(lblAddPrefix.Right + 4, 3), PlaceholderText = "Film adı yaz (harf harf ara)..." };

        var btnSearch = new Button { Text = "Ara", FlatStyle = FlatStyle.Flat, BackColor = Accent, ForeColor = Color.White, Size = new Size(LogicalToDeviceUnits(68), LogicalToDeviceUnits(28)), Location = new Point(txtQuery.Right + 8, 3), Cursor = Cursors.Hand };
        btnSearch.FlatAppearance.BorderSize = 0;

        var btnFromArchive = new Button { Text = "Arşivimden seç", FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(36, 44, 54), ForeColor = Color.WhiteSmoke, Size = new Size(LogicalToDeviceUnits(116), LogicalToDeviceUnits(28)), Location = new Point(btnSearch.Right + 8, 3), Cursor = Cursors.Hand };
        btnFromArchive.FlatAppearance.BorderSize = 1;
        btnFromArchive.FlatAppearance.BorderColor = Color.FromArgb(80, 96, 114);

        var btnClosePicker = new Button { Text = "Cancel", FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(68, 76, 86), ForeColor = Color.WhiteSmoke, Size = new Size(LogicalToDeviceUnits(74), LogicalToDeviceUnits(28)), Location = new Point(btnFromArchive.Right + 8, 3), Cursor = Cursors.Hand };
        btnClosePicker.FlatAppearance.BorderSize = 0;
        topRow.Controls.AddRange([lblAddPrefix, txtQuery, btnSearch, btnFromArchive, btnClosePicker]);

        var lblStatus = new Label { Text = "Harf girdikçe filmler otomatik aranır...", Dock = DockStyle.Top, Height = LogicalToDeviceUnits(22), Font = new Font("Segoe UI", 8.8F, FontStyle.Italic), ForeColor = Color.FromArgb(185, 198, 210), BackColor = Color.Transparent };
        var bodyRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 6) };
        var lstResults = new ListBox { Dock = DockStyle.Left, Width = LogicalToDeviceUnits(350), BackColor = Color.FromArgb(15, 19, 25), ForeColor = Color.WhiteSmoke, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5F) };
        var previewPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(12, 0, 0, 0) };

        var pbPoster = new PictureBox { Size = new Size(LogicalToDeviceUnits(92), LogicalToDeviceUnits(138)), Location = new Point(12, 0), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(26, 32, 40) };
        var lblFilmMeta = new Label { Location = new Point(pbPoster.Right + 12, 0), Size = new Size(LogicalToDeviceUnits(320), LogicalToDeviceUnits(22)), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = HoverBorderColor, BackColor = Color.Transparent };
        var lblOverview = new Label { Location = new Point(pbPoster.Right + 12, LogicalToDeviceUnits(24)), Size = new Size(LogicalToDeviceUnits(320), LogicalToDeviceUnits(82)), Font = new Font("Segoe UI", 8.8F), ForeColor = Color.FromArgb(228, 235, 242), BackColor = Color.Transparent };
        var txtEntryNote = new TextBox { Location = new Point(pbPoster.Right + 12, LogicalToDeviceUnits(110)), Size = new Size(LogicalToDeviceUnits(320), LogicalToDeviceUnits(26)), Font = new Font("Segoe UI", 9F), BackColor = Color.FromArgb(15, 19, 25), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "Liste notu ekle (isteğe bağlı)..." };

        previewPanel.Controls.AddRange([pbPoster, lblFilmMeta, lblOverview, txtEntryNote]);
        bodyRow.Controls.Add(previewPanel);
        bodyRow.Controls.Add(lstResults);

        var bottomRow = new Panel { Dock = DockStyle.Bottom, Height = LogicalToDeviceUnits(34), BackColor = Color.Transparent };
        var btnPrev = new Button { Text = "Önceki", Enabled = false, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(36, 44, 54), ForeColor = Color.WhiteSmoke, Size = new Size(LogicalToDeviceUnits(78), LogicalToDeviceUnits(28)), Location = new Point(0, 3), Cursor = Cursors.Hand };
        btnPrev.FlatAppearance.BorderSize = 1;
        btnPrev.FlatAppearance.BorderColor = Color.FromArgb(80, 96, 114);

        var btnNext = new Button { Text = "Sonraki", Enabled = false, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(36, 44, 54), ForeColor = Color.WhiteSmoke, Size = new Size(LogicalToDeviceUnits(78), LogicalToDeviceUnits(28)), Location = new Point(btnPrev.Right + 6, 3), Cursor = Cursors.Hand };
        btnNext.FlatAppearance.BorderSize = 1;
        btnNext.FlatAppearance.BorderColor = Color.FromArgb(80, 96, 114);

        var btnAddSelected = new Button { Text = "Save", FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0, 176, 32), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Size = new Size(LogicalToDeviceUnits(96), LogicalToDeviceUnits(28)), Location = new Point(btnNext.Right + 14, 3), Cursor = Cursors.Hand };
        btnAddSelected.FlatAppearance.BorderSize = 0;

        bottomRow.Controls.AddRange([btnPrev, btnNext, btnAddSelected]);
        panel.Controls.AddRange([bodyRow, lblStatus, topRow, bottomRow]);
        bodyRow.BringToFront();

        int currentPage = 0, totalPages = 0;
        string lastQuery = "";
        var archiveFilms = archive.Movies().Select(e => e.Film).ToList();
        var ratingsByFilmId = GetUserFilmRatings();

        var typeAheadTimer = new System.Windows.Forms.Timer { Interval = 220 };
        panel.Disposed += (_, _) => typeAheadTimer.Dispose();

        void BindResults(IEnumerable<Film> films)
        {
            lstResults.Items.Clear();
            foreach (var f in films) lstResults.Items.Add(f);
            if (lstResults.Items.Count > 0) lstResults.SelectedIndex = 0;
            else { ClearPoster(pbPoster); lblFilmMeta.Text = ""; lblOverview.Text = ""; }
        }

        lstResults.SelectedIndexChanged += (_, _) =>
        {
            if (lstResults.SelectedItem is Film film)
            {
                SetPoster(pbPoster, film);
                string stars = ratingsByFilmId.TryGetValue(film.Id, out double r) && r > 0 ? $"  {FormatStarRating(r)}" : "";
                lblFilmMeta.Text = $"{film}{stars}";
                lblOverview.Text = string.IsNullOrWhiteSpace(film.Overview) ? "Bu film için özet bulunmuyor." : film.Overview;
            }
            else { ClearPoster(pbPoster); lblFilmMeta.Text = ""; lblOverview.Text = ""; }
        };

        previewPanel.SizeChanged += (_, _) =>
        {
            int w = Math.Max(140, previewPanel.ClientSize.Width - lblFilmMeta.Left - 8);
            lblFilmMeta.Width = lblOverview.Width = txtEntryNote.Width = w;
        };

        async Task<List<Film>> SearchIncrementalAsync(string term, int pageNum, CancellationToken token)
        {
            var apiMatches = await Catalog.Search(term, token, pageNum);
            var combined = new List<Film>();
            var seen = new HashSet<int>();
            foreach (var f in apiMatches.Films) if (seen.Add(f.Id)) combined.Add(f);
            if (!string.IsNullOrWhiteSpace(term))
            {
                foreach (var f in archiveFilms.Where(x => x.Title.Contains(term, StringComparison.OrdinalIgnoreCase) || x.ToString().Contains(term, StringComparison.OrdinalIgnoreCase)))
                    if (seen.Add(f.Id)) combined.Insert(0, f);
            }
            totalPages = apiMatches.Pages;
            return combined;
        }

        async Task RunSearch(int pageNum = 1, string? preset = null, bool isTypeAhead = false)
        {
            if (!btnSearch.Enabled || cts.IsCancellationRequested || panel.IsDisposed) return;
            string term = (preset ?? txtQuery.Text).Trim();

            if (term.Length == 0)
            {
                if (!Catalog.Online)
                {
                    var fallback = await Catalog.Search("", cts.Token, 1);
                    if (!cts.IsCancellationRequested && !panel.IsDisposed)
                    {
                        BindResults(fallback.Films);
                        currentPage = 1;
                        totalPages = fallback.Pages;
                        btnPrev.Enabled = false;
                        btnNext.Enabled = currentPage < totalPages;
                        lblStatus.Text = $"Sayfa {currentPage} / {totalPages}";
                    }
                }
                else
                {
                    BindResults([]);
                    currentPage = totalPages = 0;
                    btnPrev.Enabled = btnNext.Enabled = false;
                    lblStatus.Text = "Aramak için harf veya film adı yaz...";
                }
                return;
            }

            btnSearch.Enabled = btnFromArchive.Enabled = btnPrev.Enabled = btnNext.Enabled = false;
            if (!isTypeAhead) lstResults.Items.Clear();
            lblStatus.Text = $"\"{term}\" için aranıyor…";
            try
            {
                var matches = await SearchIncrementalAsync(term, pageNum, cts.Token);
                if (cts.IsCancellationRequested || panel.IsDisposed) return;
                BindResults(matches);
                currentPage = pageNum;
                lastQuery = term;
                lblStatus.Text = matches.Count == 0
                    ? $"\"{term}\" ile eşleşen film bulunamadı."
                    : (totalPages > 0 ? $"\"{term}\" • Sayfa {currentPage} / {totalPages}" : $"\"{term}\" • {matches.Count} sonuç");
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
            {
                if (!cts.IsCancellationRequested && !lblStatus.IsDisposed)
                {
                    var localMatches = archiveFilms.Where(x => x.Title.Contains(term, StringComparison.OrdinalIgnoreCase) || x.ToString().Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
                    BindResults(localMatches);
                    lblStatus.Text = localMatches.Count > 0 ? $"Çevrimdışı eşleşmeler ({localMatches.Count})" : "Arama yapılamadı. Bağlantıyı ve TMDB erişim bilgisini kontrol et.";
                }
            }
            finally
            {
                if (!cts.IsCancellationRequested && !panel.IsDisposed)
                {
                    btnSearch.Enabled = btnFromArchive.Enabled = true;
                    btnPrev.Enabled = currentPage > 1;
                    btnNext.Enabled = currentPage < totalPages;
                }
            }
        }

        typeAheadTimer.Tick += async (_, _) => { typeAheadTimer.Stop(); await RunSearch(1, isTypeAhead: true); };
        txtQuery.TextChanged += (_, _) => { typeAheadTimer.Stop(); typeAheadTimer.Start(); };
        btnSearch.Click += async (_, _) => { typeAheadTimer.Stop(); await RunSearch(); };
        txtQuery.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; typeAheadTimer.Stop(); await RunSearch(); }
            else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; typeAheadTimer.Stop(); _inlineFilmPickerOpen = false; _pickerTargetList = null; _pickerAddingToDraftList = false; RefreshPage(); }
        };
        btnPrev.Click += async (_, _) => await RunSearch(currentPage - 1, lastQuery);
        btnNext.Click += async (_, _) => await RunSearch(currentPage + 1, lastQuery);
        btnFromArchive.Visible = archiveFilms.Count > 0;
        btnFromArchive.Click += (_, _) => { typeAheadTimer.Stop(); BindResults(archiveFilms); btnPrev.Enabled = btnNext.Enabled = false; lblStatus.Text = "Arşivim"; };
        btnClosePicker.Click += (_, _) => { typeAheadTimer.Stop(); _inlineFilmPickerOpen = false; _pickerTargetList = null; _pickerAddingToDraftList = false; RefreshPage(); };

        btnAddSelected.Click += (_, _) =>
        {
            if (lstResults.SelectedItem is not Film chosen) return;
            typeAheadTimer.Stop();
            string noteText = txtEntryNote.Text.Trim();
            if (!string.IsNullOrWhiteSpace(noteText)) _draftFilmNotes[chosen.Id] = noteText;

            if (addingToDraftList)
            {
                if (!_draftListFilms.Any(x => x.Id == chosen.Id)) _draftListFilms.Add(chosen);
                _inlineFilmPickerOpen = false;
                _pickerAddingToDraftList = false;
                RefreshPage();
                return;
            }

            Edit(() =>
            {
                archive.Add(chosen, targetList);
                if (targetList is not null && !string.IsNullOrWhiteSpace(noteText))
                {
                    if (!_listItemNotes.TryGetValue(targetList.Id, out var map)) { map = []; _listItemNotes[targetList.Id] = map; }
                    map[chosen.Id] = noteText;
                }
                _inlineFilmPickerOpen = false;
                _pickerTargetList = null;
            });
        };

        if (!Catalog.Online)
            BindResults(Catalog.Search("", cts.Token).GetAwaiter().GetResult().Films);

        host.Controls.Add(panel);
        panel.BringToFront();
        txtQuery.Focus();
    }

    private void ProfilePage()
    {
        var view = ShowView<ProfileView>();
        var account = currentProfile ?? archive.Account();
        var movies = archive.Movies();
        var lists = archive.Lists();
        var reviews = movies.Where(e => !string.IsNullOrWhiteSpace(e.Review)).ToList();
        var activities = archive.Activity();

        view.cards.Visible = false;
        view.reviews.Visible = false;
        view.activity.Visible = false;
        view.logout.Visible = false;
        view.displayName.Visible = false;
        view.mail.Visible = false;
        view.photo.Visible = false;
        view.upload.Visible = false;
        view.remove.Visible = false;
        view.genre.Visible = false;
        view.counts.Visible = false;
        view.editFavorites.Visible = false;

        if (view.cards.Parent != null)
        {
            foreach (Control c in view.cards.Parent.Controls)
            {
                if (c is Label lbl && c != view.displayName && c != view.mail && c != view.genre && c != view.counts)
                    lbl.Visible = false;
            }
        }

        for (int i = view.Controls.Count - 1; i >= 0; i--)
        {
            if (view.Controls[i].Tag is "LetterboxdProfileHost")
            {
                var old = view.Controls[i];
                view.Controls.RemoveAt(i);
                old.Dispose();
            }
        }

        var scrollHost = new Panel
        {
            Tag = "LetterboxdProfileHost",
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 14, 0, 24)
        };

        var mainGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56f));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var leftCol = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 0, 14, 0)
        };

        var rightCol = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.Transparent,
            Padding = new Padding(14, 0, 0, 0)
        };

        // Profile identity card
        var headerCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 14)
        };

        var avatarBox = new PictureBox
        {
            Size = new Size(LogicalToDeviceUnits(74), LogicalToDeviceUnits(74)),
            Location = new Point(16, 16),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(32, 39, 49)
        };
        if (menuAvatar.Image is not null)
        {
            avatarBox.Image = (Image)menuAvatar.Image.Clone();
            avatarBox.Disposed += (_, _) => avatarBox.Image?.Dispose();
            using var gp = new GraphicsPath();
            gp.AddEllipse(0, 0, avatarBox.Width, avatarBox.Height);
            avatarBox.Region = new Region(gp);
        }

        var infoPanel = new Panel
        {
            Location = new Point(avatarBox.Right + 14, 16),
            Height = LogicalToDeviceUnits(106),
            BackColor = Color.Transparent
        };

        var lblName = new Label
        {
            Text = string.IsNullOrWhiteSpace(account.Name) ? "Haknphlqn" : account.Name,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            Location = new Point(0, 0),
            Height = LogicalToDeviceUnits(28),
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };

        var lblMail = new Label
        {
            Text = account.Mail,
            ForeColor = Color.FromArgb(145, 162, 180),
            Font = new Font("Segoe UI", 9F),
            Location = new Point(0, lblName.Bottom + 1),
            Height = LogicalToDeviceUnits(20),
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };

        var lnkLogout = new LinkLabel
        {
            Text = "Çıkış yap",
            LinkColor = Color.FromArgb(145, 185, 225),
            ActiveLinkColor = Color.White,
            Font = new Font("Segoe UI", 8.8F),
            Location = new Point(0, lblMail.Bottom + 1),
            Height = LogicalToDeviceUnits(20),
            AutoSize = true,
            BackColor = Color.Transparent
        };
        lnkLogout.LinkClicked += (_, _) => { LoggedOut = true; Close(); };

        string subInfo = account.Genre.Length > 0
            ? $"Sevdiğim tür • {account.Genre}"
            : "Sevdiğim tür belirtilmemiş";
        var lblGenre = new Label
        {
            Text = subInfo,
            ForeColor = Color.FromArgb(190, 204, 218),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Location = new Point(0, lnkLogout.Bottom + 4),
            Height = LogicalToDeviceUnits(20),
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };

        var lblCounts = new Label
        {
            Text = $"{movies.Count} film   •   {lists.Count} liste",
            ForeColor = Color.FromArgb(165, 180, 196),
            Font = new Font("Segoe UI", 9F),
            Location = new Point(0, lblGenre.Bottom + 1),
            Height = LogicalToDeviceUnits(20),
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };

        var actionRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            Location = new Point(0, lblCounts.Bottom + 6),
            BackColor = Color.Transparent
        };

        var btnUpload = new Button
        {
            Text = menuAvatar.Image is not null ? "Fotoğrafı değiştir" : "Fotoğraf yükle",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 42, 52),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Size = new Size(LogicalToDeviceUnits(122), LogicalToDeviceUnits(26)),
            Margin = new Padding(0, 0, 6, 0),
            Cursor = Cursors.Hand
        };
        btnUpload.FlatAppearance.BorderSize = 1;
        btnUpload.FlatAppearance.BorderColor = Color.FromArgb(72, 92, 110);
        btnUpload.Click += (_, _) => Edit(UploadProfilePhoto);

        var btnRemovePhoto = new Button
        {
            Text = "Kaldır",
            Visible = menuAvatar.Image is not null,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(44, 28, 32),
            ForeColor = Color.FromArgb(245, 140, 140),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Size = new Size(LogicalToDeviceUnits(64), LogicalToDeviceUnits(26)),
            Margin = new Padding(0, 0, 6, 0),
            Cursor = Cursors.Hand
        };
        btnRemovePhoto.FlatAppearance.BorderSize = 1;
        btnRemovePhoto.FlatAppearance.BorderColor = Color.FromArgb(115, 55, 62);
        btnRemovePhoto.Click += (_, _) => Edit(() => SetProfilePhoto(null));

        actionRow.Controls.AddRange([btnUpload, btnRemovePhoto]);
        infoPanel.Controls.AddRange([lblName, lblMail, lnkLogout, lblGenre, lblCounts, actionRow]);
        infoPanel.Height = actionRow.Bottom + 4;

        headerCard.SizeChanged += (_, _) =>
        {
            int w = Math.Max(140, headerCard.ClientSize.Width - infoPanel.Left - 16);
            infoPanel.Width = w;
            lblName.Width = lblMail.Width = lblGenre.Width = lblCounts.Width = w;
        };

        headerCard.Controls.AddRange([avatarBox, infoPanel]);

        // Four favorite films
        var favCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 14)
        };

        var favHeader = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(28), BackColor = Color.Transparent };
        var lblFavTitle = new Label
        {
            Text = "Top 4 filmim",
            Dock = DockStyle.Left,
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent
        };

        var btnEditFav = new Button
        {
            Text = "Düzenle",
            Dock = DockStyle.Right,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 42, 52),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Size = new Size(LogicalToDeviceUnits(74), LogicalToDeviceUnits(24)),
            Cursor = Cursors.Hand
        };
        btnEditFav.FlatAppearance.BorderSize = 1;
        btnEditFav.FlatAppearance.BorderColor = Color.FromArgb(72, 92, 110);
        btnEditFav.Click += (_, _) => Edit(() => ChooseFavorites(movies));
        favHeader.Controls.AddRange([lblFavTitle, btnEditFav]);

        var favFilms = movies
            .Where(e => e.Slot is >= 1 and <= FilmArchive.FavoriteLimit)
            .OrderBy(e => e.Slot)
            .Select(e => e.Film)
            .ToList();

        var favRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(165),
            BackColor = Color.Transparent,
            Margin = new Padding(0, 8, 0, 0)
        };

        if (favFilms.Count == 0)
        {
            favRow.Height = LogicalToDeviceUnits(36);
            favRow.Controls.Add(new Label
            {
                Text = "Arşivinden en fazla dört favori seçebilirsin.",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(185, 198, 210),
                Font = new Font("Segoe UI", 9.2F),
                BackColor = Color.Transparent
            });
        }
        else
        {
            for (int i = 0; i < favFilms.Count; i++)
            {
                var film = favFilms[i];
                favRow.Controls.Add(CreatePosterSlot(film, f => OpenFilmInline(f, null)));
            }

            void LayoutFav()
            {
                int count = favRow.Controls.Count;
                if (count == 0) return;
                int gap = LogicalToDeviceUnits(8);
                int w = Math.Max(54, (favRow.ClientSize.Width - gap * 3) / 4);
                int capH = LogicalToDeviceUnits(26);
                int pH = Math.Max(78, Math.Min(LogicalToDeviceUnits(145), (int)Math.Round(w * 1.45f)));
                favRow.Height = pH + capH + LogicalToDeviceUnits(4);

                for (int i = 0; i < count; i++)
                {
                    if (favRow.Controls[i] is Panel s)
                    {
                        s.Location = new Point(i * (w + gap), 0);
                        s.Size = new Size(w, pH + capH);
                        foreach (Control ch in s.Controls)
                        {
                            if (ch is PictureBox p) { p.Location = new Point(0, 0); p.Size = new Size(w, pH); }
                            else if (ch is Label l) { l.Location = new Point(0, pH); l.Size = new Size(w, capH); }
                        }
                    }
                }
            }

            favRow.SizeChanged += (_, _) => LayoutFav();
            LayoutFav();
        }

        favCard.Controls.Add(favRow);
        favCard.Controls.Add(favHeader);

        // Recent films and their star ratings
        var recentCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 14)
        };

        var lblRecentTitle = new Label
        {
            Text = "RECENT ACTIVITY",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(24),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(145, 162, 180),
            BackColor = Color.Transparent
        };

        var recentRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(190),
            BackColor = Color.Transparent,
            Margin = new Padding(0, 6, 0, 0)
        };

        var recentEntries = movies.TakeLast(4).Reverse().ToList();
        if (recentEntries.Count == 0)
        {
            recentRow.Height = LogicalToDeviceUnits(40);
            recentRow.Controls.Add(new Label
            {
                Text = "Henüz son hareket bulunmuyor.",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(165, 180, 196),
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                BackColor = Color.Transparent
            });
        }
        else
        {
            for (int i = 0; i < recentEntries.Count; i++)
            {
                var entry = recentEntries[i];
                var slot = new Panel { BackColor = Color.Transparent, Cursor = Cursors.Hand };
                var pb = new PictureBox
                {
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.FromArgb(28, 34, 42),
                    Cursor = Cursors.Hand
                };
                SetPoster(pb, entry.Film);

                string starStr = entry.Rating > 0 ? FormatStarRating(entry.Rating) : "—";
                var starsLbl = new Label
                {
                    Text = starStr,
                    ForeColor = entry.Rating > 0 ? Color.FromArgb(0, 224, 84) : Color.FromArgb(120, 134, 148),
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleLeft,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand
                };

                void OpenRecent(object? _, EventArgs __) => OpenFilmInline(entry.Film, null);
                slot.Click += OpenRecent;
                pb.Click += OpenRecent;
                starsLbl.Click += OpenRecent;

                slot.Controls.AddRange([pb, starsLbl]);
                recentRow.Controls.Add(slot);
            }

            void LayoutRecent()
            {
                if (recentRow.Controls.Count == 0) return;
                int count = recentRow.Controls.Count;
                int gap = LogicalToDeviceUnits(8);
                int w = Math.Max(54, (recentRow.ClientSize.Width - gap * Math.Max(0, count - 1)) / 4);
                int starH = LogicalToDeviceUnits(20);
                int posterH = Math.Max(78, Math.Min(LogicalToDeviceUnits(155), (int)Math.Round(w * 1.45f)));
                recentRow.Height = posterH + starH + LogicalToDeviceUnits(6);

                for (int i = 0; i < count; i++)
                {
                    if (recentRow.Controls[i] is Panel s)
                    {
                        s.Location = new Point(i * (w + gap), 0);
                        s.Size = new Size(w, posterH + starH);
                        foreach (Control ch in s.Controls)
                        {
                            if (ch is PictureBox p) { p.Location = new Point(0, 0); p.Size = new Size(w, posterH); }
                            else if (ch is Label l) { l.Location = new Point(0, posterH + 2); l.Size = new Size(w, starH); }
                        }
                    }
                }
            }

            recentRow.SizeChanged += (_, _) => LayoutRecent();
            LayoutRecent();
        }

        recentCard.Controls.Add(recentRow);
        recentCard.Controls.Add(lblRecentTitle);

        // Rating distribution from one to five stars
        var ratingsCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 14)
        };

        var ratedMovies = movies.Where(e => e.Rating > 0).ToList();
        var lblRatingsTitle = new Label
        {
            Text = $"RATINGS   •   {ratedMovies.Count} puan",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(24),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(145, 162, 180),
            BackColor = Color.Transparent
        };

        var barsPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 6, 0, 0)
        };

        int[] buckets = new int[5];
        foreach (var m in ratedMovies)
        {
            int idx = Math.Clamp((int)Math.Round(Convert.ToDouble(m.Rating)) - 1, 0, 4);
            buckets[idx]++;
        }
        int maxBucket = Math.Max(1, buckets.Max());

        for (int star = 5; star >= 1; star--)
        {
            int countForStar = buckets[star - 1];
            var line = new Panel
            {
                Dock = DockStyle.Top,
                Height = LogicalToDeviceUnits(22),
                BackColor = Color.Transparent
            };

            var lblStar = new Label
            {
                Text = new string('★', star),
                ForeColor = Color.FromArgb(0, 224, 84),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Width = LogicalToDeviceUnits(62),
                Location = new Point(0, 3),
                BackColor = Color.Transparent
            };

            var barTrack = new Panel
            {
                Height = LogicalToDeviceUnits(10),
                Location = new Point(lblStar.Right + 8, 7),
                BackColor = Color.FromArgb(34, 41, 50)
            };

            var barFill = new Panel
            {
                Height = barTrack.Height,
                Location = new Point(0, 0),
                BackColor = Color.FromArgb(103, 120, 138)
            };
            barTrack.Controls.Add(barFill);

            var lblCnt = new Label
            {
                Text = countForStar.ToString(),
                ForeColor = Color.FromArgb(165, 180, 196),
                Font = new Font("Segoe UI", 8.5F),
                Width = LogicalToDeviceUnits(34),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            };

            line.SizeChanged += (_, _) =>
            {
                lblCnt.Location = new Point(Math.Max(lblStar.Right + 16, line.ClientSize.Width - lblCnt.Width), 3);
                int trackW = Math.Max(24, lblCnt.Left - barTrack.Left - 8);
                barTrack.Width = trackW;
                barFill.Width = countForStar == 0 ? 0 : Math.Max(4, (int)Math.Round(trackW * (countForStar / (double)maxBucket)));
            };

            line.Controls.AddRange([lblStar, barTrack, lblCnt]);
            barsPanel.Controls.Add(line);
        }

        ratingsCard.Controls.Add(barsPanel);
        ratingsCard.Controls.Add(lblRatingsTitle);

        // Profile summary, reviews, and recent activity
        var statsCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 14)
        };

        var lblStatsTitle = new Label
        {
            Text = "PROFİL ÖZETİ",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(24),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(145, 162, 180),
            BackColor = Color.Transparent
        };

        var reviewsCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 14)
        };
        var lblRevTitle = new Label
        {
            Text = $"İNCELEMELERİM ({reviews.Count})",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(24),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(145, 162, 180),
            BackColor = Color.Transparent
        };
        var revBody = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            BackColor = Color.Transparent
        };
        if (reviews.Count == 0)
            revBody.Controls.Add(Caption("Henüz inceleme yazmadın."));
        else
            foreach (var item in reviews)
                ShowReview(revBody, item.Film.ToString(), item.Rating, item.Review);
        reviewsCard.Controls.Add(revBody);
        reviewsCard.Controls.Add(lblRevTitle);

        var statsRows = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.Transparent };
        (string LabelText, string ValueText, Action OnGo)[] statItems =
        [
            ("Films", movies.Count.ToString(), () => Navigate(() => active = btnMyFilms)),
            ("Reviews", reviews.Count.ToString(), () =>
            {
                reviewsCard.Visible = true;
                reviewsCard.BringToFront();
                scrollHost.ScrollControlIntoView(reviewsCard);
            }),
            ("Lists", lists.Count.ToString(), () => Navigate(() => active = btnMyList)),
            ("Likes", _likedFilmIds.Count.ToString(), () => Navigate(() => active = btnMyFilms))
        ];

        for (int i = statItems.Length - 1; i >= 0; i--)
        {
            var st = statItems[i];
            var rPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = LogicalToDeviceUnits(30),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            var sep = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(34, 41, 50) };
            var lName = new Label
            {
                Text = st.LabelText,
                ForeColor = Color.FromArgb(195, 208, 222),
                Font = new Font("Segoe UI", 9.5F),
                Dock = DockStyle.Left,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            var lVal = new Label
            {
                Text = $"{st.ValueText}  ›",
                ForeColor = Color.FromArgb(145, 162, 180),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Dock = DockStyle.Right,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            void GoStat(object? _, EventArgs __) => st.OnGo();
            rPanel.Click += GoStat;
            lName.Click += GoStat;
            lVal.Click += GoStat;
            rPanel.Controls.AddRange([lName, lVal, sep]);
            statsRows.Controls.Add(rPanel);
        }
        statsCard.Controls.Add(statsRows);
        statsCard.Controls.Add(lblStatsTitle);

        var activityCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.FromArgb(20, 24, 29),
            Padding = new Padding(16)
        };
        var lblActTitle = new Label
        {
            Text = "SON ETKİNLİKLER",
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(24),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(145, 162, 180),
            BackColor = Color.Transparent
        };
        var actBody = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            BackColor = Color.Transparent
        };
        ShowActivity(actBody, movies);
        activityCard.Controls.Add(actBody);
        activityCard.Controls.Add(lblActTitle);

        leftCol.Controls.Add(ratingsCard);
        leftCol.Controls.Add(recentCard);
        leftCol.Controls.Add(favCard);
        leftCol.Controls.Add(headerCard);

        rightCol.Controls.Add(activityCard);
        rightCol.Controls.Add(reviewsCard);
        rightCol.Controls.Add(statsCard);

        mainGrid.Controls.Add(leftCol, 0, 0);
        mainGrid.Controls.Add(rightCol, 1, 0);
        scrollHost.Controls.Add(mainGrid);
        view.Controls.Add(scrollHost);
        scrollHost.BringToFront();

        void FitLayout()
        {
            int w = Math.Max(260, scrollHost.ClientSize.Width - scrollHost.Padding.Horizontal - 8);
            mainGrid.Width = w;
            bool twoCols = w >= LogicalToDeviceUnits(680);
            mainGrid.ColumnStyles[0].SizeType = SizeType.Percent;
            mainGrid.ColumnStyles[0].Width = twoCols ? 56f : 100f;
            mainGrid.ColumnStyles[1].SizeType = SizeType.Percent;
            mainGrid.ColumnStyles[1].Width = twoCols ? 44f : 100f;
            if (!twoCols && mainGrid.RowCount < 2)
            {
                mainGrid.RowCount = 2;
                mainGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                mainGrid.SetCellPosition(rightCol, new TableLayoutPanelCellPosition(0, 1));
                leftCol.Padding = new Padding(0, 0, 0, 12);
                rightCol.Padding = new Padding(0);
            }
            else if (twoCols)
            {
                mainGrid.RowCount = 1;
                mainGrid.SetCellPosition(rightCol, new TableLayoutPanelCellPosition(1, 0));
                leftCol.Padding = new Padding(0, 0, 14, 0);
                rightCol.Padding = new Padding(14, 0, 0, 0);
            }
        }

        scrollHost.SizeChanged += (_, _) => FitLayout();
        FitLayout();
    }

    private void UploadProfilePhoto()
    {
        using var picker = new OpenFileDialog { Title = "Profil fotoğrafı seç", Filter = "Resim dosyaları (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        SetProfilePhoto(ProfileImage.Load(picker.FileName));
    }

    private void SetProfilePhoto(byte[]? photo) { archive.SetProfilePhoto(photo); RefreshMenuAvatar(); }

    private void RefreshMenuAvatar()
    {
        var photo = archive.ProfilePhoto();
        Image? avatar = null;
        if (photo is not null)
        {
            using var stream = new MemoryStream(photo);
            using var source = Image.FromStream(stream);
            avatar = new Bitmap(source);
        }
        var previous = menuAvatar.Image;
        menuAvatar.Image = avatar;
        previous?.Dispose();
        menuAvatar.Visible = avatar is not null;
        LayoutProfileButton();
    }

    private void LayoutProfileButton()
    {
        const int outerMargin = 28, textInset = 10, avatarGap = 6;
        int avatarSpace = menuAvatar.Image is null ? 0 : menuAvatar.Width + avatarGap;
        int profileRight = panel1.ClientSize.Width - outerMargin;
        int availableWidth = profileRight - btnGenres.Right - 12;
        btnProfile.UseMnemonic = false;
        btnProfile.Padding = new Padding(textInset + avatarSpace, 0, textInset, 0);
        btnProfile.Width = Math.Min(btnProfile.GetPreferredSize(Size.Empty).Width + 4, Math.Max(1, availableWidth));
        btnProfile.Left = profileRight - btnProfile.Width;
        menuAvatar.Location = new Point(btnProfile.Left + textInset, btnProfile.Top + (btnProfile.Height - menuAvatar.Height) / 2);
    }

    private void ShowReview(FlowLayoutPanel host, string title, int rating, string review)
    {
        var heading = Caption(rating > 0 ? $"{title}   {rating}/5 ★" : title);
        heading.ForeColor = Accent;
        host.Controls.Add(heading);
        if (review.Length == 0) return;
        var body = Caption(review);
        void Fit() => body.MaximumSize = new Size(Math.Max(250, host.MaximumSize.Width > 0 ? host.MaximumSize.Width - 14 : page.DisplayRectangle.Width - 85), 0);
        void ResizeBody(object? sender, EventArgs e) => Fit();
        Fit();
        host.SizeChanged += ResizeBody;
        body.Disposed += (_, _) => host.SizeChanged -= ResizeBody;
        host.Controls.Add(body);
    }

    private void ShowActivity(FlowLayoutPanel host, List<Entry> movies)
    {
        var activities = archive.Activity();
        if (activities.Count == 0) host.Controls.Add(Caption("Henüz etkinlik yok."));
        foreach (var item in activities)
        {
            string title = $"{item.Date:dd.MM HH:mm}    {item.Description}";
            if (item.Review != null) ShowReview(host, title, item.Rating, item.Review);
            else
            {
                var matches = movies.Where(e => item.Description == $"{e.Film.Title} değerlendirmesi güncellendi.").Take(2).ToList();
                if (matches.Count == 1 && matches[0].Review.Length > 0)
                    ShowReview(host, title + " (güncel inceleme)", matches[0].Rating, matches[0].Review);
                else host.Controls.Add(Caption(title));
            }
        }
    }

    private void ChooseFavorites(List<Entry> movies)
    {
        using var dialog = new FavoritesDialog { Icon = Icon };
        dialog.AcceptButton = dialog.save;
        ComboBox[] slots = [dialog.slot1, dialog.slot2, dialog.slot3, dialog.slot4];
        for (int i = 0; i < slots.Length; i++)
        {
            var box = slots[i];
            box.Items.Add("Boş");
            box.SelectedIndex = 0;
            foreach (var entry in movies)
            {
                int index = box.Items.Add(entry.Film);
                if (entry.Slot == i + 1) box.SelectedIndex = index;
            }
        }
        if (dialog.ShowDialog(this) == DialogResult.OK)
            archive.Favorites(slots.Select(b => b.SelectedItem as Film).ToList());
    }
}