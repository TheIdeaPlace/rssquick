# RSS Quick for iOS

A SwiftUI version of RSS Quick for iPhone and iPad. It is deliberately small: the feed list with
folders that expand and collapse, OPML import, and headlines that open the article when activated.

## What it shares, and what it doesn't

The feed and OPML parsing is **not** reimplemented. `project.yml` compiles
`macos/Sources/RSSQuickCore` straight into the app, so iOS and macOS share one parser, one
title cleaner (`FeedText.cleanTitle`, the braille whitespace fix), one date reader and one folder
loader with its per-feed failure reporting. Those are tested by `macos/Tests` (`cd macos &&
./build.sh test`). Only the UI lives here:

| File | Is |
|---|---|
| `RSSQuick/FeedStore.swift` | The feed tree, OPML import, and the one thing kept between runs |
| `RSSQuick/FeedListView.swift` | The tree: `DisclosureGroup` folders, feeds as navigation links |
| `RSSQuick/HeadlinesView.swift` | Headlines for a feed or a whole folder, and the in-app Safari view |
| `RSSQuick/SearchView.swift` | Search All Feeds |
| `RSSQuick/SubscribeView.swift` | Subscribe to Feed, and the OPML file Export Feed List saves |
| `RSSQuick/Accessibility.swift` | Row identity, the navigation route, and VoiceOver announcements |

## Decisions that differ from the desktop versions

- **The default feed list commands are in the ••• menu**, dimmed when they have nothing to do,
  as the desktop versions dim theirs. Importing shows a list without saving it; Make This My
  Default Feed List saves a copy, which is the only way a list survives on iOS, where a file picked
  in Files is only lent to the app for that moment. The copy lives at
  Application Support/Imported.opml — a name kept from the first TestFlight build, which saved on
  every import, so a list saved by that build still opens. Never feed content.
- **Articles open in Safari inside the app** (`SFSafariViewController`), not in the Safari app.
  On a phone, switching apps means finding the way back. Done returns to the same headline,
  and Safari Reader and content blockers still work.
- **Tapping a folder expands it.** That is what a disclosure row does everywhere on iOS. Loading
  every feed in a folder, which Enter does on Windows, is the **Show all headlines** VoiceOver
  action (swipe up or down on the folder) or a long press.
- **Search All Feeds is its own screen**, behind the Search All Feeds button in the toolbar, shown
  as a magnifying glass (Command-F from a hardware keyboard), rather than a key: there is no / key to press on a touch screen. It
  uses the system search field, and a search starts when Search is pressed, not on every letter,
  because each one fetches every feed.
- **Subscribe to Feed and Export Feed List are in the ••• menu.** Subscribe is a sheet that stays
  open on a failure, with the reason under the address, so a typing mistake can be corrected.
  Export uses the system's Save to Files.
- **A feed is removed with a swipe**, which VoiceOver offers as the Remove action, or a long
  press. There is no confirmation, as there is none for removing a row anywhere else on iOS; the
  desktop versions ask first.
- **Open folders stay open** when subscribing or removing rebuilds the tree, because they are
  remembered by name rather than by row.
- **Announcements** go through `AccessibilityNotification.Announcement`, and only when a load
  finishes: "45 headlines", or the count plus how many feeds failed. The message is delayed
  slightly, because an announcement made during a screen change is dropped.
- **The feed is named on a headline only in a folder's merged list**, as on macOS.
- **No check for a newer version.** The desktop versions ask GitHub at launch; on iOS TestFlight
  and the App Store deliver updates, and an app that told you about its own would only be
  repeating them. `ReleaseCheck.swift` is in `RSSQuickCore`, which this app compiles, but nothing
  here calls it.
- **Plain http feeds are allowed** (`NSAllowsArbitraryLoads`). Feeds come from whatever list the
  reader imports, and the bundled list has one http feed.

## Build and run

```bash
cd ios
xcodegen                # only after editing project.yml; the .xcodeproj is committed
open RSSQuick.xcodeproj
```

Or from the command line, for the simulator:

```bash
xcodebuild -project ios/RSSQuick.xcodeproj -scheme RSSQuick -destination 'generic/platform=iOS Simulator' CODE_SIGNING_ALLOWED=NO build
```

## Releasing to TestFlight

The team is `P887QF74N8`, the bundle ID `com.kellylford.rssquick` (the same ID the macOS app
uses). Signing is automatic in the project; the GitHub release signs only when it exports, as
described below. The version comes from `VERSION` at the repository root.

### Once, in the Apple portals

1. **Register the App ID**: developer.apple.com → Certificates, Identifiers & Profiles →
   Identifiers → + → App IDs → App. Choose Explicit, bundle ID `com.kellylford.rssquick`,
   description "RSS Quick". No capabilities are needed.
2. **Create the app record**: App Store Connect → Apps → + → New App. Choose iOS, name
   "RSS Quick" (App Store names must be unique; if that one is taken, the home-screen name stays
   "RSS Quick" whatever you enter here), primary language English (U.S.), bundle ID
   `com.kellylford.rssquick`, SKU `rssquick-ios-001`, and Full access.
3. **Create the internal group**: in the app → TestFlight → Internal Testing → + → name it
   "Internal" → add **kelly@kellford.com**. Internal testers must already be App Store Connect
   users on the team. If that address isn't one yet, add it under Users and Access first.
   Turn on automatic distribution so every new build reaches the group without extra clicks.
4. **Fill in the TestFlight Test Information**: in the app → TestFlight → Test Information. It
   needs a beta app description, a feedback email and the Beta App Review contact details.
   External testing, and so `ios-release.yml`'s submission, is refused until these are filled in.
   If they're missing, the workflow stops with that error rather than going green.

### Each release: from GitHub

A feature release (x.y.0) ships on all three platforms at the same version; a fix (x.y.z) ships
only on the platforms it fixes, so testers are never sent a build with nothing in it.
`RELEASE-PLATFORMS`, written by `build/prepare-release.ps1 -Platforms`, says which, and
WORKFLOW.md's Versioning section has the rule. When a tag includes iOS,
`.github/workflows/ios-release.yml` runs beside the Windows and macOS release workflows, on a
GitHub-hosted Mac:

1. It builds with the version from `VERSION`.
2. It asks App Store Connect for the highest build number it has ever seen, and uses one more.
   Build numbers only go up, whichever route uploaded the last build.
3. It uploads the build and waits for Apple to process it.
4. It sets "What to Test" from `ios/WhatToTest.txt`, which is written for iPhone and iPad
   testers; update it whenever the iOS app changes. If the file is missing, it falls back to
   the version's `CHANGELOG.md` section, which is mostly Windows and Mac news.
5. It adds the build to the external TestFlight group **External**, which has the
   [public invitation link](https://testflight.apple.com/join/6g7MFbHq). If there is no such group, it
   creates one with a public link.
6. It submits the build for Beta App Review.

To upload the version on a branch without tagging, run it by hand from the Actions tab. If a
build uploaded but distributing it failed, for example because it took too long to process,
run it again with **only_distribute** and that build's number. That distributes the existing
build without building a new one. Only one run goes at a time.

To try the build and its signing without releasing anything, run it by hand with **trial_run**.
It builds, signs and has Apple validate the app, then stops: nothing goes to App Store Connect, no
tester gets anything, and the build number isn't used up. The signed `.ipa` is still kept with the
run on GitHub. Don't start one while a release is waiting for its turn: GitHub keeps only one
waiting run, and a newer one replaces it.

**Signing leaves nothing behind.** The archive step has signing off and doesn't get the API key.
With automatic signing it had Apple issue a new "Apple Development: Created via API" certificate
on every run, and nothing removed them, until the account reached its limit and builds failed.
Don't add `-allowProvisioningUpdates` back to that step. `ios/scripts/release_signing.py` gives
the export what an unsigned archive leaves out, then checks the exported app's signature. It has
to be updated if the app gains an entitlements file, an extension or a framework, and stops the
run until it is. The run also counts the account's certificates before and after signing, and
warns if one was added; it never removes any.

`ios-testflight-status.yml`, run by hand, is read-only. For every build it lists the version,
processing state and Beta App Review state; it also lists the App Store versions and each
TestFlight group with its public link. Run it from the Actions tab, or with
`gh workflow run ios-testflight-status.yml`, then read the log.

Both workflows are built on GitHub rather than on this Mac on purpose. The Mac runs a beta
macOS, and Apple rejects App Store builds made on one. Both are driven by
`ios/scripts/asc.py`. It also runs by hand on a Mac: with the signing kit in place it needs no
setup, because it uses the kit's key `~/.signing-kit/asc-api-key.p8` with key ID `38ANZ53D9L`.
To use a different key, set all three of `ASC_KEY_PATH`, `ASC_KEY_ID` and `ASC_ISSUER_ID`.

**Secrets.** The workflows use these, all **organization secrets on TheIdeaPlace** shared with
this repository:

- `NOTARY_KEY_ID`, `NOTARY_ISSUER_ID` and `NOTARY_KEY_P8`: the App Store Connect API key
  `38ANZ53D9L`, the same one the macOS release uses. It has the **Admin** role, which this
  needs: the export step creates the App Store provisioning profile with it, and distributing
  manages groups and submits builds.
- `IOS_DIST_CERT_P12` and `IOS_DIST_CERT_PASSWORD`: the Apple Distribution certificate, not the
  Developer ID certificate the Mac build uses.

Nobody sets these here by hand. The values live in the signing kit, an Azure Key Vault, and
`sync-secrets.py --apply` sets them as organization secrets from it, so a renewed certificate is
one command for every repository. On a Mac signed in to Azure, `sync-secrets.py pull-kit`
recreates the kit folder `~/.signing-kit/` from the vault. See
[signing/README.md](https://github.com/kellylford/The-Idea-Place-Projects/blob/main/signing/README.md)
in The-Idea-Place-Projects. Do not add repository secrets with these names: a repository secret
wins over the organization one, so a stale copy here would keep being used.

### Each release: from this Mac

```bash
ios/scripts/release-testflight.sh 2
```

This still works for a quick internal build. The argument is the build number, which must be
higher than any App Store Connect has seen; `ios-testflight-status.yml` shows the current
highest. The script archives the app, signs it, and uploads it with the Apple ID signed in to
Xcode. TestFlight emails the Internal group 5 to 15 minutes later. `--export-only` writes an
`.ipa` without uploading.

`ENABLE_PREVIEWS` and `ENABLE_DEBUG_DYLIB` are off in `project.yml`. Both must stay off: either
one bundles a dylib that crashes the app at launch on iOS 27 (found in Scores).
