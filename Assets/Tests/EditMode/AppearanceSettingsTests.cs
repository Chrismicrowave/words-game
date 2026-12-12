using System.Linq;
using NUnit.Framework;
using System.Collections.Generic;

public sealed class AppearanceSettingsTests
{
    [Test]
    public void StableIdsAndFallbackMatchBlueDefault()
    {
        Assert.AreEqual(7, AppearanceSettings.Ids.Distinct().Count());
        Assert.AreEqual("blue", AppearanceSettings.Resolve(null));
        Assert.AreEqual("blue", AppearanceSettings.Resolve("retired-skin"));
        foreach (string id in AppearanceSettings.Ids)
            Assert.AreEqual(id, AppearanceSettings.Resolve(id));
    }

    [Test]
    public void KeyboardDefaultsToOriginalIndependentlyOfBlueInterface()
    {
        Assert.AreEqual(7, AppearanceSettings.KeyboardIds.Distinct().Count());
        Assert.AreEqual("original", AppearanceSettings.ResolveKeyboard(null));
        Assert.AreEqual("original", AppearanceSettings.ResolveKeyboard("blue"));
        Assert.AreEqual("original", AppearanceSettings.ResolveKeyboard("retired-skin"));
        Assert.AreEqual("blue", AppearanceSettings.Resolve("original"));
        foreach (string id in AppearanceSettings.KeyboardIds)
            Assert.AreEqual(id, AppearanceSettings.ResolveKeyboard(id));
    }

    [Test]
    public void ResetClearsBothChoicesButPreservesIdentity()
    {
        var removed = new HashSet<string>();
        SettingsManager.DeleteSettingsPreferenceKeys(key => removed.Add(key));
        Assert.Contains(AppearanceSettings.InterfaceKey, removed.ToList());
        Assert.Contains(AppearanceSettings.KeyboardKey, removed.ToList());
        Assert.IsFalse(removed.Contains(SettingsManager.KeyPlayerName));
    }
}
