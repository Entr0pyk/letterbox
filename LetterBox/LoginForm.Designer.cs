namespace LetterBox
{
    partial class LoginForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            titleLabel = new Label();
            btnLogin = new Button();
            mailBox = new TextBox();
            pswBox = new TextBox();
            label1 = new Label();
            label2 = new Label();
            label3 = new Label();
            linkLabel1 = new LinkLabel();
            SuspendLayout();
            // 
            // titleLabel
            // 
            titleLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            titleLabel.BackColor = Color.Transparent;
            titleLabel.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            titleLabel.ForeColor = Color.White;
            titleLabel.Location = new Point(48, 360);
            titleLabel.Name = "titleLabel";
            titleLabel.Size = new Size(520, 54);
            titleLabel.TabIndex = 7;
            titleLabel.Text = "LetterBox'a giriş yap";
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            label1.BackColor = Color.Transparent;
            label1.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular);
            label1.ForeColor = Color.FromArgb(225, 232, 238);
            label1.Location = new Point(48, 425);
            label1.Name = "label1";
            label1.Size = new Size(105, 34);
            label1.TabIndex = 4;
            label1.Text = "E-posta";
            label1.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // mailBox
            // 
            mailBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            mailBox.BackColor = Color.FromArgb(36, 44, 53);
            mailBox.BorderStyle = BorderStyle.FixedSingle;
            mailBox.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            mailBox.ForeColor = Color.White;
            mailBox.Location = new Point(158, 425);
            mailBox.Name = "mailBox";
            mailBox.PlaceholderText = "E-posta adresin";
            mailBox.Size = new Size(340, 34);
            mailBox.TabIndex = 0;
            // 
            // label2
            // 
            label2.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            label2.BackColor = Color.Transparent;
            label2.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular);
            label2.ForeColor = Color.FromArgb(225, 232, 238);
            label2.Location = new Point(48, 470);
            label2.Name = "label2";
            label2.Size = new Size(105, 34);
            label2.TabIndex = 5;
            label2.Text = "Parola";
            label2.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // pswBox
            // 
            pswBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            pswBox.BackColor = Color.FromArgb(36, 44, 53);
            pswBox.BorderStyle = BorderStyle.FixedSingle;
            pswBox.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            pswBox.ForeColor = Color.White;
            pswBox.Location = new Point(158, 470);
            pswBox.Name = "pswBox";
            pswBox.PlaceholderText = "Parolan";
            pswBox.Size = new Size(340, 34);
            pswBox.TabIndex = 1;
            pswBox.UseSystemPasswordChar = true;
            // 
            // btnLogin
            // 
            btnLogin.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnLogin.BackColor = Color.FromArgb(50, 99, 88);
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.FlatStyle = FlatStyle.Flat;
            btnLogin.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnLogin.ForeColor = Color.White;
            btnLogin.Location = new Point(158, 520);
            btnLogin.Name = "btnLogin";
            btnLogin.Size = new Size(340, 44);
            btnLogin.TabIndex = 2;
            btnLogin.Text = "Giriş yap";
            btnLogin.UseVisualStyleBackColor = false;
            btnLogin.Click += btnLogin_Click;
            // 
            // linkLabel1
            // 
            linkLabel1.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            linkLabel1.BackColor = Color.Transparent;
            linkLabel1.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            linkLabel1.LinkColor = Color.FromArgb(157, 211, 199);
            linkLabel1.Location = new Point(158, 574);
            linkLabel1.Name = "linkLabel1";
            linkLabel1.Size = new Size(340, 28);
            linkLabel1.TabIndex = 3;
            linkLabel1.TabStop = true;
            linkLabel1.Text = "Hesap oluştur";
            linkLabel1.TextAlign = ContentAlignment.MiddleCenter;
            linkLabel1.LinkClicked += linkLabel1_LinkClicked;
            // 
            // label3
            // 
            label3.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            label3.BackColor = Color.Transparent;
            label3.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            label3.ForeColor = Color.LightSalmon;
            label3.Location = new Point(48, 610);
            label3.Name = "label3";
            label3.Size = new Size(450, 56);
            label3.TabIndex = 6;
            label3.TextAlign = ContentAlignment.TopCenter;
            // 
            // LoginForm
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(20, 26, 33);
            ForeColor = Color.WhiteSmoke;
            ClientSize = new Size(1280, 720);
            Controls.Add(titleLabel);
            Controls.Add(linkLabel1);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(pswBox);
            Controls.Add(mailBox);
            Controls.Add(btnLogin);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(960, 540);
            MinimizeBox = true;
            Name = "LoginForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "LetterBox • Giriş";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label titleLabel;
        private Button btnLogin;
        private TextBox mailBox;
        private TextBox pswBox;
        private Label label1;
        private Label label2;
        private Label label3;
        private LinkLabel linkLabel1;
    }
}