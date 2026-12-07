namespace LetterBox;

partial class ListNameDialog
{
    internal FlowLayoutPanel content;
    internal TextBox listName;
    internal Button save;

    private void InitializeComponent()
    {
        content = new FlowLayoutPanel();
        listName = new TextBox();
        save = new Button();
        SuspendLayout();
        content.Name = "content";
        content.AutoSize = false;
        content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        content.WrapContents = false;
        content.Dock = DockStyle.Fill;
        content.AutoScroll = true;
        content.Padding = new Padding(14);
        content.FlowDirection = FlowDirection.TopDown;
        listName.Name = "listName";
        listName.Width = 340;
        listName.MaxLength = 100;
        listName.PlaceholderText = "Liste adı";
        save.Name = "save";
        save.AutoSize = true;
        save.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        save.FlatStyle = FlatStyle.Flat;
        save.BackColor = Color.FromArgb(39, 49, 61);
        save.ForeColor = Color.White;
        save.Padding = new Padding(8, 3, 8, 3);
        save.UseMnemonic = false;
        save.FlatAppearance.BorderSize = 0;
        save.Text = "Kaydet";
        save.DialogResult = DialogResult.OK;
        Name = "ListNameDialog";
        BackColor = Color.FromArgb(28, 35, 43);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(8F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        Text = "Liste adı";
        ClientSize = new Size(400, 145);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(content);
        content.Controls.Add(listName);
        content.Controls.Add(save);
        ResumeLayout(false);
        PerformLayout();
    }
}
