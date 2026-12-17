using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameOptions
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraAntialiasingApplier : SettingsListener
    {
        private UniversalAdditionalCameraData _cameraData;

        private void Awake() 
        {
            _cameraData = GetComponent<Camera>().GetUniversalAdditionalCameraData();
        }

        protected override void Apply(GameSettings settings)
        {
            _cameraData.antialiasing = settings.antialiasing.ToCameraAntialiasing();
        }
    }
}