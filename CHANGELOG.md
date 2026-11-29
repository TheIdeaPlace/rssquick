# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.4.2] - 2026-11-29 - Windows only

RSS Quick 1.4.2 is a Windows-only release. The Mac, iPhone and iPad versions have not changed,
and stay at 1.4.0.

### Fixed
- **Coming back to the feed tree returns you to the feed you were on, even inside a folder.**
  After loading a feed that sits in a folder, Shift+Tab from the headlines, or Tab from the
  buttons above the tree, went to the first item in the tree instead of that feed. Shift+Tab from
  a feed inside a folder now also reaches the buttons above the tree. Thanks to the reader who
  reported it and found the cause. (#66)

## [1.4.1] - 2026-10-22 - Windows only

RSS Quick 1.4.1 is a Windows-only release. The Mac, iPhone and iPad versions have not changed,
and stay at 1.4.0.

### Fixed
- **Screen readers read the feed tree properly.** Every feed and folder was announced as
  "RSSReaderWPF.FeedItem" instead of its name. Each one now says its own name.

## [1.4.0] - 2026-10-01

### Added
- **RSS Quick is in the Microsoft Store**, as RSSQuick, for x64 and ARM64 Windows. Windows keeps a
  Store copy up to date, so Help, Check for Updates says so rather than looking for one itself. The
  installer and portable ZIP from GitHub carry on exactly as before.
- **Search All Feeds**, on Windows, Mac, iPhone and iPad. Press / (or Ctrl+F, Command-F, or the
  Search All Feeds button, shown as a magnifying glass, on iPhone and iPad) and type a few words:
  RSS Quick fetches every feed in your list and shows the headlines containing all of them, in
  the headline or the feed's name, ignoring case and accents. F5 runs the search again, and
  Escape stops it.
- **Subscribe to a feed** by its address or by its website's, which RSS Quick searches for the
  feed it links to, into the folder of your choice. **Remove Feed** takes one out again. Either
  saves your feed list as your default at once, so nothing is lost when RSS Quick closes.
- **Export Feed List** saves your list as an OPML file, including anything you have subscribed
  to, for another reader or another computer.
- **A menu bar on Windows**, with the same File, Edit, Article, View and Help menus as the Mac and
  every command in it. Alt or F10 reaches it; it is not in the tab ring.

## [1.2.0] - 2026-09-27

### Added
- **The Windows installer keeps RSS Quick up to date.** A few seconds after it starts, an
  installed copy checks for a newer version, downloads it in the background, and installs it when
  you close RSS Quick. The status bar says when one has downloaded, and a Restart and Update button
  (Alt+U) installs it straight away if you would rather not wait. Nothing moves focus, and word
  that arrives while a feed is loading is read out after the load's result instead of over it.
- **The portable ZIP and the Mac say when there is a new version.** The portable copy adds a
  Download Update button (Alt+U) that opens the release page; on the Mac the status line says so,
  and the RSS Quick menu has Check for Updates…, which becomes Download RSS Quick <version>… once
  there is one. Neither replaces itself. On iPhone and iPad, TestFlight delivers updates as before.
- **Windows now does what the Mac already did.** Ctrl+1 and Ctrl+2 go straight to the feed tree
  or the headlines; Ctrl+O imports; typing a few letters jumps to a feed or headline by name; Left
  on a feed goes to its folder; Ctrl+Plus, Ctrl+Minus and Ctrl+0 change the text size until RSS
  Quick closes, on top of the Windows setting; and F1 lists every key with the version number.
- **Windows reads RSS 1.0 feeds**, such as Nature in the starter list, which it used to reject as
  not a feed, and dates given only in Dublin Core form, which used to cost an article its date
  and sink it to the bottom of a folder.
- **The Windows downloads are code-signed.**
- **An iPhone and iPad version**, in `ios/`, available through TestFlight. It is kept small on
  purpose: the feed list with folders that expand and collapse, OPML import, and headlines that
  open in Safari inside the app, so Done returns you to the same headline. It shares the macOS
  version's feed and OPML parsing, title cleaning and folder loading rather than having its own.
- **Make this my default feed list**, on Windows, macOS and iOS. Import your own OPML file, choose
  Make This My Default (Alt+D on Windows, Command-D or the File menu on the Mac, the ••• menu on
  iPhone and iPad), and it opens every time RSS Quick starts instead of the starter list. Use
  Starter Feed List goes back. Both are greyed out when there is nothing for them to do. RSS Quick
  keeps an exact copy of the file, so moving the original does not break anything; it is the only
  thing kept between runs. If the saved copy ever cannot be read, the starter list opens and says
  why, and your copy is left alone.
- **A native macOS version**, in `macos/`. AppKit rather than a cross-platform layer, and built
  for VoiceOver rather than translated from the Windows screen reader behaviour: the same two
  panels, the same OPML files, the same rule that selecting a feed never fetches anything. The
  keyboard is Mac-native — Command-B to open, Command-R or F5 to refresh, F6 or Control-Tab
  between panels, Command-1 and Command-2 to jump to a panel — and every command is also in the
  menu bar, which on macOS is how a screen reader user finds them. Text size is adjustable from
  the View menu and remembered, because macOS ignores its own accessibility text size for
  ordinary views just as Windows does. 84 tests, including focus and tab order against a real
  window and the real loader against a loopback server.
- **The macOS version is signed and notarised**, and ships as a disk image. It opens like any
  other Mac application — no security prompt, nothing to allow in System Settings, and no need to
  right-click to get past Gatekeeper. One download covers both Apple silicon and Intel. Talking a
  VoiceOver user through a Gatekeeper override is not an acceptable first run for a program meant
  to be usable without sight, which is why this came before anything else on the Mac side.

### Changed
- **A new Windows installer.** Velopack's replaces Inno Setup, and it is what makes updating
  possible. It still installs for your account only with no administrator prompt, and now has no
  wizard pages at all. Updates arrive as a small difference from the version you have rather than
  the whole 55 MB.
- **Moving from an earlier version:** run the new setup once. The first time the new version
  starts it removes the old copy, and if you had edited the old copy's `RSS.opml`, your list is
  kept first: it becomes your default feed list, or, if you already have one, it is saved beside
  it as `RSS-from-previous-install.opml` for Import to open. An old copy installed for all users
  is left for you to remove from Installed Apps. Mac users with an earlier download need to
  download this one once too; from then on the Mac says when there is a new version.
- An update replaces the `RSS.opml` that ships with RSS Quick. Use Make This My Default (Alt+D)
  to keep a list of your own; that copy is never touched.
- On Windows, a folder no longer reads out "3 of 20 feeds" for every feed as it loads; it says
  when the load starts and what it found, as the Mac does.
- On Windows, a feed that fails to load says why in plain words, "server said 404 not found" or
  "could not be reached - there is no network", instead of .NET's own error text, and an import
  names the file rather than reading out its whole path. Keys that have nothing to do say so:
  Alt+B with no headline selected, a headline with no link, switching to an empty panel.
- The Windows window is called "RSS Quick", with the space, as it is everywhere else.
- On iOS, importing a list no longer replaces your saved one. It is shown, and becomes the default
  only when you say so, as on the desktop versions. A list saved by the first TestFlight build
  still opens.

### Fixed
- Pressing Escape after a load had finished said "Loading cancelled" and replaced the load's
  summary, on Windows and the Mac.
- On the Mac, switching to an empty headlines list said "Headlines" straight over the message
  saying it was empty.
- On the Mac, VoiceOver no longer reads each name in the feed tree twice ("Technology Technology
  collapsed"). The tooltip that shows a shortened name in full was also being passed to VoiceOver.

## [1.1.0] - 2026-08-19

### Fixed
- **Shift+Tab did nothing in either panel.** The feed tree and the headlines list were each a tab stop in their own right, on top of the item inside them, so Shift+Tab moved focus to the bare container — an element with no name, value or state to announce — and the focus handler pushed it straight back in. Tab order is now Import → feed → headline → Open in Browser, and walks the same stops in reverse. Measured by a test rather than assumed.
- **F6 and Ctrl+Tab only ever went one way.** Both checked whether the container held focus, which it never does, so every press landed on the feed tree. They now move between the two panels properly.
- **F5 refreshed the wrong thing.** It reloaded whatever was selected in the tree rather than what was on screen, and did nothing at all after loading a whole folder. It now reloads what you are actually reading.
- **The status bar named the wrong feed.** After loading a folder, or after arrowing around the tree, the position announcement named the tree selection instead of the feed the headline came from. It now names the article's own feed, which also makes merged folder views readable.
- The installed build opened with an empty feed tree, because it looked for `RSS.opml` only in the working directory and a Start Menu shortcut does not reliably set one. It now falls back to the folder holding the executable.
- Removed a headline colour binding to a property that does not exist, and a click handler for a button that is not in the window.

- **A slow feed no longer freezes the app.** Feeds were fetched synchronously on the default 100-second network timeout, and a folder loaded its feeds strictly one at a time — twenty feeds with three unresponsive servers took five minutes with no way out. Fetching now times out after 15 seconds, a folder fetches six feeds at once, and Escape cancels.
- **Loading a second feed while the first was still going no longer mixes the two.** Both completions appended to the same list, interleaving the headlines. Each load now cancels the one before it.
- **What a load did is now actually announced.** The summary — "Loaded 380 headlines from 17 of 20 feeds; 3 failed" — was written to the status bar and then immediately overwritten by the position announcement that the load's own selection triggered, so nobody ever heard it. It now holds until you move off the first headline, at which point position takes over as before.
- **Feeds that fail inside a folder now say so.** They were written to a console that a windowed application does not have, so the list was simply short with no explanation. The status bar now reports "Loaded 380 headlines from 17 of 20 feeds; 3 failed" and names them. The modal error box now appears only when a single feed you asked for produced nothing.
- **Headlines sort by their real date.** Sorting parsed back a date string this code had just formatted, in a format that changed with your regional settings, so an article whose date failed to re-parse sank to the bottom regardless of when it was published. Articles with no date now sort below dated ones and show nothing, rather than announcing "0001-01-01 00:00" on every headline.
- **A single malformed date no longer loses the whole feed.** Reading an unparseable date threw, and one bad entry among fifty took the feed down with it.
- **Words no longer run together in headlines.** Tab and newline characters were deleted rather than replaced, so a title separated by tabs was announced with its words joined.
- **Enter on a podcast episode opens the episode page,** not the audio file. The first link in an item is often an enclosure.
- **The window now works in a Windows high contrast theme.** Folder names were dark blue, headline dates a fixed grey, and the status bar and splitter light grey, all of which sit unreadably against a high contrast background. Colours now come from Windows. Folders are marked out by bold weight alone, which also means something to a colour-blind user and to a screen reader, where colour never did.
- **OPML import now refuses a file that declares a DTD,** closing an entity-expansion route that feed content was already protected against. Feed and folder names from an OPML file are also cleaned the same way headlines are, which they were not before.
- **The Windows "Make text bigger" setting is now honoured.** WPF ignores it entirely on its own, so a reader who had asked for 200% text got none of it here. Applied at startup; changing the setting takes effect next launch.

### Added
- **An installer.** Per-user by default, so no administrator prompt, with Start Menu and optional desktop shortcuts and a proper Add/Remove Programs entry. An upgrade replaces the previous install and leaves an edited `RSS.opml` alone.
- **A portable package.** Unzip and run; nothing is installed and nothing is written outside the folder.
- Neither package needs .NET installed — both carry their own copy.
- A test suite (`build.cmd test`) covering the tab ring, startup, headline text cleaning, and feed parsing including malformed and hostile input. Four network tests run against real feeds behind `RSSQUICK_RUN_NETWORK_TESTS=1`.
- Continuous integration, CodeQL scanning, and Dependabot.
- `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md`, a `LICENSE` file, and issue templates including one for accessibility reports.

### Changed
- Now built on .NET 10, which is supported into 2028. .NET 8 support ends in November 2026.
- The build scripts are now `run.cmd`, `build.cmd` and `package.cmd`. The `distribute*` scripts they replace were empty files that three documents described as working.

## [1.0.0] - 2025-08-29
### Added
- Initial public release
- Accessible, fast, and simple RSS reader for Windows
- Multi-platform: x64 and ARM64 builds
- No installation required: just unzip and run
- Loads any `rss.opml` in the launch folder (default file included)
- Optimized for screen readers and keyboard navigation
- OPML import, clean 2-panel interface, external browser support
