using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;

namespace ArsenalUI.GameUi;

/// <summary>Which game states <see cref="GameState.Check"/> looks at.</summary>
[Flags]
public enum GameChecks
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>A character is logged in.</summary>
    LoggedIn = 1,

    /// <summary>Not in combat.</summary>
    Combat = 2,

    /// <summary>Not in a cutscene.</summary>
    Cutscene = 4,

    /// <summary>Not changing areas.</summary>
    Travel = 8,

    /// <summary>Not crafting.</summary>
    Crafting = 16,

    /// <summary>Not gathering.</summary>
    Gathering = 32,

    /// <summary>Not fishing.</summary>
    Fishing = 64,

    /// <summary>Not in a dialogue, shop or other event.</summary>
    Occupied = 128,

    /// <summary>Not knocked out.</summary>
    KnockedOut = 256,

    /// <summary>Not inside a duty.</summary>
    Duty = 512,

    /// <summary>What most actions need: logged in, and not fighting, watching, travelling, working, talking or knocked out.</summary>
    Default = LoggedIn | Combat | Cutscene | Travel | Crafting | Gathering | Fishing | Occupied | KnockedOut,
}

/// <summary>
/// Whether the game lets an action happen now, and if not why, as a <see cref="GameBlock"/> that
/// <c>ArFrame.BlockText</c> says to the player. Gear set switching, automation and teleports all
/// need this; read through Dalamud's conditions, nothing written.
/// </summary>
public sealed class GameState
{
    private readonly ICondition condition;
    private readonly IClientState clientState;

    /// <summary>A reader over Dalamud's conditions and client state.</summary>
    public GameState(ICondition condition, IClientState clientState)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(clientState);
        this.condition = condition;
        this.clientState = clientState;
    }

    /// <summary>The first reason among <paramref name="checks"/> that blocks an action now, or <see cref="GameBlock.None"/>.</summary>
    public GameBlock Check(GameChecks checks = GameChecks.Default)
    {
        if (checks.HasFlag(GameChecks.LoggedIn) && !clientState.IsLoggedIn)
        {
            return GameBlock.NotLoggedIn;
        }

        if (checks.HasFlag(GameChecks.Travel) && (condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51]))
        {
            return GameBlock.BetweenAreas;
        }

        if (checks.HasFlag(GameChecks.Cutscene) && (condition[ConditionFlag.WatchingCutscene] || condition[ConditionFlag.WatchingCutscene78] || condition[ConditionFlag.OccupiedInCutSceneEvent]))
        {
            return GameBlock.Cutscene;
        }

        if (checks.HasFlag(GameChecks.Combat) && condition[ConditionFlag.InCombat])
        {
            return GameBlock.InCombat;
        }

        if (checks.HasFlag(GameChecks.KnockedOut) && condition[ConditionFlag.Unconscious])
        {
            return GameBlock.KnockedOut;
        }

        if (checks.HasFlag(GameChecks.Crafting) && (condition[ConditionFlag.Crafting] || condition[ConditionFlag.ExecutingCraftingAction]))
        {
            return GameBlock.Crafting;
        }

        if (checks.HasFlag(GameChecks.Fishing) && condition[ConditionFlag.Fishing])
        {
            return GameBlock.Fishing;
        }

        if (checks.HasFlag(GameChecks.Gathering) && (condition[ConditionFlag.Gathering] || condition[ConditionFlag.ExecutingGatheringAction]))
        {
            return GameBlock.Gathering;
        }

        if (checks.HasFlag(GameChecks.Occupied) && (condition[ConditionFlag.OccupiedInEvent] || condition[ConditionFlag.OccupiedInQuestEvent] || condition[ConditionFlag.Occupied]
            || condition[ConditionFlag.Occupied30] || condition[ConditionFlag.Occupied33] || condition[ConditionFlag.Occupied38] || condition[ConditionFlag.Occupied39]
            || condition[ConditionFlag.OccupiedSummoningBell]))
        {
            return GameBlock.Occupied;
        }

        if (checks.HasFlag(GameChecks.Duty) && (condition[ConditionFlag.BoundByDuty] || condition[ConditionFlag.BoundByDuty56] || condition[ConditionFlag.BoundByDuty95]))
        {
            return GameBlock.InDuty;
        }

        return GameBlock.None;
    }
}
