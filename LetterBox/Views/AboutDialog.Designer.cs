namespace LetterBox;

partial class AboutDialog
{
    internal FlowLayoutPanel content;
    internal Label notice;
    internal Label original;
    internal Button close;

    private void InitializeComponent()
    {
        content = new FlowLayoutPanel();
        notice = new Label();
        original = new Label();
        close = new Button();
        SuspendLayout();
        content.Name = "content";
        content.AutoSize = false;
        content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        content.WrapContents = false;
        content.Dock = DockStyle.Fill;
        content.AutoScroll = true;
        content.Padding = new Padding(14);
        content.FlowDirection = FlowDirection.TopDown;
        notice.Name = "notice";
        notice.AutoSize = true;
        notice.Margin = new Padding(5, 7, 8, 5);
        notice.UseMnemonic = false;
        notice.Text = "Bu uygulama TMDB API’sini kullanır. TMDB tarafından desteklenmez veya onaylanmaz.";
        notice.Font = new Font("Segoe UI", 10F);
        notice.MaximumSize = new Size(480, 0);
        original.Name = "original";
        original.AutoSize = true;
        original.Margin = new Padding(5, 7, 8, 5);
        original.UseMnemonic = false;
        original.Text = "This product uses the TMDB API but is not endorsed or certified by TMDB.";
        original.Font = new Font("Segoe UI", 9F);
        original.MaximumSize = new Size(480, 0);
        close.Name = "close";
        close.AutoSize = true;
        close.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        close.FlatStyle = FlatStyle.Flat;
        close.BackColor = Color.FromArgb(39, 49, 61);
        close.ForeColor = Color.White;
        close.Padding = new Padding(8, 3, 8, 3);
        close.UseMnemonic = false;
        close.FlatAppearance.BorderSize = 0;
        close.Text = "Kapat";
        close.DialogResult = DialogResult.OK;
        Name = "AboutDialog";
        BackColor = Color.FromArgb(28, 35, 43);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(8F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        Text = "TMDB hakkında";
        ClientSize = new Size(540, 220);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(content);
        content.Controls.Add(notice);
        content.Controls.Add(original);
        content.Controls.Add(close);
        ResumeLayout(false);
        PerformLayout();
    }
}
