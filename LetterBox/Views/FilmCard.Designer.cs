namespace LetterBox;

partial class FilmCard
{
    internal PictureBox poster;
    internal Label ratingLabel;
    internal Button moreButton;
    internal Button openFilm;

    private void InitializeComponent()
    {
        poster = new PictureBox();
        ratingLabel = new Label();
        moreButton = new Button();
        openFilm = new Button();
        SuspendLayout();

        poster.Name = "poster";
        poster.Size = new Size(148, 158);
        poster.Dock = DockStyle.Fill;
        poster.SizeMode = PictureBoxSizeMode.Zoom;
        poster.Cursor = Cursors.Hand;

        ratingLabel.Name = "ratingLabel";
        ratingLabel.Dock = DockStyle.Bottom;
        ratingLabel.Height = 20;
        ratingLabel.ForeColor = Color.FromArgb(0, 224, 84);
        ratingLabel.BackColor = Color.FromArgb(20, 24, 29);
        ratingLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        ratingLabel.TextAlign = ContentAlignment.MiddleCenter;
        ratingLabel.Cursor = Cursors.Hand;
        ratingLabel.Visible = false;

        moreButton.Name = "moreButton";
        moreButton.Text = "•••";
        moreButton.FlatStyle = FlatStyle.Flat;
        moreButton.FlatAppearance.BorderSize = 0;
        moreButton.BackColor = Color.FromArgb(28, 34, 42);
        moreButton.ForeColor = Color.WhiteSmoke;
        moreButton.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        moreButton.Size = new Size(34, 20);
        moreButton.Location = new Point(110, 134);
        moreButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        moreButton.Cursor = Cursors.Hand;
        moreButton.UseMnemonic = false;
        moreButton.Visible = false;

        openFilm.Name = "openFilm";
        openFilm.AutoSize = false;
        openFilm.FlatStyle = FlatStyle.Flat;
        openFilm.BackColor = Color.FromArgb(39, 49, 61);
        openFilm.ForeColor = Color.White;
        openFilm.Padding = new Padding(6, 2, 6, 2);
        openFilm.UseMnemonic = false;
        openFilm.FlatAppearance.BorderSize = 0;
        openFilm.Text = "Film adı";
        openFilm.Dock = DockStyle.Bottom;
        openFilm.Height = 42;

        Name = "FilmCard";
        BackColor = Color.FromArgb(28, 35, 43);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 9.5F);
        AutoScaleDimensions = new SizeF(8F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(148, 220);

        Controls.Add(moreButton);
        Controls.Add(poster);
        Controls.Add(ratingLabel);
        Controls.Add(openFilm);

        ResumeLayout(false);
        PerformLayout();
    }
}