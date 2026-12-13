# Fellowship 评审构建

分支 `review/fellowship-pc-web` 基于 `25a0d22`。在关闭的项目副本中用 Unity 6000.3.11f1 执行 `-batchmode -quit -buildTarget Win64 -executeMethod FellowshipBuild.Build`。同一入口可用 `-buildTarget WebGL`。构建临时指定 `FELLOWSHIP_REVIEW` 和独立产品名，结束后还原设置。普通 Windows 构建保留原配置。

## 直接在 Editor 试玩

打开 `Assets/Scenes/mainGame.unity` 后点 Play。运行时复制当前配置，使用离线社区和本地成就。文件存档在 `Library/FellowshipReview`，PlayerPrefs 按工程路径加独立前缀。测试不会消耗为正式配置预约的下次 Play 重置。

首关、拼音自建示例和两张社区示例来自 `Tools/Lists`。另外 33 张挑战卡和两个自建示例取自 `Assets/Resources/Approved.txt`，也会随 Unity 构建作为内置资源。保留标题行中的编号和自建表 ID，修改后重新进入 Play。已发给玩家的自建示例只初始化一次，重开不会覆盖编辑或恢复主动删除的示例。词表编辑器的批准稿是导入来源，后续草稿不会自动进入游戏。

## Windows x64

在工程目录运行 `python Tools/package_fellowship.py --pc Builds/PreviewPC`，输出必须为新目录。原始 Builds/FellowshipPC 含 Unity 自动复制的正式资源，供打包使用。分发 PreviewPC，双击 Sticky Words.exe。打包排除正式词表和原生 Steam 库，保留 Unity 需要的托管程序集。试玩存档位于 `LocalLow/UnihoodStudio/StickyWords Fellowship`。修改程序旁 Lists 中的四份 UTF-8 文本后重开程序，已有词表不会在重新构建时覆盖。

## WebGL

Use Unity 6000.3.11f1 with WebGL Support on this branch. The desktop release keeps its existing profile. The browser version uses the same mainGame scene, input rules, card layout, CRT switch and appearance settings.

1. Build with the WebGL target and execute FellowshipBuild.Build in batch mode. Use a project closed in the Editor. Write logs under the task folder in AI_Temp.
2. Run `python Tools/package_fellowship.py --zip Builds/StickyWords-Review.zip`. Serve Builds/Fellowship over HTTP for local testing. The ZIP contains index.html at its root. The loader supports static hosting without server compression headers.
3. For a portable Windows preview with Python 3 installed, copy the contents of Tools/ReviewLauncher into a dedicated folder and place the content of Builds/Fellowship in its Game subfolder. Play.cmd serves Game at http://127.0.0.1:8734/. Package.cmd validates the editable lists and creates Sticky Words Fellowship Web.zip one folder above the launcher. It never uploads files.
4. On itch.io choose HTML and enable browser play. Use a 16:9 frame, ideally 1280 × 720, with fullscreen available. Test the actual embed with a physical keyboard before submitting.

## Content

The launcher reads four UTF-8 text files in Game/Lists before Unity starts. Save a change and reload the page. The first nonempty line is the title. Each subsequent line is an English word or a Chinese phrase followed by one unaccented pinyin syllable per character, for example 你好 ni hao. A line starting with # supplies the community description. Keep the file names. English.txt is the starting challenge. Chinese.txt seeds the editable First Steps (Pinyin) list once. CommunityEnglish.txt and CommunityChinese.txt provide offline samples. User-created custom lists are local browser data and stay out of the ZIP.

The packaging script seeds missing files from Tools/Lists and keeps existing edits in Builds/Fellowship/Lists. Preserve the user's Lists folder when refreshing a portable installation. The text assets in Resources/ReviewLevels and the samples in BrowserCommunityGateway are fallbacks for builds opened without the launcher. All challenges are on one track for all locales. No production challenge files or Steam sidecars are included.

## 标题和首关验收

选中可查看的挑战卡片，检查卡片和详情标题轻微放大，橙线扫过后消失。点击 Play 时检查 Wildlife 标题与首词同时可见，动画中可以输入。第二、三词不应重播。完成 DODO 后按 Enter 进入下一关，检查新标题与第一题同时出现并自动淡出。按键和计时沿用原玩法。

## Playtest

Use a fresh browser profile. Verify that the Challenges panel opens first. Play Wildlife. Check a wrong key and Backspace. Confirm that the remaining challenges, Custom List and Community stay locked after DUCK and PARROT and unlock only after completing DODO. Reload and check that the panel opens with progress intact. Test English and Chinese, custom editing, local publishing, playing a sample, withdrawing, then reload. A mock publication lasts for this page session. Check the CRT switch, appearance and audio settings. The host controls resolution and fullscreen. The close button and desktop file dialogs are unavailable in this version. Record outcomes in the game roadmap. Local testing does not verify real Steam connectivity.
