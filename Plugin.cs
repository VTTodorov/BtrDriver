using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.Ballistics;
using EFT.Vehicle;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace BtrDriver;

/// <summary>Lets a passenger of the BTR drive it and fire its gun.</summary>
[BepInPlugin("com.vttodorov.btrdriver", "VTTodorov-BtrDriver", "1.0.0")]
[BepInDependency("com.sptushonka.core", "~5.0.0")]
public class BtrDriverPlugin : BasePlugin
{
    internal static ManualLogSource LogSource { get; private set; }

    /// <summary>Takes and leaves the driver's seat.</summary>
    internal static ConfigEntry<KeyCode> SeatKey { get; private set; }

    internal static ConfigEntry<float> MouseSensitivity { get; private set; }

    public override void Load()
    {
        LogSource = Log;
        SeatKey = Config.Bind("Controls", "Driver seat key", KeyCode.F11, "Takes and leaves the driver's seat while you are inside the BTR.");
        MouseSensitivity = Config.Bind("Controls", "Mouse sensitivity", 2f, "How fast the view turns while driving.");
        new FramePatch().Enable();
        new CameraPatch().Enable();
        new MovePatch().Enable();
        new DeparturePatch().Enable();
        new StatePatch().Enable();
        new EjectPatch().Enable();
        new AimPositionPatch().Enable();
        new AimObjectPatch().Enable();
        new AimOffPatch().Enable();
        new ShotPatch().Enable();
        new ShotOwnerPatch().Enable();
        new SyncPatch().Enable();
        ModulePatch.Summarise("BTR Driver");
    }
}

public class FramePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(GameWorldUnityTickListener), nameof(GameWorldUnityTickListener.Update));
    }

    [PatchPrefix]
    public static void PatchPrefix()
    {
        Seat.Tick();
    }
}

/// <summary>Moves the camera right before drawing, after the game has placed it for this frame.</summary>
public class CameraPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Canvas), nameof(Canvas.SendWillRenderCanvases));
    }

    [PatchPrefix]
    public static void PatchPrefix()
    {
        Seat.PlaceCamera();
    }
}

/// <summary>Replaces driving along the route once the player has taken the BTR over.</summary>
public class MovePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(VehicleBase), nameof(VehicleBase.FixedUpdate));
    }

    [PatchPrefix]
    public static bool PatchPrefix(VehicleBase __instance)
    {
        if (!Driving.IsTaken(__instance))
        {
            return true;
        }

        Driving.Move(__instance, Time.fixedDeltaTime);
        return false;
    }
}

/// <summary>A stop would otherwise end with the driver leaving on the route.</summary>
public class DeparturePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(VehicleBase), nameof(VehicleBase.PauseProcess));
    }

    [PatchPrefix]
    public static bool PatchPrefix(VehicleBase __instance)
    {
        return !Driving.IsTaken(__instance);
    }
}

public class StatePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BTRVehicle), nameof(BTRVehicle.Update));
    }

    [PatchPostfix]
    public static void PatchPostfix(BTRVehicle __instance)
    {
        if (Driving.IsTaken(__instance))
        {
            Driving.ReportState(__instance);
        }
    }
}

/// <summary>Passengers who have not paid are thrown out.</summary>
public class EjectPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BTRVehicle), nameof(BTRVehicle.ExtractPassengers));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BTRVehicle __instance)
    {
        return !Driving.IsTaken(__instance);
    }
}

public class AimPositionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BTRTurretServer), nameof(BTRTurretServer.EnableAimingPosition));
    }

    [PatchPrefix]
    public static bool PatchPrefix()
    {
        return Gun.MayAim;
    }
}

public class AimObjectPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BTRTurretServer), nameof(BTRTurretServer.EnableAimingObject));
    }

    [PatchPrefix]
    public static bool PatchPrefix()
    {
        return Gun.MayAim;
    }
}

public class AimOffPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BTRTurretServer), nameof(BTRTurretServer.DisableAiming));
    }

    [PatchPrefix]
    public static bool PatchPrefix()
    {
        return Gun.MayAim;
    }
}

public class ShotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.InitiateShot));
    }

    [PatchPrefix]
    public static void PatchPrefix(Player.FirearmController __instance, ref Vector3 shotPosition, ref Vector3 shotDirection)
    {
        Gun.Steer(__instance, ref shotPosition, ref shotDirection);
    }
}

public class ShotOwnerPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BallisticsCalculator), nameof(BallisticsCalculator.CreateShot));
    }

    [PatchPrefix]
    public static void PatchPrefix(ref int playerRaidId)
    {
        Gun.Credit(ref playerRaidId);
    }

    [PatchPostfix]
    public static void PatchPostfix(Shot __result)
    {
        Gun.ReportOwner(__result);
    }
}

/// <summary>Copies the BTR's place to the BTR that is seen, so the place has to be right by then.</summary>
public class SyncPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BtrController), nameof(BtrController.SyncBtrOffline));
    }

    [PatchPrefix]
    public static void PatchPrefix(BtrController __instance)
    {
        if (__instance.BtrVehicle != null)
        {
            Driving.Hold(__instance.BtrVehicle);
        }
    }
}
