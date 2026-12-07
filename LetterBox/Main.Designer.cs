namespace LetterBox
{
    partial class Main
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            page = new Panel();
            menuAvatar = new PictureBox();
            panel1 = new Panel();
            navigationBar = new Panel();
            btnProfile = new Button();
            btnMyList = new Button();
            btnMyFilms = new Button();
            lblTitle = new Label();
            panel1.SuspendLayout();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.BackColor = Color.FromArgb(24, 28, 34);
            menuAvatar.Name = "menuAvatar";
            menuAvatar.AccessibleName = "Profil fotoğrafı";
            menuAvatar.Size = new Size(28, 28);
            menuAvatar.Location = new Point(965, 21);
            menuAvatar.SizeMode = PictureBoxSizeMode.Zoom;
            menuAvatar.Visible = false;
            menuAvatar.Cursor = Cursors.Hand;
            panel1.Controls.Add(menuAvatar);
            panel1.Controls.Add(btnProfile);
            panel1.Controls.Add(btnMyList);
            panel1.Controls.Add(btnMyFilms);
            panel1.Controls.Add(lblTitle);
            navigationBar.Name = "navigationBar";
            navigationBar.Dock = DockStyle.Top;
            navigationBar.Height = 65;
            navigationBar.BackColor = panel1.BackColor;
            navigationBar.Controls.Add(panel1);
            panel1.Dock = DockStyle.Fill;
            panel1.Location = new Point(0, 0);
            panel1.Margin = new Padding(4);
            panel1.Name = "panel1";
            panel1.Size = new Size(1102, 65);
            panel1.TabIndex = 2;
            // 
            // btnProfile
            // 
            btnProfile.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnProfile.BackColor = Color.FromArgb(50, 60, 72);
            btnProfile.FlatAppearance.BorderSize = 0;
            btnProfile.FlatStyle = FlatStyle.Flat;
            btnProfile.ForeColor = Color.White;
            btnProfile.Location = new Point(949, 17);
            btnProfile.Margin = new Padding(4);
            btnProfile.Name = "btnProfile";
            btnProfile.Size = new Size(125, 42);
            btnProfile.TabIndex = 5;
            btnProfile.Text = "Profilim";
            btnProfile.UseVisualStyleBackColor = false;
            // 
            //
            //
            // btnMyList
            // 
            btnMyList.BackColor = Color.FromArgb(50, 60, 72);
            btnMyList.FlatAppearance.BorderSize = 0;
            btnMyList.FlatStyle = FlatStyle.Flat;
            btnMyList.ForeColor = Color.White;
            btnMyList.Location = new Point(335, 15);
            btnMyList.Margin = new Padding(4);
            btnMyList.Name = "btnMyList";
            btnMyList.Size = new Size(125, 42);
            btnMyList.TabIndex = 4;
            btnMyList.Text = "Listelerim";
            btnMyList.UseVisualStyleBackColor = false;
            // 
            // btnMyFilms
            // 
            btnMyFilms.BackColor = Color.FromArgb(50, 60, 72);
            btnMyFilms.FlatAppearance.BorderSize = 0;
            btnMyFilms.FlatStyle = FlatStyle.Flat;
            btnMyFilms.ForeColor = Color.White;
            btnMyFilms.Location = new Point(200, 15);
            btnMyFilms.Margin = new Padding(4);
            btnMyFilms.Name = "btnMyFilms";
            btnMyFilms.Size = new Size(125, 42);
            btnMyFilms.TabIndex = 3;
            btnMyFilms.Text = "Filmlerim";
            btnMyFilms.UseVisualStyleBackColor = false;
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(20, 15);
            lblTitle.Margin = new Padding(4, 0, 4, 0);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(143, 38);
            lblTitle.TabIndex = 2;
            lblTitle.Text = "LetterBox";
            // 
            // Main
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(28, 35, 43);
            ClientSize = new Size(1102, 641);
            page.Name = "page";
            page.Dock = DockStyle.Fill;
            Controls.Add(page);
            Controls.Add(navigationBar);
            Margin = new Padding(2);
            Name = "Main";
            Text = "Filmlerim";
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel page;
        private PictureBox menuAvatar;
        private Panel navigationBar;
        private Panel panel1;
        private Label lblTitle;
        private Button btnMyFilms;
        private Button btnMyList;
        private Button btnProfile;
    }
}
