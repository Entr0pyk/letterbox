namespace LetterBox;

partial class ErrorView
{
    internal FlowLayoutPanel content;
    internal Label message;
    internal Button retry;

    private void InitializeComponent()
    {
        content = new FlowLayoutPanel();
        message = new Label();
        retry = new Button();
        SuspendLayout();
        content.Name = "content";
        content.AutoSize = false;
        content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        content.WrapContents = false;
        content.Dock = DockStyle.Fill;
        content.AutoScroll = true;
        content.Padding = new Padding(14);
        content.FlowDirection = FlowDirection.TopDown;
        message.Name = "message";
        message.AutoSize = true;
        message.Margin = new Padding(5, 7, 8, 5);
        message.UseMnemonic = false;
        message.Text = "Veriler açılamadı. MySQL bağlantısını ve veritabanı kurulumunu kontrol et.";
        message.Font = new Font("Segoe UI", 10F);
        message.MaximumSize = new Size(600, 0);
        retry.Name = "retry";
        retry.AutoSize = true;
        retry.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        retry.FlatStyle = FlatStyle.Flat;
        retry.BackColor = Color.FromArgb(39, 49, 61);
        retry.ForeColor = Color.White;
        retry.Padding = new Padding(8, 3, 8, 3);
        retry.UseMnemonic = false;
        retry.FlatAppearance.BorderSize = 0;
        retry.Text = "Tekrar dene";
        Name = "ErrorView";
        BackColor = Color.FromArgb(28, 35, 43);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(8F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(840, 480);
        Controls.Add(content);
        content.Controls.Add(message);
        content.Controls.Add(retry);
        ResumeLayout(false);
        PerformLayout();
    }
}
