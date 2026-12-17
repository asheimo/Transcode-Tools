// ============================================================
// ListFill.cs
// ------------------------------------------------------------
// Gives one column of a ListView's GridView whatever width the other
// columns leave, so the last column sits at the list's right edge with
// no empty strip after it (Andy, 2026-12-01: the disc list's Status and
// the drive list's Disc). A GridView only knows fixed widths, so the
// column is sized again whenever the list's visible width changes (the
// window, a splitter, a scroll bar appearing) or another column is
// resized by hand. The lists never scroll sideways (their XAML turns
// the sideways scroll bar off), so the columns always fit.
// ============================================================

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TranscodeTools;

public static class ListFill
{
    // Narrower than this and the column stops shrinking; the last column
    // is then cut off at the list's edge.
    private const double MinWidth = 60;

    // Room left for the row's own border and padding, which the column
    // widths don't include.
    private const double RowEdges = 6;

    public static void Attach(ListView list, GridViewColumn fill)
    {
        var view = (GridView)list.View;
        ScrollViewer? scroller = null;

        void Size()
        {
            if (scroller == null) return;
            var others = view.Columns.Where(c => !ReferenceEquals(c, fill)).Sum(c => c.ActualWidth);
            var width = Math.Max(MinWidth, Math.Floor(scroller.ViewportWidth - others - RowEdges));
            if (Math.Abs(fill.Width - width) > 0.5) fill.Width = width;
        }

        list.Loaded += (_, _) =>
        {
            if (scroller != null) return;
            scroller = FindScroller(list);
            if (scroller == null) return;
            scroller.ScrollChanged += (_, e) => { if (e.ViewportWidthChange != 0) Size(); };
            Size();
        };

        var width = DependencyPropertyDescriptor.FromProperty(GridViewColumn.WidthProperty, typeof(GridViewColumn));
        foreach (var column in view.Columns.Where(c => !ReferenceEquals(c, fill)))
            width.AddValueChanged(column, (_, _) => Size());
    }

    private static ScrollViewer? FindScroller(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ScrollViewer found) return found;
            if (FindScroller(child) is { } deeper) return deeper;
        }
        return null;
    }
}
