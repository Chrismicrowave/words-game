# Fellowship web review build

Use Unity 6000.3.11f1 with WebGL Support on this branch. The desktop release keeps its existing profile. The browser version uses the same mainGame scene, input rules, card layout, CRT switch and appearance settings.

1. Build with the WebGL target and execute FellowshipBuild.Build in batch mode. Use a project closed in the Editor. Write logs under the task folder in AI_Temp.
2. Run `python Tools/package_fellowship.py --zip Builds/StickyWords-Review.zip`. Serve Builds/Fellowship over HTTP for local testing. The ZIP contains index.html at its root. The loader supports static hosting without server compression headers.
3. For a portable Windows preview with Python 3 installed, copy the contents of Tools/ReviewLauncher into a dedicated folder and place the content of Builds/Fellowship in its Game subfolder. Play.cmd serves Game at http://127.0.0.1:8733/. Package.cmd validates the editable lists and creates Sticky Words Fellowship Web.zip one folder above the launcher. It never uploads files.
4. On itch.io choose HTML and enable browser play. Use a 16:9 frame, ideally 1280 × 720, with fullscreen available. Test the actual embed with a physical keyboard before submitting.

## Content

The launcher reads four UTF-8 text files in Game/Lists before Unity starts. Save a change and reload the page. The first nonempty line is the title. Each subsequent line is an English word or a Chinese phrase followed by one unaccented pinyin syllable per character, for example 你好 ni hao. A line starting with # supplies the community description. Keep the file names. English.txt is the starting challenge, Chinese.txt is the second challenge. CommunityEnglish.txt and CommunityChinese.txt provide offline samples. User-created custom lists are local browser data and stay out of the ZIP.

The packaging script seeds missing files from Tools/Lists and keeps existing edits in Builds/Fellowship/Lists. Preserve the user's Lists folder when refreshing a portable installation. The text assets in Resources/ReviewLevels and the samples in BrowserCommunityGateway are fallbacks for builds opened without the launcher. Both challenges are on one track for all locales. No production challenge files or Steam sidecars are included.

## Playtest

Use a fresh browser profile. Verify that the Challenges panel opens first. Play Wildlife. Check a wrong key and Backspace. Confirm that the Chinese challenge, Custom List and Community stay locked after DUCK and KOALA and unlock only after completing PARROT. Reload and check that the panel opens with progress intact. Test English and Chinese, custom editing, local publishing, playing a sample, withdrawing, then reload. A mock publication lasts for this page session. Check the CRT switch, appearance and audio settings. The host controls resolution and fullscreen. The close button and desktop file dialogs are unavailable in this version. Record outcomes in the game roadmap. Local testing does not verify real Steam connectivity.
