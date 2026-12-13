# Fellowship web review build

Use Unity 6000.3.11f1 with WebGL Support on this branch. The desktop release uses its existing profile. The browser player uses the same mainGame scene and input rules.

1. Build with the WebGL target and execute method `FellowshipBuild.Build` in batch mode. Use a project that is closed in the Editor. Write the log under the task folder in AI_Temp.
2. From the repository root, run `python Tools/package_fellowship.py --zip Builds/StickyWords-Review.zip`. Serve `Builds/Fellowship` over HTTP for local testing. The ZIP contains index.html at its root. It supports static hosts without server compression headers.
3. For itch.io, select HTML and enable browser play. Use a 16:9 embed, ideally 1280 × 720, with fullscreen available. Test the actual embed with a physical keyboard before submitting.

## Content

The order in `Assets/Resources/ReviewLevels` follows the numbered filenames. Use an English first list and a Chinese pinyin list. Do not put `_cn` in these filenames. Both are on one track so the same lists appear in any browser locale. Offline examples are in `BrowserCommunityGateway`. The choices are provisional. No production challenge files or Steam sidecars are included in the upload.

## Playtest

Use a fresh browser profile. Check a wrong key, Backspace, then a correct first word. Open the folder after the first success. Test English and Chinese, custom editing, local publishing, playing a sample, withdrawing, then reload. A mock publication lasts for this page session. Record outcomes in the game roadmap. The session does not verify real Steam connectivity.
