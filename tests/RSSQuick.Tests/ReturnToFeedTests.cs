using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using RSSReaderWPF;

namespace RSSQuick.Tests;

/// <summary>
/// Coming back to the feed tree lands on the feed you were on, wherever it sits in the tree (#66),
/// and the tree is always in the tab ring.
/// </summary>
/// <remarks>
/// The tree's one tab stop is its selected node (<see cref="FeedTreeTabStopConverter"/>). Before
/// that, every node was a stop and WPF remembered which had focus last, on the nearest focus group:
/// a TreeViewItem defaults <c>KeyboardNavigation.TabNavigation</c> to None, so a feed inside a
/// folder was remembered by the folder and Tab back in went to the tree's first row. Making the
/// nodes Continue alone, the first fix tried, moved that memory onto the tree, and then collapsing
/// the folder holding the remembered feed made Tab skip the tree entirely. The tab ring tests never
/// saw either, because their feeds are all at the top level.
/// </remarks>
[Collection(WpfCollection.Name)]
public class ReturnToFeedTests
{
    /// <summary>"Top feed", then "Folder" holding "Inner one", "Inner two" and "Subfolder" (holding "Deep").</summary>
    private static (FeedItem top, FeedItem folder) Tree(Func<string, string> url)
    {
        var top = new FeedItem { Title = "Top feed", Url = url("top") };
        var folder = new FeedItem { Title = "Folder", IsCategory = true };
        var subfolder = new FeedItem { Title = "Subfolder", IsCategory = true };
        folder.Children.Add(new FeedItem { Title = "Inner one", Url = url("inner-one") });
        folder.Children.Add(new FeedItem { Title = "Inner two", Url = url("inner-two") });
        folder.Children.Add(subfolder);
        subfolder.Children.Add(new FeedItem { Title = "Deep", Url = url("deep") });
        return (top, folder);
    }

    private static (FeedItem top, FeedItem folder) OfflineTree() => Tree(n => $"http://127.0.0.1/{n}");

    private static TreeViewItem Expand(FocusHarness ui, ItemsControl parent, int index)
    {
        var node = Node(parent, index);
        node.IsExpanded = true;
        ui.FeedTree.UpdateLayout();
        ui.Drain();
        return node;
    }

    private static TreeViewItem Node(ItemsControl parent, int index) =>
        (TreeViewItem)parent.ItemContainerGenerator.ContainerFromIndex(index)!;

    private static void SelectAndFocus(FocusHarness ui, TreeViewItem node)
    {
        node.IsSelected = true;
        node.Focus();
        ui.Drain();
    }

    /// <summary>Shift+Tab from the first headline, and asserts where it landed.</summary>
    private static void AssertShiftTabFromHeadlineReaches(FocusHarness ui, TreeViewItem expected)
    {
        ui.FocusItem(ui.Headlines, 0);
        ui.Move(forward: false);

        Assert.True(ReferenceEquals(expected, ui.Focused),
            $"Shift+Tab from a headline landed on {FocusHarness.Describe(ui.Focused)}, " +
            $"not on {FocusHarness.Describe(expected)}.");
    }

    /// <summary>Tab from Import until focus is in the feed tree, and asserts where it landed.</summary>
    private static void AssertTabFromImportReaches(FocusHarness ui, TreeViewItem expected)
    {
        ui.ImportButton.Focus();
        ui.Drain();
        var visited = new System.Collections.Generic.List<string>();
        for (var i = 0; i < 8 && !FocusHarness.IsWithin(ui.FeedTree, ui.Focused); i++)
        {
            ui.Move(forward: true);
            visited.Add(FocusHarness.Describe(ui.Focused));
        }

        Assert.True(ReferenceEquals(expected, ui.Focused),
            $"Tab from Import should reach {FocusHarness.Describe(expected)}, but went " +
            string.Join(" -> ", visited));
    }

    // ── the reported bug ──────────────────────────────────────────────────────

    [WpfFact]
    public void ShiftTab_after_loading_a_feed_inside_a_folder_returns_to_that_feed()
    {
        using var server = new LocalFeedServer();
        using var ui = new FocusHarness(populate: false);
        var (top, folder) = Tree(n =>
            server.Serve($"{n}.xml", SampleFeed.WithItems(n, $"{n} story one", $"{n} story two")).ToString());
        ui.SetFeeds(top, folder);
        var innerTwo = Node(Expand(ui, ui.FeedTree, 1), 1);

        ui.PressEnterOnFeed(innerTwo);
        ui.PumpUntil(() => ui.Headlines.Items.Count == 2, "the feed inside the folder to load");
        Assert.IsType<ListBoxItem>(ui.Focused);

        ui.Move(forward: false);

        Assert.True(ReferenceEquals(innerTwo, ui.Focused),
            $"Shift+Tab from the headlines landed on {FocusHarness.Describe(ui.Focused)}, " +
            $"not on the feed that was loaded, {FocusHarness.Describe(innerTwo)}.");
    }

    [WpfFact]
    public void ShiftTab_from_a_headline_returns_to_a_top_level_feed()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(folder, top);
        var topNode = Node(ui.FeedTree, 1);
        SelectAndFocus(ui, topNode);

        AssertShiftTabFromHeadlineReaches(ui, topNode);
    }

    [WpfFact]
    public void ShiftTab_from_a_headline_returns_to_a_feed_two_folders_deep()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        var deep = Node(Expand(ui, Expand(ui, ui.FeedTree, 1), 2), 0);
        SelectAndFocus(ui, deep);

        AssertShiftTabFromHeadlineReaches(ui, deep);
    }

    [WpfFact]
    public void Tab_from_the_buttons_returns_to_a_feed_inside_a_folder()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        var innerTwo = Node(Expand(ui, ui.FeedTree, 1), 1);
        SelectAndFocus(ui, innerTwo);

        AssertTabFromImportReaches(ui, innerTwo);
    }

    // ── what the first fix broke: a remembered node hidden by a collapse ──────

    [WpfFact]
    public void Collapsing_the_folder_from_outside_the_tree_leaves_the_folder_as_the_stop()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        var folderNode = Expand(ui, ui.FeedTree, 1);
        SelectAndFocus(ui, Node(folderNode, 1));
        ui.FocusItem(ui.Headlines, 0);

        // The way a mouse click on the expander, or Narrator or Voice Access, collapses it: focus
        // stays where it is, in the headlines.
        folderNode.IsExpanded = false;
        ui.FeedTree.UpdateLayout();
        ui.Drain();

        AssertShiftTabFromHeadlineReaches(ui, folderNode);
    }

    [WpfFact]
    public void Collapsing_through_UI_Automation_leaves_the_folder_as_the_stop()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        var folderNode = Expand(ui, ui.FeedTree, 1);
        SelectAndFocus(ui, Node(folderNode, 1));
        ui.FocusItem(ui.Headlines, 0);

        var peer = UIElementAutomationPeer.CreatePeerForElement(folderNode);
        ((IExpandCollapseProvider)peer.GetPattern(PatternInterface.ExpandCollapse)).Collapse();
        ui.FeedTree.UpdateLayout();
        ui.Drain();

        AssertTabFromImportReaches(ui, folderNode);
    }

    [WpfFact]
    public void Collapsing_a_folder_two_levels_up_leaves_that_folder_as_the_stop()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        var folderNode = Expand(ui, ui.FeedTree, 1);
        SelectAndFocus(ui, Node(Expand(ui, folderNode, 2), 0));
        ui.FocusItem(ui.Headlines, 0);

        folderNode.IsExpanded = false;
        ui.FeedTree.UpdateLayout();
        ui.Drain();

        AssertShiftTabFromHeadlineReaches(ui, folderNode);
    }

    // ── no selection, and a new list ─────────────────────────────────────────

    /// <summary>
    /// What <c>ShowFeedList</c> does for Import and Use Starter Feed List: empties the collection
    /// the tree is bound to and refills it. <c>ItemsSource</c> stays the same object, so WPF does
    /// not select the first node as it does when <c>ItemsSource</c> is set, and if the selected
    /// node was in the old list nothing is selected afterwards.
    /// </summary>
    private static void ReplaceList(FocusHarness ui, ObservableCollection<FeedItem> bound, params FeedItem[] roots)
    {
        bound.Clear();
        foreach (var root in roots) bound.Add(root);
        ui.FeedTree.UpdateLayout();
        ui.Drain();
    }

    [WpfFact]
    public void A_new_list_replacing_one_with_a_feed_selected_in_a_folder_has_the_first_node_as_its_stop()
    {
        using var ui = new FocusHarness();
        var bound = new ObservableCollection<FeedItem>();
        ui.FeedTree.ItemsSource = bound;
        var (top, folder) = OfflineTree();
        ReplaceList(ui, bound, top, folder);
        SelectAndFocus(ui, Node(Expand(ui, ui.FeedTree, 1), 1));
        ui.FocusItem(ui.Headlines, 0);

        var (newTop, newFolder) = OfflineTree();
        newTop.Title = "New top";
        ReplaceList(ui, bound, newFolder, newTop);

        Assert.Null(ui.FeedTree.SelectedItem);
        AssertShiftTabFromHeadlineReaches(ui, Node(ui.FeedTree, 0));
        AssertTabFromImportReaches(ui, Node(ui.FeedTree, 0));
    }

    [WpfFact]
    public void Selecting_after_a_new_list_moves_the_stop_off_the_first_node()
    {
        using var ui = new FocusHarness();
        var bound = new ObservableCollection<FeedItem>();
        ui.FeedTree.ItemsSource = bound;
        var (top, folder) = OfflineTree();
        ReplaceList(ui, bound, top, folder);
        SelectAndFocus(ui, Node(ui.FeedTree, 0));
        ui.ImportButton.Focus();
        ui.Drain();
        var (newTop, newFolder) = OfflineTree();
        ReplaceList(ui, bound, newTop, newFolder);

        var innerOne = Node(Expand(ui, ui.FeedTree, 1), 0);
        SelectAndFocus(ui, innerOne);

        Assert.False(Node(ui.FeedTree, 0).IsTabStop, "The first node stayed a tab stop after another was selected.");
        AssertShiftTabFromHeadlineReaches(ui, innerOne);
    }

    // ── what must not change ─────────────────────────────────────────────────

    [WpfFact]
    public void Tab_from_a_feed_inside_a_folder_leaves_the_tree()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        SelectAndFocus(ui, Node(Expand(ui, ui.FeedTree, 1), 1));

        ui.Move(forward: true);

        Assert.True(FocusHarness.IsWithin(ui.Headlines, ui.Focused),
            $"Tab from a feed inside a folder should go to the headlines, but landed on " +
            $"{FocusHarness.Describe(ui.Focused)}.");
    }

    [WpfFact]
    public void ShiftTab_from_a_feed_inside_a_folder_leaves_the_tree()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        SelectAndFocus(ui, Node(Expand(ui, ui.FeedTree, 1), 1));

        ui.Move(forward: false);

        Assert.Same(ui.ImportButton, ui.Focused);
    }

    [WpfFact]
    public void An_expanded_tree_is_still_one_tab_stop()
    {
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        Expand(ui, Expand(ui, ui.FeedTree, 1), 2);
        ui.ImportButton.Focus();
        ui.Drain();

        var forward = ui.WalkRing(forward: true);
        ui.ImportButton.Focus();
        ui.Drain();
        var backward = ui.WalkRing(forward: false);

        Assert.Equal(1, forward.Count(s => s.StartsWith("feed ", StringComparison.Ordinal)));
        Assert.Equal(1, backward.Count(s => s.StartsWith("feed ", StringComparison.Ordinal)));
    }

    [WpfFact]
    public void Every_node_can_still_take_keyboard_focus()
    {
        // IsTabStop decides only whether Tab stops on a node. Arrow keys, F6 and screen readers
        // need every node focusable, and UI Automation reports that, not IsTabStop.
        using var ui = new FocusHarness();
        var (top, folder) = OfflineTree();
        ui.SetFeeds(top, folder);
        var folderNode = Expand(ui, ui.FeedTree, 1);

        foreach (var node in new[] { Node(ui.FeedTree, 0), folderNode, Node(folderNode, 0), Node(folderNode, 1) })
        {
            Assert.True(node.Focusable);
            Assert.True(UIElementAutomationPeer.CreatePeerForElement(node).IsKeyboardFocusable(),
                $"{FocusHarness.Describe(node)} is not keyboard focusable for UI Automation.");
        }
    }
}
