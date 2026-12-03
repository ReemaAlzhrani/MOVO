using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace Movo.Gameplay
{
    // Keeps Mixed Reality passthrough on for the whole session, whatever the MR template UI does.
    // Passthrough on Quest (OpenXR + AR Foundation) needs the camera's ARCameraManager enabled
    // and a fully transparent camera background.
    public class ForcePassthrough : MonoBehaviour
    {
        [Tooltip("XR camera (Main Camera under XR Origin). Empty = Camera.main.")]
        [SerializeField] private Camera xrCamera;

        private ARCameraManager cameraManager;
        private bool warned;

        private void Start()
        {
            if (xrCamera == null) xrCamera = Camera.main;
            if (xrCamera != null) cameraManager = xrCamera.GetComponent<ARCameraManager>();
            if (cameraManager == null) Debug.LogWarning("[MOVO] ForcePassthrough: no ARCameraManager on the XR camera.", this);
        }

        private void LateUpdate()
        {
            if (xrCamera == null) return;

            if (cameraManager != null && !cameraManager.enabled)
            {
                cameraManager.enabled = true;
                if (!warned) { Debug.Log("[MOVO] Passthrough was turned off by another script; turned it back on."); warned = true; }
            }

            if (xrCamera.clearFlags != CameraClearFlags.SolidColor) xrCamera.clearFlags = CameraClearFlags.SolidColor;
            if (xrCamera.backgroundColor.a != 0f) xrCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        }
    }
}
