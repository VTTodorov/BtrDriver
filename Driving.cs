using System;
using Comfort.Common;
using EFT;
using EFT.Vehicle;
using UnityEngine;

namespace BtrDriver;

/// <summary>
/// Moves the BTR. Once taken, it stays the player's for the rest of the raid and waits where it was left, because
/// going back to the route would make it jump there.
/// </summary>
internal static class Driving
{
    private const float TopSpeed = 14;
    private const float TopReverseSpeed = 5;
    private const float Acceleration = 4;
    private const float Braking = 10;
    private const float Rolling = 2;
    private const float TurnPerSecond = 50;
    private const float HalfLength = 3.8f;
    private const float HalfWidth = 1.3f;
    private const float AxleDistance = 2.4f;
    private const float StandingSpeed = 0.2f;

    public static float Speed { get; private set; }

    private static IntPtr _taken;
    private static BtrController _btr;
    private static float _yaw;
    private static float _heightAboveGround;
    private static bool _loggedFailure;

    /// <summary>
    /// Another mod, or this one before a live update, leaves an object with this name where the BTR has to be.
    /// It stays there while the BTR is the player's, because only the game's objects survive an update.
    /// </summary>
    private static string PlaceName => "BtrDriverPlace" + Singleton<GameWorld>.Instance.GetInstanceID();

    private static Transform _place;
    private static bool _loggedHold;

    /// <summary>Puts the BTR on the place that was left for it, and makes it the player's.</summary>
    public static void TakeToPlace(BtrController btr)
    {
        if (Time.frameCount % 30 != 0 || (_place != null && _place.name == PlaceName))
        {
            return;
        }

        var place = GameObject.Find(PlaceName)?.transform;
        if (place == null)
        {
            return;
        }

        var vehicle = btr.BtrVehicle;
        BtrDriverPlugin.LogSource.LogInfo($"Moving the BTR from {vehicle.transform.position} to {place.position}.");
        _taken = IntPtr.Zero;
        vehicle.transform.SetPositionAndRotation(place.position, place.rotation);
        btr.BtrView.transform.SetPositionAndRotation(place.position, place.rotation);
        Take(vehicle, btr);
    }

    public static bool IsTaken(VehicleBase vehicle)
    {
        return _taken != IntPtr.Zero && vehicle.Pointer == _taken;
    }

    public static void Take(BTRVehicle vehicle, BtrController btr)
    {
        _btr = btr;
        if (IsTaken(vehicle))
        {
            return;
        }

        var body = vehicle.transform;
        Speed = 0;
        _yaw = body.eulerAngles.y;
        _heightAboveGround = Ground.Height(body.position, btr, out var ground) ? Mathf.Clamp(body.position.y - ground, -0.5f, 2f) : 0;
        _taken = vehicle.Pointer;
        _place = (GameObject.Find(PlaceName) ?? new GameObject(PlaceName)).transform;
        _place.SetPositionAndRotation(body.position, body.rotation);
        BtrDriverPlugin.LogSource.LogInfo($"BTR taken over at {body.position}, {_heightAboveGround:0.00} m above the ground.");
    }

    public static void Move(VehicleBase vehicle, float seconds)
    {
        try
        {
            if (seconds <= 0)
            {
                return;
            }

            var gas = Seat.IsTaken && Application.isFocused ? Axis(KeyCode.W, KeyCode.S) : 0;
            var wheel = Seat.IsTaken && Application.isFocused ? Axis(KeyCode.D, KeyCode.A) : 0;
            var brake = !Seat.IsTaken || Input.GetKey(KeyCode.Space);
            Speed = NextSpeed(gas, brake, seconds);

            Hold(vehicle);
            var body = vehicle.transform;
            _yaw += wheel * TurnPerSecond * Mathf.Clamp(Speed / 3, -1f, 1f) * seconds;
            var heading = Quaternion.Euler(0, _yaw, 0);
            var forward = heading * Vector3.forward;
            var right = heading * Vector3.right;
            var position = body.position;
            if (Math.Abs(Speed) > 0.01f && IsBlocked(position, forward * Math.Sign(Speed), right, Math.Abs(Speed) * seconds))
            {
                Speed = 0;
            }

            position += forward * (Speed * seconds);
            Settle(body, position, forward, right, seconds);
            vehicle.currentSpeed = Math.Abs(Speed);
            _place?.SetPositionAndRotation(body.position, body.rotation);
        }
        catch (Exception exception)
        {
            Speed = 0;
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                BtrDriverPlugin.LogSource.LogError($"Could not move the BTR. {exception}");
            }
        }
    }

    /// <summary>The game can still send it along its route, so it is put back to where the player has it.</summary>
    public static void Hold(VehicleBase vehicle)
    {
        if (_place == null || !IsTaken(vehicle))
        {
            return;
        }

        var body = vehicle.transform;
        var away = Vector3.Distance(body.position, _place.position);
        if (away < 0.01f)
        {
            return;
        }

        if (!_loggedHold)
        {
            _loggedHold = true;
            BtrDriverPlugin.LogSource.LogInfo($"The game moved the BTR {away:0.0} m to {body.position}, put back. Further times are not logged.");
        }

        body.SetPositionAndRotation(_place.position, _place.rotation);
    }

    /// <summary>The doors only open for a BTR that stands still.</summary>
    public static void ReportState(BTRVehicle vehicle)
    {
        Hold(vehicle);
        var standing = Math.Abs(Speed) < StandingSpeed;
        vehicle.BtrState = standing ? EBtrState.Stop : EBtrState.Running;
        vehicle.VehicleMoveDirection = Speed < 0 ? EVehicleMoveDirection.Backward : EVehicleMoveDirection.Forward;
    }

    private static float NextSpeed(int gas, bool brake, float seconds)
    {
        if (brake || (gas != 0 && Speed * gas < 0))
        {
            return Mathf.MoveTowards(Speed, 0, Braking * seconds);
        }

        return gas switch
        {
            > 0 => Mathf.MoveTowards(Speed, TopSpeed, Acceleration * seconds),
            < 0 => Mathf.MoveTowards(Speed, -TopReverseSpeed, Acceleration * seconds),
            _ => Mathf.MoveTowards(Speed, 0, Rolling * seconds)
        };
    }

    private static int Axis(KeyCode positive, KeyCode negative)
    {
        return (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);
    }

    private static bool IsBlocked(Vector3 position, Vector3 direction, Vector3 right, float step)
    {
        for (var side = -1; side <= 1; side++)
        {
            // Below this height the wheels climb over it.
            var start = position + Vector3.up * (1.3f - _heightAboveGround) + right * (side * HalfWidth);
            if (Ground.Cast(start, direction, HalfLength + step + 0.2f, _btr, out var hit) && hit.normal.y < 0.6f)
            {
                return true;
            }
        }

        return !Ground.Height(position + direction * (AxleDistance + step), _btr, out _);
    }

    private static void Settle(Transform body, Vector3 position, Vector3 forward, Vector3 right, float seconds)
    {
        if (!Ground.Height(position + forward * AxleDistance, _btr, out var front)
            || !Ground.Height(position - forward * AxleDistance, _btr, out var back)
            || !Ground.Height(position + right * HalfWidth, _btr, out var rightSide)
            || !Ground.Height(position - right * HalfWidth, _btr, out var leftSide))
        {
            // Over an edge. Stays where it was instead of falling through the map.
            Speed = 0;
            return;
        }

        var target = (front + back + rightSide + leftSide) / 4 + _heightAboveGround;
        position.y = Mathf.Lerp(position.y, target, Mathf.Clamp01(10 * seconds));

        var slope = forward * (2 * AxleDistance) + Vector3.up * (front - back);
        var tilt = right * (2 * HalfWidth) + Vector3.up * (rightSide - leftSide);
        var rotation = Quaternion.LookRotation(slope, Vector3.Cross(slope, tilt));
        body.SetPositionAndRotation(position, Quaternion.Slerp(body.rotation, rotation, Mathf.Clamp01(8 * seconds)));
    }
}
