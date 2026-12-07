using MySql.Data.MySqlClient;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace LetterBox;

public partial class LoginForm : Form
{
    private static readonly HttpClient _httpClient = new();
    private static readonly string RememberMeFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LetterBox",
        "remember_me.txt");

    private readonly CheckBox chkRememberMe = new()
    {
        Text = "Beni hatırla",
        AutoSize = true,
        ForeColor = Color.WhiteSmoke,
        BackColor = Color.Transparent,
        Cursor = Cursors.Hand
    };

    private Image? _currentBackdrop;
    private bool _rememberShiftApplied;

    public LoginForm()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        InitializeComponent();

        if (File.Exists("letterbox.ico"))
        {
            using var icon = new Icon("letterbox.ico");
            Icon = (Icon)icon.Clone();
        }

        pswBox.UseSystemPasswordChar = true;
        AcceptButton = btnLogin;

        SetupRememberMe();
        _ = LoadRandomTmdbPosterAsync();
    }

    private void SetupRememberMe()
    {
        Controls.Add(chkRememberMe);
        chkRememberMe.BringToFront();
        PositionRememberMe();

        Resize += (_, _) => PositionRememberMe();
        pswBox.LocationChanged += (_, _) => PositionRememberMe();

        ApplySavedEmail();
    }

    private void PositionRememberMe()
    {
        int gap = LogicalToDeviceUnits(8);
        int x = pswBox.Left;
        int checkY = pswBox.Bottom + gap;

        chkRememberMe.Location = new Point(x, checkY);

        int minLoginTop = chkRememberMe.Bottom + gap;
        if (!_rememberShiftApplied && btnLogin.Top < minLoginTop)
        {
            int shiftY = minLoginTop - btnLogin.Top;
            btnLogin.Top += shiftY;

            if (linkLabel1.Top >= btnLogin.Top - LogicalToDeviceUnits(36))
                linkLabel1.Top += shiftY;

            if (label3.Top >= pswBox.Bottom)
                label3.Top += shiftY;

            _rememberShiftApplied = true;
        }
    }

    private void ApplySavedEmail()
    {
        string? savedEmail = LoadRememberedEmail();
        if (!string.IsNullOrWhiteSpace(savedEmail))
        {
            mailBox.Text = savedEmail;
            chkRememberMe.Checked = true;
            pswBox.Focus();
        }
    }

    private static string? LoadRememberedEmail()
    {
        try
        {
            if (!File.Exists(RememberMeFilePath)) return null;
            string email = File.ReadAllText(RememberMeFilePath, Encoding.UTF8).Trim();
            return string.IsNullOrWhiteSpace(email) ? null : email;
        }
        catch
        {
            return null;
        }
    }

    private static void SaveRememberedEmail(string email)
    {
        try
        {
            string? dir = Path.GetDirectoryName(RememberMeFilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(RememberMeFilePath, email.Trim(), Encoding.UTF8);
        }
        catch
        {
            // Continue signing in if the preference cannot be saved.
        }
    }

    private static void ClearRememberedEmail()
    {
        try
        {
            if (File.Exists(RememberMeFilePath))
                File.Delete(RememberMeFilePath);
        }
        catch
        {
            // A missing or inaccessible preference file can be ignored.
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);

        if (_currentBackdrop != null && ClientSize.Width > 0 && ClientSize.Height > 0)
        {
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // Scale the backdrop to cover the available area.
            float scaleX = (float)ClientSize.Width / _currentBackdrop.Width;
            float scaleY = (float)ClientSize.Height / _currentBackdrop.Height;
            float scale = Math.Max(scaleX, scaleY);

            int drawW = Math.Max(1, (int)Math.Round(_currentBackdrop.Width * scale));
            int drawH = Math.Max(1, (int)Math.Round(_currentBackdrop.Height * scale));
            int drawX = (ClientSize.Width - drawW) / 2;
            int drawY = (ClientSize.Height - drawH) / 2;

            e.Graphics.DrawImage(_currentBackdrop, drawX, drawY, drawW, drawH);
        }

        // Darken the lower part of the backdrop so the sign-in fields stay readable.
        if (ClientSize.Width > 0 && ClientSize.Height > 0)
        {
            var fullRect = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);
            using var brush = new LinearGradientBrush(
                fullRect,
                Color.FromArgb(10, 20, 26, 33),
                Color.FromArgb(245, 20, 26, 33),
                LinearGradientMode.Vertical);

            e.Graphics.FillRectangle(brush, fullRect);
        }
    }

    private bool IsWellFittedForForm(Image img)
    {
        if (img.Width <= 0 || img.Height <= 0 || ClientSize.Width <= 0 || ClientSize.Height <= 0)
            return false;

        // Use landscape artwork for the sign-in backdrop.
        float imgRatio = (float)img.Width / img.Height;
        if (imgRatio < 1.35f)
            return false;

        float formRatio = (float)ClientSize.Width / ClientSize.Height;
        float ratioDiff = Math.Abs(imgRatio - formRatio) / formRatio;

        // Allow a small difference between the image and screen aspect ratios.
        return ratioDiff <= 0.35f;
    }

    private async Task LoadRandomTmdbPosterAsync()
    {
        try
        {
            string? token = Catalog.Token;
            if (string.IsNullOrWhiteSpace(token))
                return;

            int randomPage = Random.Shared.Next(1, 11);
            string url = $"https://api.themoviedb.org/3/movie/popular?language=tr-TR&page={randomPage}";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);

            var backdropUrls = new List<string>();
            if (doc.RootElement.TryGetProperty("results", out var results))
            {
                foreach (var item in results.EnumerateArray())
                {
                    if (item.TryGetProperty("backdrop_path", out var backdropProp) && backdropProp.ValueKind == JsonValueKind.String)
                    {
                        string? b = backdropProp.GetString();
                        if (!string.IsNullOrWhiteSpace(b))
                            backdropUrls.Add($"https://image.tmdb.org/t/p/w1280{b}");
                    }
                }
            }

            if (backdropUrls.Count == 0)
                return;

            var candidates = backdropUrls.OrderBy(_ => Random.Shared.Next()).ToList();

            foreach (string candidateUrl in candidates)
            {
                byte[] imgBytes = await _httpClient.GetByteArrayAsync(candidateUrl);
                using var ms = new MemoryStream(imgBytes);
                using var tempImg = Image.FromStream(ms);

                if (!IsWellFittedForForm(tempImg))
                    continue;

                var nextBackdrop = new Bitmap(tempImg);
                var oldBackdrop = _currentBackdrop;
                _currentBackdrop = nextBackdrop;
                oldBackdrop?.Dispose();

                Invalidate();
                return;
            }
        }
        catch
        {
            // Keep the dark background if the backdrop service is unavailable.
        }
    }

    private void btnLogin_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(mailBox.Text) || pswBox.Text.Length == 0)
        {
            label3.Text = "E-posta ve parola gir.";
            return;
        }

        try
        {
            int userId;
            using (var db = DatabaseConnection.GetConnection())
            {
                db.Open();
                using var cmd = new MySqlCommand("SELECT id,pswrd FROM users WHERE user_mail=@mail", db);
                cmd.Parameters.AddWithValue("@mail", mailBox.Text.Trim());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read() || reader.IsDBNull(1) || !Passwords.Verify(pswBox.Text, reader.GetString(1)))
                {
                    label3.Text = "E-posta veya parola hatalı.";
                    return;
                }

                userId = reader.GetInt32(0);
            }

            if (chkRememberMe.Checked)
                SaveRememberedEmail(mailBox.Text);
            else
                ClearRememberedEmail();

            var main = new Main(userId);
            main.FormClosed += (_, _) =>
            {
                // The login form owns the message loop and survives an explicit sign-out.
                if (main.LoggedOut)
                {
                    pswBox.Clear();
                    label3.Text = "";
                    ApplySavedEmail();
                    _ = LoadRandomTmdbPosterAsync();
                    Show();
                    Activate();
                    if (string.IsNullOrWhiteSpace(mailBox.Text))
                        mailBox.Focus();
                    else
                        pswBox.Focus();
                }
                else Close();
            };
            Hide();
            main.Show();
        }
        catch (MySqlException)
        {
            label3.Text = "MySQL bağlantısını kontrol et.";
        }
    }

    private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        using var form = new Register();
        form.ShowDialog(this);
    }
}