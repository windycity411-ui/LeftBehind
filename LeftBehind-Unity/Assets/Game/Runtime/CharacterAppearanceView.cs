using System.Collections.Generic;
using UnityEngine;
using LeftBehind.Simulation;

namespace LeftBehind.Runtime
{
    // Sits on an instantiated LB_Survivor_<Body> model. All parts share one skeleton, so changing the look is just
    // switching part renderers on/off and tinting them; no meshes are rebuilt and no materials are duplicated
    // (colours go through MaterialPropertyBlocks so every survivor keeps sharing the same few materials).
    public sealed class CharacterAppearanceView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly Dictionary<string, Renderer> _parts = new Dictionary<string, Renderer>();
        private MaterialPropertyBlock _block;

        // Property blocks are not saved with scenes, so keep the look and re-apply it whenever the object is enabled
        // (scene load, entering Play mode, prefab instantiation).
        [SerializeField] private CharacterAppearanceState state;
        [SerializeField] private bool hasState;

        public CharacterAppearanceState State => state;

        private void OnEnable()
        {
            if (hasState) ApplyResolved(AppearanceCatalog.Resolve(state));
        }

        public ResolvedAppearance Current { get; private set; }
        public bool HasApplied { get; private set; }

        private void CacheParts()
        {
            if (_parts.Count > 0) return;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (!_parts.ContainsKey(r.gameObject.name))
                    _parts[r.gameObject.name] = r;
        }

        public void Apply(CharacterAppearanceState look)
        {
            state = look;
            hasState = true;
            ApplyResolved(AppearanceCatalog.Resolve(look));
        }

        public void ApplyResolved(ResolvedAppearance look)
        {
            CacheParts();
            var active = new HashSet<string> { look.hairPart, look.topPart, look.bottomPart, look.shoesPart };
            foreach (string part in AppearanceCatalog.AllMeshParts)
                if (_parts.TryGetValue(part, out var r))
                    r.gameObject.SetActive(active.Contains(part));

            Tint("Body", look.skinHex);
            Tint("Eyebrows", look.hairHex);
            Tint(look.hairPart, look.hairHex);
            Tint(look.topPart, look.topHex);
            Tint(look.bottomPart, look.bottomHex);
            Tint(look.shoesPart, look.shoesHex);
            Current = look;
            HasApplied = true;
        }

        public bool IsPartVisible(string part)
        {
            CacheParts();
            return _parts.TryGetValue(part, out var r) && r.gameObject.activeSelf;
        }

        private void Tint(string part, string hex)
        {
            if (part == null || !_parts.TryGetValue(part, out var r)) return;
            if (!ColorUtility.TryParseHtmlString(hex, out var c)) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            r.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, c);
            _block.SetColor(ColorId, c);
            r.SetPropertyBlock(_block);
            _block.Clear();
        }
    }
}
