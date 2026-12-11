using System;
using UnityEngine;

namespace Pulsar.DataClasses
{
/// <summary>
/// Lets us have MonoBehaviors listen for MainCamera changing without needing
/// to use Camera.Main queries. Also lets us track various status about the
/// camera and screen.
/// </summary>
public static class CameraData
{
    /*
     * Use this if you want to keep a reference to the camera, and listen for
     * changes rather than getting the camera every time you need it.
     * It's likely a small efficiency gain; but if constantly getting the
     * MainCamera winds up being a bottleneck somewhere, I wanted to have this
     * as an easy win.
     * If you do uncomment this, make it get called when MainCamera is set
     */
    public static event Action<Camera> MainCameraChanged;

    private static Camera s_mainCamera;

    public static Camera MainCamera
    {
        get => !s_mainCamera ? Camera.main : s_mainCamera;
        set
        {
            s_mainCamera = value;
            MainCameraChanged?.Invoke(value);
        }
    }

    public static Vector2 ScreenSize => MainCamera ? MainCamera.pixelRect.size:  Vector2.zero;
}
}
