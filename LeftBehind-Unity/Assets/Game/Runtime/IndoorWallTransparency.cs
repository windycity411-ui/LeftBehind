using System.Collections.Generic;
using UnityEngine;

namespace LeftBehind.Runtime
{
    // Fades walls/roof obstructing the line of sight between the camera and player
    // so the room interior stays clearly visible while orbiting the camera indoors.
    public sealed class IndoorWallTransparency : MonoBehaviour
    {
        public GameSession session;
        public Transform playerTransform;
        [Range(0.05f, 0.5f)] public float fadedAlpha = 0.16f;

        private readonly Dictionary<Renderer, Material> _originalMaterials = new Dictionary<Renderer, Material>();
        private readonly HashSet<Renderer> _currentlyFaded = new HashSet<Renderer>();
        private readonly HashSet<Renderer> _frameHits = new HashSet<Renderer>();
        private Material _fadeMaterial;

        private void Awake()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _fadeMaterial = new Material(shader) { name = "Wall_Cutaway_Fade" };
            Color col = new Color(0.84f, 0.82f, 0.77f, fadedAlpha);
            _fadeMaterial.color = col;

            // Configure URP Lit / Standard shader for true alpha transparency.
            if (_fadeMaterial.HasProperty("_Surface"))
                _fadeMaterial.SetFloat("_Surface", 1f);
            if (_fadeMaterial.HasProperty("_Blend"))
                _fadeMaterial.SetFloat("_Blend", 0f);
            if (_fadeMaterial.HasProperty("_SrcBlend"))
                _fadeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_fadeMaterial.HasProperty("_DstBlend"))
                _fadeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_fadeMaterial.HasProperty("_ZWrite"))
                _fadeMaterial.SetInt("_ZWrite", 0);
            _fadeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _fadeMaterial.DisableKeyword("_ALPHATEST_ON");
            _fadeMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null || playerTransform == null)
                return;

            _frameHits.Clear();

            Vector3 camPos = cam.transform.position;
            Vector3 target = playerTransform.position + Vector3.up * 1.2f;
            Vector3 dir = target - camPos;
            float dist = dir.magnitude;

            if (dist > 0.1f)
            {
                RaycastHit[] hits = Physics.RaycastAll(camPos, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits.Length; ++i)
                {
                    var col = hits[i].collider;
                    if (col == null)
                        continue;
                    if (col.transform == playerTransform || col.transform.IsChildOf(playerTransform))
                        continue;

                    string name = col.gameObject.name;
                    if (IsCutawayTarget(name))
                    {
                        var r = col.GetComponent<Renderer>();
                        if (r != null)
                            _frameHits.Add(r);
                    }
                }
            }

            // Restore renderers that are no longer obstructing the camera.
            var toRestore = new List<Renderer>();
            foreach (var r in _currentlyFaded)
            {
                if (r == null || !_frameHits.Contains(r))
                    toRestore.Add(r);
            }
            for (int i = 0; i < toRestore.Count; ++i)
            {
                var r = toRestore[i];
                if (r != null && _originalMaterials.TryGetValue(r, out var orig))
                    r.sharedMaterial = orig;
                _currentlyFaded.Remove(r);
            }

            // Fade newly obstructing walls/roofs.
            foreach (var r in _frameHits)
            {
                if (r == null || _currentlyFaded.Contains(r))
                    continue;
                if (!_originalMaterials.ContainsKey(r))
                    _originalMaterials[r] = r.sharedMaterial;
                r.sharedMaterial = _fadeMaterial;
                _currentlyFaded.Add(r);
            }
        }

        // 컴포넌트가 꺼질 때(예: InspectView 클로즈업 진입) 투명 처리된 벽·지붕을 즉시 원래 재질로 되돌린다.
        // 다시 켜지면 다음 LateUpdate에서 시야를 가리는 벽만 새로 투명 처리된다.
        private void OnDisable()
        {
            RestoreAllFaded();
        }

        public void RestoreAllFaded()
        {
            foreach (var r in _currentlyFaded)
            {
                if (r != null && _originalMaterials.TryGetValue(r, out var orig))
                    r.sharedMaterial = orig;
            }
            _currentlyFaded.Clear();
            _frameHits.Clear();
        }

        private static bool IsCutawayTarget(string objName)
        {
            return objName.StartsWith("Wall_")
                || objName.StartsWith("Parapet_")
                || objName == "Roof";
        }
    }
}
