using UnityEngine;

namespace SlimeRancher
{
    internal sealed class MoonmistBeacon : MonoBehaviour
    {
        ParticleSystem particles;
        Light lantern;

        internal static MoonmistBeacon Create()
        {
            var root = new GameObject("Mist Lantern waymark");
            var beacon = root.AddComponent<MoonmistBeacon>();
            beacon.particles = root.AddComponent<ParticleSystem>();
            beacon.particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = beacon.particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.85f, 1.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.28f, .95f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .10f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.34f, .96f, .76f, .83f), new Color(1f, .89f, .50f, .9f));
            main.maxParticles = 72;
            var shape = beacon.particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .34f;
            shape.angle = 15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var emission = beacon.particles.emission;
            emission.rateOverTime = 22f;
            var scale = beacon.particles.sizeOverLifetime;
            scale.enabled = true;
            scale.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            root.GetComponent<ParticleSystemRenderer>().sharedMaterial = SuctionVortex.EffectMaterial;
            var glow = new GameObject("Waymark light");
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = Vector3.up * .44f;
            beacon.lantern = glow.AddComponent<Light>();
            beacon.lantern.color = new Color(.51f, 1f, .76f);
            beacon.lantern.range = 4.6f;
            beacon.lantern.intensity = 2f;
            beacon.lantern.shadows = LightShadows.None;
            return beacon;
        }

        internal void Place(Vector3 position)
        {
            gameObject.SetActive(true);
            transform.position = position;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Play();
        }

        internal void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
