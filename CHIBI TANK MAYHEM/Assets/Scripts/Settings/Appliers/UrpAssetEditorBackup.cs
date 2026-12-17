using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine.Rendering.Universal;

namespace GameOptions
{
    public sealed class UrpAssetEditorBackup
    {
        private readonly Dictionary<UniversalRenderPipelineAsset, (float shadowDistance, int shadowmapResolution, int msaa)> _originals = new Dictionary<UniversalRenderPipelineAsset, (float, int, int)>();
    
        [Conditional("UNITY_EDITOR")]
        public void Remember(UniversalRenderPipelineAsset asset)
        {
            if(_originals.ContainsKey(asset)) return; // solo importa el valor previo al primer cambio

            _originals[asset] = (asset.shadowDistance, asset.mainLightShadowmapResolution, asset.msaaSampleCount);
        }

        [Conditional("UNITY_EDITOR")]
        public void RestoreAll()
        {
            foreach(var pair in _originals)
            {
                UniversalRenderPipelineAsset asset = pair.Key;
                var original = pair.Value;

                if(asset == null) continue;

                asset.shadowDistance = original.shadowDistance;
                asset.mainLightShadowmapResolution = original.shadowmapResolution;
                asset.msaaSampleCount = original.msaa;
            }

            _originals.Clear();
        }
    }
}