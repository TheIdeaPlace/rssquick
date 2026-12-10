# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

RSS Quick — a Windows-only WPF RSS reader (.NET 10) built accessibility-first for screen reader and braille display users. Two panels: a feed TreeView and a headlines ListBox; articles open in the system browser rather than an embedded control. No cache and no settings file — feeds come from an OPML file and content is always fetched fresh. The one thing kept between runs is the reader's saved default feed list (see Startup below). The one request that is not a feed is the check for a newer version a few seconds after startup (see Updates below).

Naming is split on purpose: the C# namespace and project file are `RSSReaderWPF`, the assembly and executable are `RSSQuick` (via `<AssemblyName>`). Keep the namespace as-is.

`docs/IMPROVEMENT-PLAN.md` is the current review of what is wrong and what to do about it, in priority order. Read it before starting substantial work — it will usually say whether the thing you are about to touch is already accounted for.

## Build and run

```bash
dotnet run
```

| Command | Does |
|---|---|
| `run.cmd` | Release build + run — the normal dev loop |
| `build.cmd [debug\|release\|test\|clean]` | Debug is the default |
| `build.cmd test` | `dotnet test tests/RSSQuick.Tests/RSSQuick.Tests.csproj` |
| `package.cmd [x64\|arm64]` | Installer + portable ZIP into `artifacts/`, and the update feed into `artifacts/releases/`, both architectures by default |

`package.cmd` wraps `build/publish.ps1`, which is kept PowerShell 5.1-compatible on purpose, so it runs under Windows PowerShell as well as pwsh 7. The installer is Velopack's Setup.exe, built by `vpk pack`; vpk is a local tool pinned in `.config/dotnet-tools.json` and restored by the script, so there is nothing to install.

Version lives in `VERSION` and nowhere else. `Directory.Build.props` reads it into the assembly version and `build/publish.ps1` reads it for artefact filenames. `build/prepare-release.ps1 <x.y.z>` is the only thing that should write it.

## Architecture

The application lives in `src/RSSQuick/`:

```
Models/         FeedItem, ArticleItem (with the FromSyndication factory)
Services/       FeedLoader, FeedText, OpmlParser, OpmlEditor, FeedDiscovery,
                HeadlineSearch, TextScale, SavedFeedList, ReleaseCheck,
                AppUpdater (Velopack), PreviousInstall, PackageIdentity
ViewModels/     MainViewModel, RelayCommand
Converters.cs   IValueConverters, exposed as static Instance singletons and
                referenced from XAML via {x:Static}
Program.cs      the entry point: Velopack first, then WPF
MainWindow.*    the window, and all the focus management; MainWindow.Commands.cs
                holds the menu bar's handlers and search, subscribe, remove, export
InputDialog.cs  the one-field modal used by Search All Feeds and Subscribe to Feed
```

`MainWindow.xaml.cs` is ~800 lines and is now almost entirely focus and event handling. Everything in `Services/` is a pure function or a stateless static, which is why it is all directly tested.

Flow:

1. **Startup** — `LoadDefaultOpml()` calls `StartupFeedList.Choose()`, which opens the reader's saved default (`%APPDATA%\RSSQuick\Default.opml`) if there is a readable one, and otherwise the starter list from `FindStarterOpml()`: the working directory first (so a portable copy uses the list beside it) then `AppContext.BaseDirectory` (so a Start Menu shortcut, whose working directory is not guaranteed, still finds the installed list). The saved list must come first, because the installed build always has the shipped `RSS.opml` beside it. An unreadable saved list is reported and left in place, never deleted. Missing file is not an error; focus goes to the Import button.
2. **OPML → tree** — `OpmlParser.Parse()` walks `<outline>` elements recursively into a `FeedItem` tree. An outline with an `xmlUrl` is a feed, anything else is a folder; nesting is arbitrary depth, and feeds listed loose at the top level are gathered into an "Uncategorized" folder so every feed sits at the same kind of level.
3. **Feed → headlines** — Enter in the tree calls `LoadFeedAsync` (one feed) or `LoadAllFeedsInCategoryAsync` (a folder). Both call `BeginLoad`, which cancels whatever load was already running, then hand off to `FeedLoader`. A folder fetches six feeds at a time and reports per-feed failures rather than failing as a whole.
4. **Headline → browser** — Enter or Alt+B runs `Process.Start` on the article link.
5. **Updates** — `Program.Main` runs `VelopackApp.Build().Run()` before WPF starts (Setup launches the executable with its own arguments to install and update, and that call handles them and exits), then retires any old Inno Setup install. Five seconds after the window opens, `App.OfferUpdateAsync` asks `AppUpdater`: an installed copy checks and downloads through Velopack and installs on exit; a portable or dev copy only asks `ReleaseCheck` whether GitHub has something newer. Either way the window gets `ShowUpdate`. The check lives in App, not the window, so the tests — which build windows directly — never reach GitHub.

6. **Search, subscribe, remove, export** — Search All Feeds fetches every feed in the tree (once each, by address) through `FeedLoader.LoadFolderAsync` and keeps what `HeadlineSearch` matches; it goes through `BeginLoad`/`ShowArticles` like any load, and `_currentSearch` is what F5 re-runs. Subscribing runs `FeedDiscovery` (a feed address, or a web page's `<link rel="alternate">`), then `OpmlEditor` edits the list's own XML at the node's `FeedItem.OutlinePath` — never rebuilding the file from the tree — and the result is saved as the default at once, so a subscription cannot be lost at exit. Each command is split: the dialog half is untestable, the `internal` half (`SearchAsync`, `SubscribeAsync`, `RemoveFeed`, `ExportFeedList(path)`) is what the tests call.

### Traps this codebase has already fallen into

- **The two load paths used to build articles independently** and drifted every time either was touched — title cleaning applied on one path only (the original braille bug), then differing date formats. `ArticleItem.FromSyndication` is now the only place a syndication item becomes an article. Keep it that way.
- **`SyndicationItem.PublishDate` throws from its getter** when the feed's date is malformed, rather than returning a default. `PickDate` catches it. Reading any syndication date property unguarded reintroduces "one bad entry loses the whole feed".
- **`HttpClient` reports its own timeout as `TaskCanceledException`**, which derives from `OperationCanceledException`. Every `catch (OperationCanceledException)` here is filtered on `IsCancellationRequested` for our own token, so a timeout is reported as a failure rather than swallowed as a user cancellation. Dropping that filter brings back "one slow feed kills the folder".
- **Control characters in headline text are replaced with a space, not deleted.** Tabs and newlines fall in that range and are usually separating words.
- **`System.Version` treats a missing part as less than zero**, so the assembly's 1.2.0.0 is "newer" than the tag's 1.2.0 and every copy would be offered its own release. `ReleaseCheck.Normalize` makes both three parts; compare nothing else.
- **The x64 update channel is Velopack's default `win` and must never be renamed.** Every installed x64 copy polls `releases.win.json` on GitHub; a new name strands them all on their current version, silently. ARM64 is `win-arm64`. The same rule QuickMail learned.
- **The `Velopack` package and the `vpk` tool move in lockstep**, like xunit.v3 and StaFact: the library reads what the tool writes. Dependabot's `velopack` group bumps both.

### Accessibility constraints — treat these as load-bearing

- **Neither items control is its own tab stop.** `IsTabStop="False"` on both `FeedTree` and `HeadlinesList`, so each panel is a single stop that lands on an item. The headlines list does it with `TabNavigation="Once"`, every `ListBoxItem` being a stop. The tree is different (#66), and it took two attempts:
  - **The tree's one stop is its selected node.** `FeedTreeTabStopConverter` binds `TreeViewItem.IsTabStop` to that, or to the first node while nothing is selected (unlike `ListBoxItem`, a `TreeViewItem` is not a stop by default). Collapsing always moves the selection out to the folder, so the stop is always a visible node. The tree is `TabNavigation="Local"`. Every node is `Continue`, because with the default `None` Tab could not reach a selected node inside a folder at all. Don't go back to every node being a stop and letting `Once` remember the last one:
    - A `TreeViewItem` defaults to `TabNavigation="None"`, so each folder kept that memory itself, and Tab back into the tree went to its first row.
    - With the nodes `Continue`, the memory moved onto the tree. Then collapsing the folder that held the remembered node, from outside the tree, made Tab skip the tree entirely.
  - **The first-node fallback is only re-evaluated when containers are made.** `ShowFeedList` replaces the list with Clear and Add, which makes all-new containers. An in-place Insert, Move or Remove at index 0 while nothing is selected would leave the wrong node as the stop, or none.
  - **Not `Continue` on the tree itself**, which stops it being a group: its `TabIndex` then no longer places it, and its node sorts to the end of the ring. `ReturnToFeedTests` measures all of this.
  - Setting `IsTabStop="True"` on either container (the TreeView or the ListBox) reintroduces the 1.1.0 Shift+Tab bug: focus lands on a container that reports no name, value or state, and the `GotFocus` handler pushes it straight back in, so Shift+Tab appears to do nothing. `tests/RSSQuick.Tests/TabOrderTests.cs` measures this — every test there was verified to fail against the unfixed window.
- **Every data-bound item needs a name, twice over.** A `TreeViewItem`, `ListBoxItem` or `ComboBoxItem` built from a data object is named for UI Automation by that object's `ToString` unless its `ItemContainerStyle` binds `AutomationProperties.Name`, and that is the class name: the feed tree shipped in 1.4.0 reading "RSSReaderWPF.FeedItem" for every row, and the Subscribe dialog's folder list once read out a whole record. Bind the name in the container style, and give the model a `ToString` that returns its visible text, for rows a virtualized list has no container for. `AccessibleNameTests` checks both.
- **The `GotFocus` handlers are guarded on `e.OriginalSource`.** They redirect only focus that landed on the container itself. Without the guard they run for every focus change bubbling through the panel, so each arrow-key step re-focuses the row it just left.
- `FeedText.CleanTitle()` strips zero-width characters (U+200B/C/D, U+FEFF, U+2060), normalizes exotic spaces (U+00A0, U+2009, U+202F) to plain spaces, replaces control characters with a space, and collapses whitespace. Invisible characters and stray whitespace render as confusing blank cells on a braille display. Do not bypass it for text that reaches a headline.
- **The menu bar is not in the tab ring** (`KeyboardNavigation.TabNavigation="None"`, `IsTabStop="False"`); Alt or F10 reaches it. Its items are never disabled, because WPF skips a disabled menu item when arrowing and a reader would never learn it was there — each command says in the status bar why it did nothing instead. Access keys avoid D, B and U, which are Alt+D, Alt+B and Alt+U bindings. A key shown in a menu must be an `InputBinding`; `MenuAndFeedCommandsTests` checks.
- **/ is Search All Feeds, handled as text input** (`Window_PreviewTextInput`), not as a key binding, so it is whichever key types / on the reader's layout. It is ignored in a text box and while the menu is open.
- Tab order is explicit and fixed: Import (0) → Make This My Default (1) → Use Starter Feed List (2) → Update (3) → FeedTree (4) → HeadlinesList (5) → Open in Browser (6). The two default-list buttons are disabled when they have nothing to do, and a disabled button leaves the tab ring; the Update button is `Collapsed` until `ShowUpdate` offers a newer version. So the ring is usually four stops. Adding a focusable control means renumbering deliberately and updating `TabOrderTests` (and `UpdateOfferTests`, which walks the ring with the Update button showing).
- **A button that disables itself must move focus first.** WPF drops keyboard focus from a control that becomes disabled and moves it nowhere. `MoveFocusOffDisabledButton()` sends it to the feed tree; `DefaultFeedListTests` fails without it.
- **Two things compete for the status bar**: what a load just did, and where you are in the list. `_keepLoadSummary` stops the selection a load makes from overwriting the summary it just wrote — without it, "3 of 20 feeds failed" is replaced by "BBC News - 1 of 45" before anyone can read it. Position takes over from the first arrow key.
- **A third thing is word of an update**, which arrives a few seconds after startup — exactly when a reader is likely to be waiting on their first feed. `ShowUpdate` holds it in `_pendingUpdateNotice` while a load runs, and `ShowArticles` appends it to the load summary, so it is neither lost nor interrupts. An update never moves focus.
- The status bar `TextBlock` is the **only** live region (`AutomationProperties.LiveSetting="Polite"`). Update `_viewModel.StatusMessage` rather than adding announcement channels. It reports position as `<feed> - <n> of <m>`, named from the article's own `FeedTitle` so merged folder views stay readable.
- Focus is managed by hand. `_isLoadingFeed` suppresses `SelectionChanged` side effects during a load, `_lastSelectedHeadlineIndex` restores the user's place on return, `_currentlyLoadedFeed` is what F5 reloads. Startup focus is set through `Dispatcher.BeginInvoke` at `ApplicationIdle` because WPF containers are not realized when the data arrives — removing that deferral breaks focus silently. After a load, `FocusSelectedHeadline()` lays out and scrolls the row into view before focusing it, which replaced a 100 ms `DispatcherTimer` that was guessing at the same thing.
- Selecting a feed does **not** load it; Enter does. Intentional, so arrow-key browsing never triggers network fetches.
- **No literal colours anywhere in the XAML.** Everything is a `DynamicResource` on a `SystemColors.*BrushKey`, so a Windows high contrast theme works and follows a live theme switch. Folders are marked out by font weight, never colour. `ThemeTests` asserts this against the live visual tree — and note that `ReadLocalValue` is useless for checking it, because content inside a `DataTemplate` records its values as `ParentTemplate` rather than `Local`; use `DependencyPropertyHelper.GetValueSource`.
- **`TextScale.Current` is applied to the window's `FontSize` in the constructor.** WPF honours display scaling through the manifest's per-monitor DPI awareness, but ignores the Accessibility "Make text bigger" setting completely. Removing that one line silently drops text-scaling support.

Key bindings are registered in `SetupKeyboardNavigation()` as `InputBindings`: F5 refresh, F6 / Ctrl+Tab cycle panels, Ctrl+1 / Ctrl+2 go to a panel, Alt+B open in browser, Alt+D make the list on screen the default, Ctrl+O import, Ctrl+N subscribe, Ctrl+E export, Ctrl+F search (and / as text input), Delete in the tree removes a feed, Ctrl+Plus / Minus / 0 text size for the session, F1 the shortcuts list. They mirror the Mac's menu keys with Ctrl for Command, and `ParityTests` holds them to it. Alt+D and Alt+B are bindings rather than access keys so they can say in the status bar why they did nothing when their button is disabled. Left/Right are handled in `FeedTree_PreviewKeyDown` - Left on a feed goes to its folder, which WPF's TreeView does not do - and type-ahead in `FeedTree_PreviewTextInput`, because TreeView has none; the headlines list gets it from `TextSearch.TextPath`.

**A folder load does not report progress.** Every change to the status bar is spoken, so "3 of 20 feeds" twenty times buried the result. The Mac writes its count without announcing it; Windows has no silent way to write the status bar, so it says only when a load starts and what it found.

## Tests

`tests/RSSQuick.Tests` uses xunit.v3 with `Xunit.StaFact` for `[WpfFact]`. `FocusHarness` builds a real `MainWindow`, populates both panels with fixed items, and walks focus with `MoveFocus` — the same traversal Tab performs.

It reads focus through `FocusManager`, not `Keyboard.FocusedElement`: logical focus is what the window's `GotFocus` handlers respond to, and unlike keyboard focus it does not require the window to be foreground, which it never is under a test runner or on CI.

`global.json` selects the Microsoft.Testing.Platform runner for `dotnet test`. That is required rather than preferred — MTP 2.x, which xunit.v3 4.x pulls in, refuses to run under the VSTest target on the .NET 10 SDK. It changes the command line: pass the project with `--project`, and use `-- --report-xunit-trx` in place of `--logger trx`. VSTest spellings are silently ignored rather than failing, so a broken invocation looks like a passing run that reported nothing.

`Xunit.StaFact` and `xunit.v3` move in lockstep across majors: StaFact compiles against xunit internals, so a mismatched pair fails every `[WpfFact]` at discovery. That is why the Dependabot `test-tooling` group bumps them together — never merge one without the other.

`TestStorage` redirects `SavedFeedList.ForThisUser` to a temporary folder with a module initializer, before any test runs. Every window reads the saved list at startup, so without it the suite would open, and could overwrite, the real saved list of whoever runs it. The macOS `FocusHarness` does the same with `MainWindowController.savedFeedList`.

`LocalFeedServer` serves canned feeds on a loopback port, so tests exercise the real `FeedLoader` against a server they control rather than the internet. Use it for anything touching a load; `FeedLoaderNetworkTests` reaches real servers and stays opt-in behind `RSSQUICK_RUN_NETWORK_TESTS=1`.

`FocusHarness.PressEnterOnFeed` raises a real routed `KeyDown`, and `PumpUntil` runs the dispatcher until a load's continuations have arrived — a load is started and never awaited, so a test cannot simply await it.

Do not write a test that drives the single-feed failure path: it puts up a modal `MessageBox` that blocks the dispatcher. Test failure handling through a folder, which reports into the status bar instead.

Test classes that build a `MainWindow` must carry `[Collection(WpfCollection.Name)]`. Loading compiled XAML is not thread-safe — `PackagePart` tidies its stream list without a lock — so two STA test threads constructing a window at once corrupt it and one dies inside `Application.LoadComponent`. That collection disables parallelisation; without it the suite fails intermittently, and it will pass locally while failing on CI.

`Directory.Build.props` keeps `bin/**;obj/**` out of the default globs. It has to live there rather than in a csproj, because the SDK computes default items before the project body is evaluated, and WPF's XAML wpftmp project otherwise double-counts every generated `.g.cs` — which breaks Dependabot's clean-clone build even though ordinary builds survive it.

## Packaging

Both artefacts are **self-contained single-file** builds, so neither needs .NET installed. That is deliberate: "app won't start, missing .NET Runtime" was the dominant support problem with the framework-dependent packages this replaced. The cost is ~55 MB per artefact.

The installer is Velopack's, and it is what makes an installed copy update itself. `build/publish.ps1` runs `vpk pack` over the same single-file build the portable ZIP holds, installing per-user into `%LocalAppData%\RSSQuick` (no UAC prompt, and no prompt to update either), and renames Setup.exe to the `RSSQuick-<version>-setup-win-<arch>.exe` pattern the Inno Setup installer used. The update feed — `.nupkg` packages plus `releases.*.json`, `assets.*.json` and `RELEASES*` for both channels — goes on the GitHub release alongside the downloads; `release.yml` lists each file with `fail_on_unmatched_files`, so a change in what vpk writes fails the release rather than publishing one installed copies cannot read. It also runs `vpk download github` first, so each release carries a delta against the last.

**Code signing** is Azure Artifact Signing, the same account (`kellylford`) and certificate profile (`kellyford-public`) as QuickMail, on `v*` tags only. There is no certificate in the repository or in a secret: the release job runs in the `azure-signing` environment, `azure/login` trades its OIDC token for Azure credentials (the federated credential `gh-rssquick-immutable` trusts the subject `repo:TheIdeaPlace@340125137/rssquick@1046409088:environment:azure-signing`; the repo moved from kellylford to the TheIdeaPlace org on 2026-10-10), and the signing tools use that session. The job runs `publish.ps1 -Step Publish`, signs `RSSQuick.exe` in `artifacts/staging` with `azure/artifact-signing-action`, then `-Step Package -AzureSignFile`, where vpk signs Setup, the updater and its launcher stub, and skips the program because it is already signed. Signing between the steps is what gets a signed program into the portable ZIP. A last step fails the release if any downloadable `.exe`, the program inside either ZIP, or any program inside a full update package is not validly signed. Never add protection rules to the `azure-signing` environment; it exists only to match the OIDC subject.

Installed copies read the feed from the latest *published* release. `release.yml` makes a draft, so nothing updates until a person has checked the build and published it.

Velopack replaces the whole program folder on update, so the `RSS.opml` beside the executable is always the shipped one; a reader's own list lives in `Default.opml`. Versions 1.1.0 and 1.2.0 were installed by Inno Setup, and `PreviousInstall.Retire` removes that copy on every start of an installed copy until it is gone — first keeping its `RSS.opml` if it was edited (as `Default.opml` when nothing is saved yet, otherwise beside it as `RSS-from-previous-install.opml`), because Inno's uninstaller deletes it. An all-users Inno install is left alone: removing it would need an administrator prompt.

`RSSQUICK_UPDATE_FEED` points an installed copy at a folder of `vpk pack` output instead of GitHub; HOW-TO-BUILD.md has the steps for trying an update end to end.

### The Microsoft Store package

`docs/STORE-PLAN.md` is the plan and its status. `build/package-store.ps1` (`package.cmd store`) builds an unsigned MSIX per architecture, bundled as `artifacts/RSSQuick-<version>.msixbundle`, from `build/store/AppxManifest.xml` and the Partner Center identity in `build/store/identity.json`; the Store signs it. It is the same program published as loose files rather than single-file, so the Store's block-level updates can diff it. Publishing a GitHub release that ships on Windows runs `.github/workflows/store-submit.yml`, which submits that release's bundle for certification through the Store submission API (`msstore`, pinned) once the `PARTNER_CENTER_*` secrets exist; STORE-PLAN.md has the setup. `makeappx` comes from the `Microsoft.Windows.SDK.BuildTools` NuGet package, and the logos from the iOS app icon. `-Install` registers the unpacked layout on this machine (Developer Mode) to try it.

- **A Store copy never looks for updates.** `PackageIdentity.IsPackaged` is checked in App, which then sets `UpdatedByStore` instead of starting the check; Check for Updates and About say the Store keeps it current. Without the check, a Store copy is "not installed by Velopack" and falls into the portable path, offering a GitHub download.
- **Everything saved goes in `%APPDATA%\RSSQuick`, as files, and nothing is written beside the program.** A package's install folder is read-only, and Windows redirects new files written under `%APPDATA%` into the package's private folder while still letting it read files already there. Keeping everything in one folder keeps that behaviour the same for all of it; data scattered elsewhere, or in the registry, is where a packaged copy goes wrong.
- **`docs/privacy.html` names every host RSS Quick connects to and everything it keeps.** It is published at theideaplace.net/projects/RSSQuick/privacy.html and is the Store's privacy policy. A change to what the app fetches or saves updates it, and its effective date, in the same pull request.

## The macOS port

`macos/` is a native AppKit version, sharing `RSS.opml` and the behaviour but none of the code —
there is no .NET in it. It is a Swift package with no Xcode project: `./build.sh test` runs its
tests, `./run.sh` builds and launches it, and `build/make-app.sh` assembles the bundle. It
reads `VERSION` from the repository root like everything else.

`./build.sh dist` is the release: `build/release.sh` runs the tests, builds the universal app,
then signs, notarises and staples both the app and the disk image it goes out in. The app is
notarised separately from the image on purpose — the image's ticket stops Gatekeeper warning
about the download, the app's ticket keeps it valid once the reader has dragged it out of the
image and deleted it, with no network to ask Apple over. There are no entitlements, and that is
a decision rather than an omission: one Swift binary with no nested libraries, no plugins and no
sandbox needs no exemptions from the hardened runtime. That is also why the Mac does not update
itself: Sparkle would bring a nested framework and XPC services into the bundle. It checks
GitHub at launch with `ReleaseCheck` (the Swift twin of the Windows one) and says so, and the
RSS Quick menu has Check for Updates…, retitled Download RSS Quick <version>… once one is known. `.github/workflows/macos-release.yml`
runs the same scripts on a tag. `macos/README.md` has the credentials and the CI secrets.

Read `macos/README.md` before touching it. The accessibility decisions were re-made for
VoiceOver rather than translated, and four of them differ from the Windows rules above on
purpose — the announcement channel is a notification rather than a live region, position is
written to the status line but deliberately *not* announced, a headline row names its feed only
after a folder load, and text size is remembered between runs. The `keepLoadSummary` invariant
needs one more guard there than here, because focus arriving at the list is a second chance to
overwrite the summary; the tests caught that.

## One feature set, three versions

**Every feature is built for Windows, macOS and iOS in the same piece of work.** The three share
behaviour, not code, so parity is kept by discipline: a feature that lands on one platform and is
"to do" on the others is how they drift. Where a platform must differ — a VoiceOver convention, a
menu bar instead of a button — say so in that platform's README rather than leaving the gap
unexplained.

**Fixes are the exception: a fix ships only where it is needed.** MAJOR.MINOR is the product, the
same features on all three; a fix release (x.y.z) goes out on the platforms it fixes and no
others, so nobody is sent an update with nothing in it. The patch counter is shared, so every
number is one release (a Windows fix 1.4.1, a later Mac fix 1.4.2). `build/prepare-release.ps1
<x.y.z> -Platforms windows` writes `RELEASE-PLATFORMS`; each release workflow skips itself if its
platform is not listed, `build/release-platforms.sh` opens the release notes with "RSS Quick 1.4.1
is a Windows-only release...", and `ReleaseCheck` on both sides reads the recent releases for the
newest one with its own download. WORKFLOW.md's Versioning section is the rule in full.

The pattern that makes this cheap: put the logic in `Services/` on Windows and in
`macos/Sources/RSSQuickCore` for both Apple platforms, keep the two side by side in shape and
name, and give them matching tests that point at each other. `SavedFeedList` is the example —
`src/RSSQuick/Services/SavedFeedList.cs` and `macos/Sources/RSSQuickCore/SavedFeedList.swift`, with
`SavedFeedListTests` on each side asking the same questions. Each window is then only the button
or menu item and where focus goes.

CI proves all three on every pull request: `ci.yml` builds and tests Windows, and `apple-ci.yml`
runs `swift test` for macOS and a simulator build of iOS (unsigned, no secrets — the pattern from
Scores' `ios-build-check.yml`). The Windows dev machine has no Swift toolchain, so for Swift
written there, `apple-ci.yml` is the first compiler to see it.

All four jobs — `build-and-test`, `analyze` (CodeQL), `macOS tests` and `iOS build` — are required
checks on `main`, and auto-merge is on, so a pull request lands by itself once they pass. That is
why `apple-ci.yml` has no paths filter: a required check a filter skips never reports, and the
pull request waits forever. Renaming a job means updating the branch protection to match.

## The iOS version

`ios/` is a SwiftUI app for iPhone and iPad. It is kept simple on purpose: a folder tree, OPML
import, and headlines that open in an in-app Safari view. It has no parser of its own:
`ios/project.yml` compiles `macos/Sources/RSSQuickCore` directly into the app, so a change there
affects both Apple platforms and is tested by `macos/Tests`. The project is generated by XcodeGen,
and the `.xcodeproj` is committed as well, the same arrangement Scores uses. Run `xcodegen` in
`ios/` after editing `project.yml` — and after adding a file to `RSSQuickCore`, because the committed
project lists every source file and a new one is otherwise missing from the iOS build. A `v*` tag also runs
`.github/workflows/ios-release.yml` (unless `RELEASE-PLATFORMS` leaves iOS out), which builds on a GitHub Mac, uploads with the next unused build
number, and sends the build to the "External" TestFlight group (external testers, public link) for
Beta App Review,
so all three platforms ship the same feature version. `ios/scripts/asc.py` does the App Store Connect side,
and `ios-testflight-status.yml` reports it read-only - use that rather than guessing what Apple has.
`ios/scripts/release-testflight.sh <build>` still uploads from the Mac by hand. Read `ios/README.md` first: it lists where iOS deliberately differs from
the desktop versions, and it has the one-time App Store Connect setup.

## When running in GitHub Actions (`@claude`)

When someone writes `@claude` in an issue or a pull request, Claude Code runs in `claude.yml` on a
Linux runner. Kelly's own setup isn't there: no user-level instructions, skills or agents, no
Windows, no Swift toolchain and no screen reader. So:

- **You can't build or test here.** WPF needs Windows and the Apple code needs a Mac. Write the
  change and its tests, push the branch, and let the pull request's CI (`ci.yml`,
  `apple-ci.yml`) be the first build. Say so in your reply instead of claiming it works.
- **Keep to the parity rule above.** A feature request means Windows, macOS and iOS in the same
  branch. If you can only do part of it, say which platforms are left.
- **Never touch releases.** Don't push tags, edit `VERSION`, or run or change the release, signing
  or Store workflows. Publishing waits for Kelly.
- **Don't push to a branch another session is working on.** If the pull request was opened by a
  desktop session, answer the question and leave the code to that session unless asked.
- **End your reply with what a person has to check:** focus and tab order, what NVDA, JAWS or
  VoiceOver says, and anything only visible in the running app. The accessibility constraints
  above are the checklist.

## Historical context

`DEVELOPMENT-NOTES.md` is a record of the original 3-panel → 2-panel rework. It is history, not current documentation: it describes build scripts that no longer exist. The parts still worth reading are the braille whitespace investigation and the screen reader design principles.
