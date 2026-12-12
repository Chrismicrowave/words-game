using System.Collections.Generic;

/// <summary>
/// Tracks gameplay-input blockers by owner so closing one modal cannot release another.
/// </summary>
public sealed class GameplayBlockerRegistry
{
    private sealed class OwnerBlock
    {
        public readonly object Owner;
        public bool AllowsOwnedConfirmation;

        public OwnerBlock(object owner, bool allowsOwnedConfirmation)
        {
            Owner = owner;
            AllowsOwnedConfirmation = allowsOwnedConfirmation;
        }
    }

    private readonly List<OwnerBlock> owners = new List<OwnerBlock>();

    public bool IsBlocked => owners.Count > 0;

    public void SetBlocked(object owner, bool blocked, bool allowsOwnedConfirmation = false)
    {
        if (owner == null)
            return;

        int ownerIndex = FindOwner(owner);
        if (blocked)
        {
            if (ownerIndex < 0)
                owners.Add(new OwnerBlock(owner, allowsOwnedConfirmation));
            else
                owners[ownerIndex].AllowsOwnedConfirmation = allowsOwnedConfirmation;
        }
        else if (ownerIndex >= 0)
        {
            owners.RemoveAt(ownerIndex);
        }
    }

    public bool CanRunOwnedConfirmation(object owner)
    {
        int ownerIndex = FindOwner(owner);
        if (ownerIndex < 0)
            return false;

        return owners[ownerIndex].AllowsOwnedConfirmation && !HasOtherOwner(owner);
    }

    public bool HasSoleConfirmationOwner => owners.Count == 1
        && owners[0].AllowsOwnedConfirmation;

    public bool HasOtherOwner(object owner)
    {
        foreach (OwnerBlock candidate in owners)
        {
            if (!object.ReferenceEquals(candidate.Owner, owner))
                return true;
        }

        return false;
    }

    private int FindOwner(object owner)
    {
        for (int i = 0; i < owners.Count; i++)
        {
            if (object.ReferenceEquals(owners[i].Owner, owner))
                return i;
        }

        return -1;
    }
}
