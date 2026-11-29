using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace RSSReaderWPF
{
    /// <summary>
    /// Bold for a folder, normal for a feed.
    /// </summary>
    /// <remarks>
    /// Weight rather than colour, deliberately. The tree used to colour folders dark blue as well,
    /// which sits unreadably against the background of a Windows high contrast theme, and says
    /// nothing at all to a colour-blind user or to a screen reader. Anything that distinguishes
    /// one kind of row from another here has to survive both.
    /// </remarks>
    public class BoolToFontWeightConverter : IValueConverter
    {
        public static readonly BoolToFontWeightConverter Instance = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is true ? FontWeights.Bold : FontWeights.Normal;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException("One-way only.");
    }

    /// <summary>
    /// Whether a feed tree node is the tree's tab stop: the selected node, or the first top-level
    /// node while nothing is selected.
    /// </summary>
    /// <remarks>
    /// Takes, in order: the node's <c>IsSelected</c>, the tree's <c>SelectedItem</c>, the node's
    /// data item, and the tree itself.
    ///
    /// <para>One stop, chosen from the selection, rather than every node a stop and WPF left to
    /// remember which one had focus last. That memory lives on the nearest focus group, so a feed
    /// inside a folder was forgotten and Tab back in went to the first row (#66); and kept on the
    /// tree instead, collapsing the folder holding the remembered feed made Tab skip the tree
    /// altogether, because WPF does not fall back from a hidden node. Collapsing a folder always
    /// moves the selection out to the folder, so the selected node is always one that can be seen,
    /// and it is the node F6 and Ctrl+1 already go to.</para>
    ///
    /// <para>The first-node fallback is re-evaluated only when a container is made, because nothing
    /// in the binding changes when <c>Items[0]</c> does. <c>ShowFeedList</c> replaces the list with
    /// Clear and Add, which makes every container new. An in-place Insert, Move or Remove at index 0
    /// while nothing is selected would leave the wrong node as the stop, or none.</para>
    /// </remarks>
    public class FeedTreeTabStopConverter : IMultiValueConverter
    {
        public static readonly FeedTreeTabStopConverter Instance = new();

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 4) return false;
            if (values[0] is true) return true;
            return values[1] is null
                && values[3] is System.Windows.Controls.TreeView { Items.Count: > 0 } tree
                && ReferenceEquals(tree.Items[0], values[2]);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
            throw new NotSupportedException("One-way only.");
    }
}
