namespace LetterBox;

partial class ListsView
{
    internal FlowLayoutPanel content;
    internal FlowLayoutPanel header;
    internal Label heading;
    internal Button createList;
    internal FlowLayoutPanel items;

    private void InitializeComponent()
    {
        content = new FlowLayoutPanel();
        header = new FlowLayoutPanel();
        heading = new Label();
        createList = new Button();
        items = new FlowLayoutPanel();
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
        heading.Text = "Listelerim";
        heading.Font = new Font("Segoe UI", 17F);
        createList.Name = "createList";
        createList.AutoSize = true;
        createList.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        createList.FlatStyle = FlatStyle.Flat;
        createList.BackColor = Color.FromArgb(39, 49, 61);
        createList.ForeColor = Color.White;
        createList.Padding = new Padding(8, 3, 8, 3);
        createList.UseMnemonic = false;
        createList.FlatAppearance.BorderSize = 0;
        createList.Text = "+ Liste oluştur";
        items.Name = "items";
        items.AutoSize = true;
        items.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        items.WrapContents = false;
        items.FlowDirection = FlowDirection.TopDown;
        Name = "ListsView";
        BackColor = Color.FromArgb(28, 35, 43);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(8F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(840, 480);
        Controls.Add(content);
        content.Controls.Add(header);
        header.Controls.Add(heading);
        header.Controls.Add(createList);
        content.Controls.Add(items);
        ResumeLayout(false);
        PerformLayout();
    }
}
