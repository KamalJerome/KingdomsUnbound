using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Kingdoms
{
    sealed class ConstructionFlourish : IDisposable
    {
        const int SparksPerBurst = 14, MaximumParticles = 140;
        static readonly Color Gold = new(1f, .72f, .28f), PaleGold = new(1f, .91f, .61f);
        readonly ParticleSystem particles;
        readonly Material material;

        public ConstructionFlourish(Transform parent, Shader shader)
        {
            var emitter = new GameObject("Construction Flourish");
            emitter.transform.SetParent(parent, false);
            particles = emitter.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = .8f;
            main.maxParticles = MaximumParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.gravityModifier = .28f;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .12f),
                    new GradientAlphaKey(.9f, .45f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(fade);

            material = new Material(shader);
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Burst(Vector3 origin, Vector2Int footprint)
        {
            if (!particles.isPlaying) particles.Play();
            float radius = Mathf.Clamp(Mathf.Min(footprint.x, footprint.y) * .14f, .35f, 1.2f);
            float angleOffset = Random.value * 2 * Mathf.PI;
            for (int i = 0; i < SparksPerBurst; i++)
            {
                float angle = angleOffset + 2 * Mathf.PI * i / SparksPerBurst;
                var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var spark = new ParticleSystem.EmitParams
                {
                    position = origin + outward * Random.Range(.15f, radius),
                    velocity = outward * Random.Range(1.1f, 2.5f) + Vector3.up * Random.Range(1.55f, 3.4f),
                    startSize = Random.Range(.25f, .43f),
                    startLifetime = Random.Range(.44f, .77f),
                    startColor = Color.Lerp(Gold, PaleGold, Random.value),
                    rotation = Random.Range(0f, 180f)
                };
                particles.Emit(spark, 1);
            }
        }

        public void Clear() => particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        public void Dispose()
        {
            if (particles) Object.Destroy(particles.gameObject);
            Object.Destroy(material);
        }
    }
}
