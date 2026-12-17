using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameOptions
{
    [RequireComponent(typeof(Volume))]
    public class BrightnessApplier : SettingsListener
    {
        private ColorAdjustments _colorAdjustments;

        private void Awake() 
        {
            // .profile (no .sharedProfile) crea una copia en memoria: no ensucia el asset del proyecto
            VolumeProfile profile = GetComponent<Volume>().profile;

            if(!profile.TryGet(out _colorAdjustments))
                _colorAdjustments = profile.Add<ColorAdjustments>(overrides: false);    
        }

        protected override void Apply(GameSettings settings)
        {
            _colorAdjustments.postExposure.Override(settings.brightness);
        }
    }
}