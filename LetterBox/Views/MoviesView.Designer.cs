namespace LetterBox;

partial class MoviesView
{
    internal FlowLayoutPanel content;
    internal FlowLayoutPanel header;
    internal Label heading;
    internal Button addFilm;
    internal FlowLayoutPanel cards;

    private void InitializeComponent()
    {
        content = new FlowLayoutPanel();
        header = new FlowLayoutPanel();
        heading = new Label();
        addFilm = new Button();
        cards = new FlowLayoutPanel();
        SuspendLayout();
        content.Name = "content";
        content.AutoSize = false;
        content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        content.WrapContents = false;
        content.Dock = DockStyle.Fill;
        content.AutoScroll = true;
        content.Padding = new Padding(14);
        content.FlowDirection = FlowDirection.TopDown;
        header.Name = "header";
        header.AutoSize = true;
        header.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        header.WrapContents = false;
        heading.Name = "heading";
        heading.AutoSize = true;
        heading.Margin = new Padding(5, 7, 8, 5);
        heading.UseMnemonic = false;
        heading.Text = "Filmlerim";
        heading.Font = new Font("Segoe UI", 17F);
        addFilm.Name = "addFilm";
        addFilm.AutoSize = true;
        addFilm.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        addFilm.FlatStyle = FlatStyle.Flat;
        addFilm.BackColor = Color.FromArgb(39, 49, 61);
        addFilm.ForeColor = Color.White;
        addFilm.Padding = new Padding(8, 3, 8, 3);
        addFilm.UseMnemonic = false;
        addFilm.FlatAppearance.BorderSize = 0;
        addFilm.Text = "+ Film ekle";
        cards.Name = "cards";
        cards.AutoSize = true;
        cards.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        cards.WrapContents = true;
        Name = "MoviesView";
        BackColor = Color.FromArgb(28, 35, 43);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(8F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(840, 480);
        Controls.Add(content);
        content.Controls.Add(header);
        header.Controls.Add(heading);
        header.Controls.Add(addFilm);
        content.Controls.Add(cards);
        ResumeLayout(false);
        PerformLayout();
    }
}
