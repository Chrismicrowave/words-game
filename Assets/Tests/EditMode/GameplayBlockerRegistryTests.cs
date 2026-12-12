using NUnit.Framework;

[TestFixture]
public sealed class GameplayBlockerRegistryTests
{
    [Test]
    public void ReleasingSettingsDoesNotReleaseAnotherModalOwner()
    {
        var blockers = new GameplayBlockerRegistry();
        object settings = new object();
        object completionPanel = new object();

        blockers.SetBlocked(settings, true);
        blockers.SetBlocked(completionPanel, true, true);
        blockers.SetBlocked(settings, false);

        Assert.IsTrue(blockers.IsBlocked);
        Assert.IsTrue(blockers.CanRunOwnedConfirmation(completionPanel),
            "Closing Settings must leave the completion panel as the active blocker and confirm owner.");
    }

    [Test]
    public void CompletionPanelCanConfirmOnlyWhenItIsTheSoleBlockOwner()
    {
        var blockers = new GameplayBlockerRegistry();
        object settings = new object();
        object completionPanel = new object();

        blockers.SetBlocked(completionPanel, true, true);
        Assert.IsTrue(blockers.CanRunOwnedConfirmation(completionPanel));

        blockers.SetBlocked(settings, true);
        Assert.IsFalse(blockers.CanRunOwnedConfirmation(completionPanel),
            "Settings must prevent the underlying completion panel from consuming Enter.");

        blockers.SetBlocked(settings, false);
        Assert.IsTrue(blockers.CanRunOwnedConfirmation(completionPanel));
    }

    [Test]
    public void RepeatedEnableAndDisableCallsAreIdempotent()
    {
        var blockers = new GameplayBlockerRegistry();
        object settings = new object();

        blockers.SetBlocked(settings, true);
        blockers.SetBlocked(settings, true);
        blockers.SetBlocked(settings, false);

        Assert.IsFalse(blockers.IsBlocked);
    }
}
