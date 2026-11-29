using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using RSSReaderWPF;

namespace RSSQuick.Tests;

/// <summary>
/// The rule that picks the feed tree's one tab stop, apart from the window. ReturnToFeedTests
/// measures what it does to Tab; this pins the rule itself, including the values a binding passes
/// before it has resolved.
/// </summary>
[Collection(WpfCollection.Name)]
public class FeedTreeTabStopConverterTests
{
    private static bool Convert(params object?[] values) =>
        (bool)FeedTreeTabStopConverter.Instance.Convert(
            values!, typeof(bool), parameter: null!, CultureInfo.InvariantCulture);

    private static TreeView TreeOf(params FeedItem[] items)
    {
        var tree = new TreeView();
        foreach (var item in items) tree.Items.Add(item);
        return tree;
    }

    [WpfFact]
    public void The_selected_node_is_the_stop()
    {
        var first = new FeedItem { Title = "First" };
        var second = new FeedItem { Title = "Second" };
        var tree = TreeOf(first, second);

        Assert.True(Convert(true, second, second, tree));
        Assert.False(Convert(false, second, first, tree));
    }

    [WpfFact]
    public void With_nothing_selected_only_the_first_node_is_the_stop()
    {
        var first = new FeedItem { Title = "First" };
        var second = new FeedItem { Title = "Second" };
        var tree = TreeOf(first, second);

        Assert.True(Convert(false, null, first, tree));
        Assert.False(Convert(false, null, second, tree));
    }

    [WpfFact]
    public void A_node_inside_a_folder_is_never_the_fallback()
    {
        var folder = new FeedItem { Title = "Folder", IsCategory = true };
        var inner = new FeedItem { Title = "Inner" };
        folder.Children.Add(inner);

        Assert.False(Convert(false, null, inner, TreeOf(folder)));
    }

    [WpfFact]
    public void Unresolved_bindings_and_short_input_are_not_a_stop()
    {
        var first = new FeedItem { Title = "First" };
        var tree = TreeOf(first);

        Assert.False(Convert(DependencyProperty.UnsetValue, DependencyProperty.UnsetValue, first, tree));
        Assert.False(Convert(false, null, first, DependencyProperty.UnsetValue));
        Assert.False(Convert(false, null, first, TreeOf()));
        Assert.False(Convert(true, null, first));
    }
}
