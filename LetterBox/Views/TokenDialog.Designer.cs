namespace LetterBox;

partial class TokenDialog
{
    internal FlowLayoutPanel content;
    internal Label feedback;
    internal TextBox token;
    internal Button verify;

    private void InitializeComponent()
    {
        content = new FlowLayoutPanel();
        feedback = new Label();
        token = new TextBox();
        verify = new Button();
        SuspendLayout();
        content.Name = "content";
        content.AutoSize = false;
        content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        content.WrapContents = false;
        content.Dock = DockStyle.Fill;
        content.AutoScroll = true;
        content.Padding = new Padding(14);
        content.FlowDirection = FlowDirection.TopDown;
        feedback.Name = "feedback";
        feedback.AutoSize = true;
        feedback.Margin = new Padding(5, 7, 8, 5);
        feedback.UseMnemonic = false;
        feedback.Text = "TMDB ayarlarındaki API Read Access Token değerini yapıştır.";
        feedback.Font = new Font("Segoe UI", 10F);
        feedback.MaximumSize = new Size(445, 0);
        token.Name = "token";
        token.Width = 440;
        token.UseSystemPasswordChar = true;
        verify.Name = "verify";
        verify.AutoSize = true;
        verify.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        verify.FlatStyle = FlatStyle.Flat;
        verify.BackColor = Color.FromArgb(39, 49, 61);
        verify.ForeColor = Color.White;
        verify.Padding = new Padding(8, 3, 8, 3);
        verify.UseMnemonic = false;
        verify.FlatAppearance.BorderSize = 0;
        verify.Text = "Doğrula ve kaydet";
        Name = "TokenDialog";
        BackColor = Color.FromArgb(28, 35, 43);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(8F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        Text = "TMDB bağlantısı";
        ClientSize = new Size(500, 210);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(content);
        content.Controls.Add(feedback);
        content.Controls.Add(token);
        content.Controls.Add(verify);
        ResumeLayout(false);
        PerformLayout();
    }
}
