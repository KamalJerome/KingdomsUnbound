using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kingdoms
{
    internal sealed class SelectionOutline : IDisposable
    {
        readonly Material[] passes = new Material[17];
        GameObject highlight;
        LODGroup selectedLod;

        public SelectionOutline(Material style)
        {
            passes[0] = new Material(style) { renderQueue = 2940 };
            passes[0].SetInt("_StencilCompare", (int)CompareFunction.Always);
            passes[0].SetInt("_WriteColor", 0);

            Color tint = style.GetColor("_Color");
            for (int ring = 0; ring < 2; ring++)
            {
                float distance = ring == 0 ? 1.5f : 3.1f;
                var color = new Color(tint.r, tint.g, tint.b, tint.a * (ring == 0 ? 1f : .32f));
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    var offset = new Vector4(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance);
                    var pass = new Material(style) { renderQueue = 2941 + ring };
                    pass.SetInt("_StencilCompare", (int)CompareFunction.NotEqual);
                    pass.SetInt("_WriteColor", (int)ColorWriteMask.All);
                    pass.SetVector("_PixelOffset", offset);
                    pass.SetColor("_Color", color);
                    passes[1 + ring * 8 + i] = pass;
                }
            }
        }

        public void Show(GameObject model)
        {
            Clear();
            if (!model) return;
            selectedLod = model.GetComponent<LODGroup>();
            var renderers = selectedLod ? selectedLod.GetLODs()[0].renderers : model.GetComponentsInChildren<Renderer>();
            if (selectedLod) selectedLod.ForceLOD(0);

            highlight = new GameObject("Selection Silhouette");
            highlight.transform.SetParent(model.transform, false);
            foreach (var source in renderers)
            {
                if (!source || !source.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                var anchor = new GameObject(source.name);
                // Imported meshes may carry an FBX axis conversion or a nonunit scale.
                anchor.transform.SetParent(source.transform, false);
                anchor.transform.SetParent(highlight.transform, true);
                foreach (var pass in passes)
                {
                    var proxy = new GameObject("Silhouette Pass", typeof(MeshFilter), typeof(MeshRenderer));
                    proxy.transform.SetParent(anchor.transform, false);
                    proxy.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var renderer = proxy.GetComponent<MeshRenderer>();
                    var materials = new Material[filter.sharedMesh.subMeshCount];
                    Array.Fill(materials, pass);
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }
        }

        void Clear()
        {
            if (selectedLod && selectedLod.enabled && selectedLod.gameObject.activeInHierarchy) selectedLod.ForceLOD(-1);
            if (highlight)
            {
                highlight.SetActive(false);
                UnityEngine.Object.Destroy(highlight);
            }
            highlight = null;
            selectedLod = null;
        }

        public void Dispose()
        {
            Clear();
            foreach (var pass in passes) UnityEngine.Object.Destroy(pass);
        }
    }
}
