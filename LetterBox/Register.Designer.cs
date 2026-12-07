namespace LetterBox
{
    partial class Register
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
            textBox1 = new TextBox();
            textBox2 = new TextBox();
            textBox3 = new TextBox();
            textBox4 = new TextBox();
            label1 = new Label();
            label2 = new Label();
            label3 = new Label();
            label4 = new Label();
            label5 = new Label();
            comboBox1 = new ComboBox();
            btnRegister = new Button();
            SuspendLayout();
            // 
            // textBox1
            // 
            textBox1.Anchor = AnchorStyles.None;
            textBox1.Location = new Point(150, 28);
            textBox1.Name = "textBox1";
            textBox1.Size = new Size(256, 31);
            textBox1.TabIndex = 0;
            // 
            // textBox2
            // 
            textBox2.Anchor = AnchorStyles.None;
            textBox2.Location = new Point(150, 73);
            textBox2.Name = "textBox2";
            textBox2.Size = new Size(256, 31);
            textBox2.TabIndex = 1;
            // 
            // textBox3
            // 
            textBox3.Anchor = AnchorStyles.None;
            textBox3.Location = new Point(150, 118);
            textBox3.Name = "textBox3";
            textBox3.Size = new Size(256, 31);
            textBox3.TabIndex = 2;
            // 
            // textBox4
            // 
            textBox4.Anchor = AnchorStyles.None;
            textBox4.Location = new Point(150, 163);
            textBox4.Name = "textBox4";
            textBox4.Size = new Size(256, 31);
            textBox4.TabIndex = 3;
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.None;
            label1.Location = new Point(26, 28);
            label1.Name = "label1";
            label1.Size = new Size(110, 31);
            label1.TabIndex = 7;
            label1.Text = "Ad";
            label1.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // label2
            // 
            label2.Anchor = AnchorStyles.None;
            label2.Location = new Point(26, 73);
            label2.Name = "label2";
            label2.Size = new Size(110, 31);
            label2.TabIndex = 8;
            label2.Text = "Soyad";
            label2.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // label3
            // 
            label3.Anchor = AnchorStyles.None;
            label3.Location = new Point(26, 118);
            label3.Name = "label3";
            label3.Size = new Size(110, 31);
            label3.TabIndex = 9;
            label3.Text = "E-posta";
            label3.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // label4
            // 
            label4.Anchor = AnchorStyles.None;
            label4.Location = new Point(26, 163);
            label4.Name = "label4";
            label4.Size = new Size(110, 31);
            label4.TabIndex = 10;
            label4.Text = "Parola";
            label4.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // label5
            // 
            label5.Anchor = AnchorStyles.None;
            label5.Location = new Point(26, 208);
            label5.Name = "label5";
            label5.Size = new Size(110, 31);
            label5.TabIndex = 11;
            label5.Text = "Favori tür";
            label5.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // comboBox1
            // 
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.FormattingEnabled = true;
            comboBox1.Items.AddRange(new object[] { "Macera", "Dram", "Komedi", "Gerilim", "Korku", "Bilim kurgu", "Belgesel", "Animasyon" });
            comboBox1.Anchor = AnchorStyles.None;
            comboBox1.Location = new Point(150, 208);
            comboBox1.Name = "comboBox1";
            comboBox1.Size = new Size(256, 33);
            comboBox1.TabIndex = 4;
            // 
            // btnRegister
            // 
            btnRegister.Anchor = AnchorStyles.None;
            btnRegister.Location = new Point(150, 247);
            btnRegister.Name = "btnRegister";
            btnRegister.Size = new Size(256, 43);
            btnRegister.TabIndex = 5;
            btnRegister.Text = "Kayıt ol";
            btnRegister.UseVisualStyleBackColor = false;
            btnRegister.FlatStyle = FlatStyle.Flat;
            btnRegister.FlatAppearance.BorderSize = 0;
            btnRegister.BackColor = Color.FromArgb(50, 99, 88);
            btnRegister.ForeColor = Color.White;
            btnRegister.Click += btnRegister_Click;
            // 
            // Register
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = SystemColors.Control;
            BackColor = Color.FromArgb(28, 35, 43);
            ForeColor = Color.WhiteSmoke;
            ClientSize = new Size(432, 306);
            Controls.Add(btnRegister);
            Controls.Add(comboBox1);
            Controls.Add(label5);
            Controls.Add(label4);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(textBox4);
            Controls.Add(textBox3);
            Controls.Add(textBox2);
            Controls.Add(textBox1);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = Size;
            MinimizeBox = false;
            Name = "Register";
            StartPosition = FormStartPosition.CenterParent;
            Text = "LetterBox • Hesap oluştur";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox textBox1;
        private TextBox textBox2;
        private TextBox textBox3;
        private TextBox textBox4;
        private Label label1;
        private Label label2;
        private Label label3;
        private Label label4;
        private Label label5;
        private ComboBox comboBox1;
        private Button btnRegister;
    }
}