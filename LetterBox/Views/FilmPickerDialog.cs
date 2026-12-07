namespace LetterBox;

internal partial class FilmPickerDialog : Form
{
    public FilmPickerDialog()
    {
        InitializeComponent();
        FilmUi.CenterDialogContent(this, 900);
    }

    internal void LoadArchive(List<Film> archive)
    {
        var cancel = new CancellationTokenSource();
        FormClosed += (_, _) => cancel.Cancel();
        Disposed += (_, _) => cancel.Dispose();
        status.Text = Catalog.Online ? "TMDB'de film ara." : "Örnek katalog • Çevrimiçi arama için TMDB_READ_TOKEN tanımla.";
        results.SelectedIndexChanged += (_, _) =>
        {
            if (results.SelectedItem is Film film)
            {
                FilmUi.SetPoster(poster, film);
                overview.Text = string.IsNullOrWhiteSpace(film.Overview) ? "Bu film için özet bulunmuyor." : film.Overview;
            }
            else
            {
                FilmUi.ClearPoster(poster);
                overview.Clear();
            }
        };
        void ShowFilms(IEnumerable<Film> films)
        {
            results.Items.Clear();
            foreach (var film in films)
                results.Items.Add(film);
            if (results.Items.Count > 0)
                results.SelectedIndex = 0;
        }

        int current = 0, pages = 0;
        string lastQuery = "";
        previous.Enabled = next.Enabled = false;
        async Task Search(int target = 1, string? existingQuery = null)
        {
            if (!search.Enabled)
                return;
            string term = existingQuery ?? query.Text.Trim();
            if (Catalog.Online && term.Length == 0)
            {
                status.Text = "Bir film adı yaz.";
                return;
            }

            search.Enabled = connect.Enabled = fromArchive.Enabled = previous.Enabled = next.Enabled = false;
            results.Items.Clear();
            status.Text = "Aranıyor…";
            try
            {
                var matches = await Catalog.Search(term, cancel.Token, target);
                if (cancel.IsCancellationRequested)
                    return;
                ShowFilms(matches.Films);
                current = target; pages = matches.Pages; lastQuery = term; query.Text = term;
                status.Text = matches.Films.Count == 0 ? "Film bulunamadı." : $"Sayfa {current} / {pages}";
            }
            catch (Exception ex)when (ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
            {
                if (!cancel.IsCancellationRequested)
                    status.Text = "Arama yapılamadı. Bağlantıyı ve TMDB erişim bilgisini kontrol et.";
            }
            finally
            {
                if (!cancel.IsCancellationRequested)
                    {
                        search.Enabled = connect.Enabled = fromArchive.Enabled = true;
                        previous.Enabled = current > 1;
                        next.Enabled = current < pages;
                    }
            }
        }

        previous.Click += async (_, _) => await Search(current - 1, lastQuery);
        next.Click += async (_, _) => await Search(current + 1, lastQuery);
        connect.Click += async (_, _) =>
        {
            using var settings = new TokenDialog { Icon = Icon };
            settings.AcceptButton = settings.verify;
            settings.verify.Click += async (_, _) =>
            {
                var value = settings.token.Text.Trim();
                if (value.Length == 0) return;
                settings.verify.Enabled = false;
                try
                {
                    await Catalog.Search("Matrix", cancel.Token, credential: value);
                    if (settings.IsDisposed || !settings.Visible) return;
                    Environment.SetEnvironmentVariable("TMDB_READ_TOKEN", value, EnvironmentVariableTarget.User);
                    settings.DialogResult = DialogResult.OK;
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or FormatException or System.Text.Json.JsonException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                    if (!settings.IsDisposed) settings.feedback.Text = "Doğrulama başarısız. Belirteci ve bağlantını kontrol et.";
                }
                finally { if (!settings.IsDisposed) settings.verify.Enabled = true; }
            };
            if (settings.ShowDialog(this) != DialogResult.OK) return;
            ShowFilms([]);
            current = pages = 0;
            previous.Enabled = next.Enabled = false;
            status.Text = "TMDB bağlı. Film adıyla arayabilirsin.";
            if (query.Text.Trim().Length > 0) await Search();
        };
        search.Click += async (_, _) => await Search();
        AcceptButton = search;
        if (!Catalog.Online)
            ShowFilms(Catalog.Search("", cancel.Token).GetAwaiter().GetResult().Films);
        fromArchive.Visible = archive.Count > 0;
        if (archive.Count > 0)
        {
            fromArchive.Click += (_, _) =>
            {
                ShowFilms(archive);
                previous.Enabled = next.Enabled = false;
                status.Text = "Arşivim";
            };
        }
        accept.Click += (_, _) =>
        {
            if (results.SelectedItem is Film) DialogResult = DialogResult.OK;
        };
        about.Click += (_, _) =>
        {
            using var info = new AboutDialog { Icon = Icon };
            info.AcceptButton = info.close;
            info.ShowDialog(this);
        };
    }
}
