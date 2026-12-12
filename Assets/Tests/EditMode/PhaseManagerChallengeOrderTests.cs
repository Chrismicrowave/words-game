using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

[TestFixture]
public sealed class PhaseManagerChallengeOrderTests
{
    private string testRoot;
    private string customDirectory;
    private WordListLibraryService library;
    private GameObject phaseManagerObject;
    private PhaseManager phaseManager;
    private GameConfig config;
    private GameConfigProfile profile;
    private FixedWordListProvider fixedProvider;
    private PhaseManager previousPhaseManager;

    [SetUp]
    public void SetUp()
    {
        testRoot = Path.Combine(Path.GetTempPath(), "StickyWordsChallengeOrderTests-" + Guid.NewGuid().ToString("N"));
        customDirectory = Path.Combine(testRoot, "Levels", "Custom");
        Directory.CreateDirectory(customDirectory);
        library = new WordListLibraryService(customDirectory, Path.Combine(testRoot, "Library.json"));

        previousPhaseManager = Services.Get<PhaseManager>();
        Services.Register<PhaseManager>(null);

        profile = ScriptableObject.CreateInstance<GameConfigProfile>();
        profile.unlockAllFeatures = true;
        profile.maxWordsPerList = 0;
        config = ScriptableObject.CreateInstance<GameConfig>();
        config.activeProfile = profile;

        phaseManagerObject = new GameObject("PhaseManager challenge order test");
        phaseManagerObject.SetActive(false);
        phaseManager = phaseManagerObject.AddComponent<PhaseManager>();
        phaseManager.SetWordListLibraryForTests(library);
        FieldInfo configField = typeof(PhaseManager).GetField("config", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(configField);
        configField.SetValue(phaseManager, config);
        Services.Register<PhaseManager>(phaseManager);
        phaseManagerObject.SetActive(true);
        Assert.AreSame(phaseManager, Services.Get<PhaseManager>());
    }

    [TearDown]
    public void TearDown()
    {
        if (phaseManagerObject != null) UnityEngine.Object.DestroyImmediate(phaseManagerObject);
        if (fixedProvider != null) UnityEngine.Object.DestroyImmediate(fixedProvider);
        if (config != null) UnityEngine.Object.DestroyImmediate(config);
        if (profile != null) UnityEngine.Object.DestroyImmediate(profile);
        Services.Register<PhaseManager>(previousPhaseManager);

        if (!string.IsNullOrEmpty(testRoot)
            && Path.GetFileName(testRoot).StartsWith("StickyWordsChallengeOrderTests-", StringComparison.Ordinal)
            && Directory.Exists(testRoot))
            Directory.Delete(testRoot, true);
    }

    [Test]
    public void ChallengeModeRejectsJumpAndReorderButAllowsSequentialAdvance()
    {
        string path = WriteCustom("challenge-mode.txt", "first", "second", "third");
        phaseManager.CurrentLevelMode = LevelMode.Custom;
        Assert.IsTrue(phaseManager.LoadWordList(new LevelWordListProvider(path, true)));

        int modeChanges = 0;
        phaseManager.OnLevelModeChanged += () => modeChanges++;
        phaseManager.CurrentLevelMode = LevelMode.Challenge;

        Assert.AreEqual(1, modeChanges, "HUD controls need a notification during challenge selection.");
        Assert.IsTrue(phaseManager.IsChallengeOrderLocked,
            "A LevelWordListProvider in Challenge mode matches the completion qualification gate.");
        int phaseChanges = 0;
        phaseManager.OnPhaseWordChanged += _ => phaseChanges++;

        Assert.IsFalse(phaseManager.CanJumpToPhase);
        Assert.IsFalse(phaseManager.JumpToPhase(2));
        Assert.IsFalse(phaseManager.MovePhase(0, 2));
        Assert.AreEqual(0, phaseManager.CurrentPhaseIndex);
        CollectionAssert.AreEqual(new[] { "first", "second", "third" }, phaseManager.Words);
        Assert.AreEqual(0, phaseChanges, "Rejected navigation must not restart or change the active phase.");

        Assert.IsTrue(phaseManager.AdvancePhase(), "Challenge progression must continue through authored order.");
        Assert.AreEqual(1, phaseManager.CurrentPhaseIndex);
        Assert.AreEqual("second", phaseManager.CurrentWord);
        Assert.AreEqual(1, phaseChanges);
    }

    [Test]
    public void FixedProviderFollowsVisibleChallengeOrCustomMode()
    {
        fixedProvider = ScriptableObject.CreateInstance<FixedWordListProvider>();
        Assert.IsTrue(phaseManager.LoadWordList(fixedProvider));
        Assert.AreEqual(LevelMode.Challenge, phaseManager.CurrentLevelMode,
            "GameCoordinator's fallback retains its default restore mode.");

        Assert.IsTrue(phaseManager.IsChallengeOrderLocked,
            "The fallback is presented as Challenge, so its skip control follows that visible mode.");
        Assert.IsFalse(phaseManager.CanJumpToPhase);
        Assert.IsFalse(phaseManager.JumpToPhase(0));

        phaseManager.CurrentLevelMode = LevelMode.Custom;
        Assert.IsFalse(phaseManager.IsChallengeOrderLocked);
        Assert.IsTrue(phaseManager.CanJumpToPhase);
        Assert.IsTrue(phaseManager.JumpToPhase(0));
    }

    [Test]
    public void CustomModeRetainsJumpAndReorderBehavior()
    {
        string path = WriteCustom("custom-mode.txt", "first", "second", "third");
        phaseManager.CurrentLevelMode = LevelMode.Custom;
        Assert.IsTrue(phaseManager.LoadWordList(new LevelWordListProvider(path, true)));

        Assert.IsTrue(phaseManager.CanJumpToPhase);
        Assert.IsTrue(phaseManager.JumpToPhase(2));
        Assert.AreEqual(2, phaseManager.CurrentPhaseIndex);

        Assert.IsTrue(phaseManager.MovePhase(2, 0));
        CollectionAssert.AreEqual(new[] { "third", "first", "second" }, phaseManager.Words);
    }

    [Test]
    public void ChallengeProviderPathStillLocksJumpWhenModeIsCustom()
    {
        string path = Path.Combine(LevelWordListProvider.GetChallengeDirectory(), "__missing-order-test.txt");
        var challengeProvider = new LevelWordListProvider(path, true);
        Assert.IsFalse(challengeProvider.IsEditable);
        Assert.IsTrue(LevelWordListProvider.IsChallengeFilePath(challengeProvider.FilePath));

        // Simulate a stale mode restored around an already-active challenge provider.
        FieldInfo providerField = typeof(PhaseManager).GetField("activeProvider", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo wordsField = typeof(PhaseManager).GetField("words", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(providerField);
        Assert.IsNotNull(wordsField);
        providerField.SetValue(phaseManager, challengeProvider);
        wordsField.SetValue(phaseManager, new List<string> { "first", "second" });
        phaseManager.CurrentLevelMode = LevelMode.Custom;

        Assert.IsTrue(phaseManager.IsChallengeOrderLocked);
        Assert.IsFalse(phaseManager.CanJumpToPhase);
        Assert.IsFalse(phaseManager.JumpToPhase(1));
        Assert.AreEqual(0, phaseManager.CurrentPhaseIndex);
    }

    private string WriteCustom(string fileName, params string[] words)
    {
        string path = Path.Combine(customDirectory, fileName);
        File.WriteAllText(path, "// u:" + Guid.NewGuid().ToString("N") + "\n" + string.Join("\n", words));
        return path;
    }
}
