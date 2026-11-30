using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SlimeRancher
{
    [Serializable, VolumeComponentMenu("Ranch/Sunbeams")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class RanchSunbeams : VolumeComponent, IPostProcessComponent
    {
        [Tooltip("Light scattered by mist between the camera and the scene.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 3f);
        [Tooltip("Furthest distance in metres to sample along each camera ray.")]
        public ClampedFloatParameter distance = new ClampedFloatParameter(52f, 8f, 90f);

        public bool IsActive() => intensity.value > 0f;
    }
}
