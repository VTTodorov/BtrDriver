using System;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using EFT.Vehicle;
using UnityEngine;

namespace BtrDriver;

/// <summary>Aims the turret and pulls the trigger of the gunner bot, who holds the BTR's gun.</summary>
internal static class Gun
{
    private const float Range = 400;

    /// <summary>The gunner may not turn the turret while the player aims it.</summary>
    public static bool MayAim => !Seat.IsTaken || _aiming;

    public static string Status { get; private set; } = "";

    private static bool _aiming;
    private static bool _firing;
    private static float _nextReload;
    private static Vector3 _target;
    private static bool _loggedOwner;

    public static void Tick(BtrController btr, Vector3 eye, Vector3 direction)
    {
        // Starts past the BTR, so that nobody on board is in the way.
        var start = eye + direction * 4;
        var target = Ground.CastAtAnyone(start, direction, Range, btr, out var hit) ? hit.point : start + direction * Range;
        _target = target;
        Aim(btr, turret => turret.EnableAimingPosition(target));

        var gun = Firearm(btr);
        if (gun == null)
        {
            Status = "No gunner, the gun does not work";
            return;
        }

        var rounds = gun.Item?.GetCurrentMagazineCount() ?? 0;
        var fire = Input.GetKey(KeyCode.Mouse0) && Application.isFocused && Time.timeScale > 0f;
        if (fire || _firing)
        {
            if (gun.IsTriggerPressed != fire)
            {
                gun.SetTriggerPressed(fire);
            }

            _firing = fire;
        }

        if (rounds == 0 && Time.time > _nextReload)
        {
            _nextReload = Time.time + 2;
            btr.BotShooterBtr.WeaponManager?.Reload?.TryReload();
        }

        Status = rounds > 0 ? $"{rounds} rounds" : "Reloading";
    }

    /// <summary>The turret turns slowly and cannot point low, so its bullets are sent to the crosshair instead.</summary>
    public static void Steer(Player.FirearmController gun, ref Vector3 position, ref Vector3 direction)
    {
        if (!Seat.IsTaken || gun == null || gun.Pointer != Firearm(BtrController.Instance)?.Pointer)
        {
            return;
        }

        var wanted = (_target - position).normalized;

        // From outside the hull, which is in the way when aiming low.
        position += wanted * Math.Min(3f, Vector3.Distance(position, _target) / 2);
        direction = wanted;
    }

    /// <summary>A shot belongs to whoever fired it, and so do its kills. The gunner's become the driver's.</summary>
    public static void Credit(ref int shooter)
    {
        var gunner = Seat.IsTaken ? BtrController.Instance?.BotShooterBtr?.GetPlayer : null;
        if (gunner != null && shooter == gunner.RaidId)
        {
            shooter = Singleton<GameWorld>.Instance.MainPlayer.RaidId;
        }
    }

    public static void ReportOwner(Shot shot)
    {
        if (!_loggedOwner && Seat.IsTaken && shot?.Weapon != null && shot.Weapon.Pointer == Firearm(BtrController.Instance)?.Item?.Pointer)
        {
            _loggedOwner = true;
            var owner = shot.Player?.iPlayer;
            BtrDriverPlugin.LogSource.LogInfo($"The BTR's shots belong to {owner?.Profile?.Nickname}, {(owner?.IsYourPlayer == true ? "the player" : "not the player")}.");
        }
    }

    public static void Release(BtrController btr)
    {
        if (btr?.BtrVehicle == null)
        {
            return;
        }

        if (_firing)
        {
            _firing = false;
            Firearm(btr)?.SetTriggerPressed(false);
        }

        Aim(btr, turret => turret.DisableAiming());
    }

    public static string Describe(BtrController btr)
    {
        var gun = Firearm(btr);
        return gun == null
            ? $"No gun found, the gunner is {(btr.BotShooterBtr == null ? "missing" : "there")}."
            : $"Gun {gun.Item?.StringTemplateId} with {gun.Item?.GetCurrentMagazineCount()} round(s).";
    }

    private static void Aim(BtrController btr, Action<BTRTurretServer> order)
    {
        var turret = btr.BtrVehicle.BTRTurret;
        if (turret == null)
        {
            return;
        }

        _aiming = true;
        try
        {
            order(turret);
        }
        finally
        {
            _aiming = false;
        }
    }

    private static Player.FirearmController Firearm(BtrController btr)
    {
        var gunner = btr?.BotShooterBtr;
        return gunner == null ? null : gunner.GetPlayer?.HandsController?.TryCast<Player.FirearmController>();
    }
}
