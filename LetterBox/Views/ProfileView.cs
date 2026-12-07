namespace LetterBox;

internal partial class ProfileView : UserControl
{
    public ProfileView()
    {
        InitializeComponent();
        content.SizeChanged += (_, _) => ArrangeColumns();
        ArrangeColumns();
    }
    internal void ArrangeColumns()
    {
        int width = Math.Max(180, content.ClientSize.Width - content.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 8);
        bool wide = width >= LogicalToDeviceUnits(800);
        int gap = wide ? LogicalToDeviceUnits(24) : 0;
        int left = wide ? (width - gap) * 55 / 100 : width;
        int right = wide ? width - left - gap : width;
        sections.FlowDirection = wide ? FlowDirection.LeftToRight : FlowDirection.TopDown;
        libraryColumn.Margin = new Padding(0, 0, gap, wide ? 0 : 12);
        libraryColumn.MinimumSize = libraryColumn.MaximumSize = new Size(left, 0);
        feedColumn.MinimumSize = feedColumn.MaximumSize = new Size(right, 0);
        cards.MinimumSize = cards.MaximumSize = new Size(Math.Max(1, left - cards.Margin.Horizontal), 0);
        int textWidth = Math.Max(1, right - feedColumn.Padding.Horizontal - 12);
        reviews.MinimumSize = reviews.MaximumSize = activity.MinimumSize = activity.MaximumSize = new Size(textWidth, 0);
        foreach (var host in new[] { reviews, activity })
            foreach (Control label in host.Controls)
                label.MaximumSize = new Size(Math.Max(1, textWidth - label.Margin.Horizontal), 0);
    }
}
