using NUnit.Framework;

public sealed class BackdropSettingsTests
{
    [Test]
    public void SettingsResetRemovesTextColorAndMotionTogether()
    {
        var removed = new System.Collections.Generic.List<string>();
        SettingsManager.DeleteSettingsPreferenceKeys(removed.Add);
        CollectionAssert.IsSubsetOf(new[]
        {
            BackdropSettings.ColorKey, BackdropSettings.MotionKey,
            BackdropSettings.LargeKey, BackdropSettings.SmallKey
        }, removed);
        Assert.IsFalse(removed.Contains(SettingsManager.KeyPlayerName));
    }

    [Test]
    public void ClassicMatchesBothAuthoredPeriods()
    {
        Assert.AreEqual(0, BackdropSettings.Offset(BackdropMotion.Classic, true, 0, 0));
        Assert.AreEqual(-1920, BackdropSettings.Offset(BackdropMotion.Classic, false, 0, 0));
        Assert.AreEqual(-960, BackdropSettings.Offset(BackdropMotion.Classic, true, 10, 0));
        Assert.AreEqual(-1920, BackdropSettings.Offset(BackdropMotion.Classic, true, 20, 0));
        Assert.AreEqual(0, BackdropSettings.Offset(BackdropMotion.Classic, false, 20, 0));
        Assert.AreEqual(0, BackdropSettings.Offset(BackdropMotion.Classic, true, 40, 0));
        Assert.AreEqual(-1920, BackdropSettings.Offset(BackdropMotion.Classic, false, 40 + 5d / 6, 0), 0.001);
    }

    [Test]
    public void ContinuousMotionRepeatsEveryPhrase()
    {
        float Position(BackdropMotion mode, bool large, double seconds) =>
            BackdropSettings.Offset(mode, large, seconds, 320);
        Assert.AreEqual(-80f, Position(BackdropMotion.Left, true, 1));
        Assert.AreEqual(-240f, Position(BackdropMotion.Right, true, 1));
        Assert.AreEqual(-80f, Position(BackdropMotion.Counter, true, 5));
        Assert.AreEqual(-240f, Position(BackdropMotion.Counter, false, 5));
        Assert.AreEqual(0, Position(BackdropMotion.Still, true, 10));
        Assert.AreEqual(0, Position(BackdropMotion.Off, false, 10));
        Assert.AreEqual(BackdropMotion.Classic, BackdropSettings.DecodeMotion("unknown"));
    }

    [Test]
    public void PhrasesAreSingleLineAndDoNotSplitSurrogatePairs()
    {
        Assert.AreEqual("词 表", BackdropSettings.Clean("  词\n表 "));
        Assert.AreEqual("", BackdropSettings.Clean(null));
        Assert.AreEqual("", BackdropSettings.Clean("  "));
        string prefix = new string('a', BackdropSettings.MaxLength - 1);
        Assert.AreEqual(prefix, BackdropSettings.Clean(prefix + "\U0001F34E"));
        Assert.AreEqual(BackdropSettings.MaxLength, BackdropSettings.Clean(prefix + "abcd").Length);
    }
}
