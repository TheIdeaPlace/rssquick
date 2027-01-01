#!/usr/bin/env python3
"""Signing steps for ios-release.yml that never need a development certificate.

Letting `xcodebuild archive` sign with automatic signing makes Apple issue a new "Apple
Development: Created via API" certificate on every run, because each runner starts with an empty
keychain. They pile up until the account reaches its limit and no iPhone app can be built. So the
workflow archives with signing off, and these two steps cover what that leaves out:

    release_signing.py prepare ARCHIVE
        Signs the archived app ad hoc ("-", no certificate) with the identifiers Xcode would have
        put in it. The export step reads them from this signature, then replaces it with the Apple
        Distribution one.

    release_signing.py verify IPA
        Checks that the exported app really is signed for distribution, with exactly those
        entitlements.

RSS Quick is one app with no entitlements file, no extensions and no embedded frameworks. Both
commands stop if that changes, because a new one would need signing and checking here too.
WeatherFast's iOS/scripts/release_signing.py handles an app that has them.

macOS only (uses codesign). Nothing here talks to Apple or changes the account.
"""

import argparse
import os
import plistlib
import subprocess
import sys
import tempfile
import zipfile

TEAM_ID = "P887QF74N8"
BUNDLE_ID = "com.kellylford.rssquick"
PROJECT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                       "RSSQuick.xcodeproj", "project.pbxproj")

# What Xcode signs an app with when it has no entitlements file.
ENTITLEMENTS = {
    "application-identifier": f"{TEAM_ID}.{BUNDLE_ID}",
    "com.apple.developer.team-identifier": TEAM_ID,
}
# The export adds these itself: TestFlight's marker, and the debugger switch, turned off.
ADDED_BY_EXPORT = {"beta-reports-active", "get-task-allow"}


def fail(message):
    sys.exit(f"::error::{message}")


def codesign(*args):
    """Run codesign and return its result, showing what it said if it fails."""
    result = subprocess.run(["codesign", *args], capture_output=True)
    if result.returncode:
        fail(f"codesign {args[0]} failed: {result.stderr.decode(errors='replace').strip()}")
    return result


def the_app(folder):
    """The one app in folder, after checking it is still as simple as this script assumes."""
    apps = [d for d in os.listdir(folder) if d.endswith(".app")] if os.path.isdir(folder) else []
    if len(apps) != 1:
        fail(f"Expected one app in {folder}, found {apps}.")
    app = os.path.join(folder, apps[0])
    with open(os.path.join(app, "Info.plist"), "rb") as f:
        identifier = plistlib.load(f)["CFBundleIdentifier"]
    if identifier != BUNDLE_ID:
        fail(f"Expected {BUNDLE_ID}, found {identifier}.")
    nested = [name for _, dirs, files in os.walk(app) for name in dirs + files
              if name.endswith((".appex", ".app", ".framework", ".dylib"))]
    if nested:
        fail(f"release_signing.py doesn't sign what is inside the app yet: {', '.join(nested)}.")
    return app


def prepare(archive):
    with open(PROJECT, encoding="utf-8") as f:
        if "CODE_SIGN_ENTITLEMENTS" in f.read():
            fail("The app has an entitlements file now. Add its entitlements to release_signing.py.")
    app = the_app(os.path.join(archive, "Products", "Applications"))
    with tempfile.TemporaryDirectory() as tmp:
        path = os.path.join(tmp, "entitlements.plist")
        with open(path, "wb") as f:
            plistlib.dump(ENTITLEMENTS, f)
        codesign("--force", "--sign", "-", "--timestamp=none",
                 "--entitlements", path, "--generate-entitlement-der", app)
    print(f"Signed ad hoc: {os.path.basename(app)}")


def entitlement_problems(got):
    problems = [f"{key} should be {value!r} but is {got.get(key)!r}"
                for key, value in ENTITLEMENTS.items() if got.get(key) != value]
    problems += [f"{key} wasn't asked for" for key in sorted(set(got) - set(ENTITLEMENTS) - ADDED_BY_EXPORT)]
    if got.get("get-task-allow"):
        problems.append("get-task-allow is on, which is only for development builds")
    return problems


def verify(ipa):
    with tempfile.TemporaryDirectory() as tmp:
        with zipfile.ZipFile(ipa) as z:
            z.extractall(tmp)
        app = the_app(os.path.join(tmp, "Payload"))
        problems = []
        codesign("--verify", "--strict", app)
        # codesign describes the signature on stderr.
        about = codesign("-dvv", app).stderr.decode(errors="replace")
        if "Authority=Apple Distribution:" not in about:
            problems.append("The app isn't signed with Apple Distribution")
        if f"TeamIdentifier={TEAM_ID}" not in about:
            problems.append(f"The app isn't signed by team {TEAM_ID}")
        if not os.path.isfile(os.path.join(app, "embedded.mobileprovision")):
            problems.append("The app has no provisioning profile")
        xml = codesign("-d", "--entitlements", "-", "--xml", app).stdout
        got = plistlib.loads(xml) if xml else {}
        problems += entitlement_problems(got)
        print(f"Entitlements in the signature: {', '.join(sorted(got))}")
    if problems:
        for p in problems:
            print(f"::error::{p}")
        sys.exit(1)
    print("The app is signed for distribution, with exactly its entitlements.")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("prepare").add_argument("archive")
    commands.add_parser("verify").add_argument("ipa")
    args = parser.parse_args()
    if args.command == "prepare":
        prepare(args.archive)
    else:
        verify(args.ipa)


if __name__ == "__main__":
    main()
