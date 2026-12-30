using System;
using Comfort.Common;
using EFT;
using EFT.Vehicle;
using UnityEngine;

namespace BtrDriver;

/// <summary>The driver's seat: taking and leaving it, and the view from it.</summary>
internal static class Seat
{
    private const float CameraDistance = 10;
    private const float CameraHeight = 3.5f;

    /// <summary>Whether the player is driving right now.</summary>
    public static bool IsTaken { get; private set; }

    private static int _lastFrame = -1;
    private static float _yaw;
    private static float _pitch;
    private static Transform _camera;
    private static Vector3 _cameraPosition;
    private static Quaternion _cameraRotation;
    private static bool _loggedFailure;

    public static void Tick()
    {
        if (_lastFrame == Time.frameCount)
        {
            return;
        }

        _lastFrame = Time.frameCount;
        try
        {
            RestoreCamera();
            var me = Singleton<GameWorld>.Instance?.MainPlayer;
            var btr = BtrController.Instance;
            if (me != null && btr?.BtrVehicle != null && btr.BtrView != null)
            {
                Driving.TakeToPlace(btr);
            }

            var inside = me != null && me.HealthController?.IsAlive == true && me.BtrState == EPlayerBtrState.Inside
                && btr?.BtrVehicle != null && btr.BtrView != null;
            if (!inside)
            {
                Leave(btr);
                Hud.Hide();
                return;
            }

            if (Input.GetKeyDown(BtrDriverPlugin.SeatKey.Value))
            {
                if (IsTaken)
                {
                    Leave(btr);
                }
                else
                {
                    Take(btr);
                }
            }

            if (!IsTaken)
            {
                Hud.Show($"{BtrDriverPlugin.SeatKey.Value}: drive the BTR", false);
                return;
            }

            if (Application.isFocused && Time.timeScale > 0f)
            {
                _yaw += Input.GetAxisRaw("Mouse X") * BtrDriverPlugin.MouseSensitivity.Value;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxisRaw("Mouse Y") * BtrDriverPlugin.MouseSensitivity.Value, -35f, 60f);
            }

            Prompt.Hide();
            Gun.Tick(btr, Pivot(btr), Quaternion.Euler(_pitch, _yaw, 0) * Vector3.forward);
            Hud.Show($"{Math.Abs(Driving.Speed) * 3.6f:0} km/h   {Gun.Status}\nW A S D: drive   Space: brake   Left mouse: fire   {BtrDriverPlugin.SeatKey.Value}: back to your seat", true);
        }
        catch (Exception exception)
        {
            IsTaken = false;
            LogOnce(exception);
        }
    }

    public static void PlaceCamera()
    {
        if (!IsTaken || _camera != null)
        {
            return;
        }

        try
        {
            var btr = BtrController.Instance;
            var camera = Camera.main;
            if (btr?.BtrView == null || camera == null)
            {
                return;
            }

            _camera = camera.transform;
            _cameraPosition = _camera.localPosition;
            _cameraRotation = _camera.localRotation;

            var rotation = Quaternion.Euler(_pitch, _yaw, 0);
            var pivot = Pivot(btr);
            var back = rotation * Vector3.back;
            var distance = Ground.Cast(pivot, back, CameraDistance, btr, out var hit) ? Math.Max(hit.distance - 0.4f, 0.5f) : CameraDistance;
            _camera.position = pivot + back * distance;
            _camera.rotation = rotation;
        }
        catch (Exception exception)
        {
            IsTaken = false;
            LogOnce(exception);
        }
    }

    private static void Take(BtrController btr)
    {
        Driving.Take(btr.BtrVehicle, btr);
        var forward = btr.BtrView.transform.eulerAngles;
        _yaw = forward.y;
        _pitch = 10;
        IsTaken = true;
        BtrDriverPlugin.LogSource.LogInfo($"Driving. {Gun.Describe(btr)}");
    }

    private static void Leave(BtrController btr)
    {
        if (!IsTaken)
        {
            return;
        }

        IsTaken = false;
        Gun.Release(btr);
        Prompt.Restore();
        BtrDriverPlugin.LogSource.LogInfo("Left the driver's seat.");
    }

    /// <summary>The game works with its own camera place between frames.</summary>
    private static void RestoreCamera()
    {
        if (_camera != null)
        {
            _camera.localPosition = _cameraPosition;
            _camera.localRotation = _cameraRotation;
        }

        _camera = null;
    }

    private static Vector3 Pivot(BtrController btr)
    {
        return btr.BtrView.transform.position + Vector3.up * CameraHeight;
    }

    private static void LogOnce(Exception exception)
    {
        if (!_loggedFailure)
        {
            _loggedFailure = true;
            BtrDriverPlugin.LogSource.LogError($"The driver's seat failed. {exception}");
        }
    }
}
