using EFT;
using UnityEngine;

namespace BtrDriver;

/// <summary>The game's list of actions, which offers to get out or talk to the driver. It is hidden while driving.</summary>
internal static class Prompt
{
    private static GamePlayerOwner _owner;

    public static void Hide()
    {
        if (_owner == null)
        {
            _owner = Object.FindObjectOfType<GamePlayerOwner>();
        }

        if (_owner?.AvailableInteractionState?.Value != null)
        {
            _owner.ClearInteractionState();
        }
    }

    public static void Restore()
    {
        if (_owner != null)
        {
            _owner.InteractionsChangedHandler();
        }
    }
}
