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
    public void ResetClearsBothChoicesButPreservesIdentity()
    {
        var removed = new HashSet<string>();
        SettingsManager.DeleteSettingsPreferenceKeys(key => removed.Add(key));
        Assert.Contains(AppearanceSettings.InterfaceKey, removed.ToList());
        Assert.Contains(AppearanceSettings.KeyboardKey, removed.ToList());
        Assert.IsFalse(removed.Contains(SettingsManager.KeyPlayerName));
    }
}
