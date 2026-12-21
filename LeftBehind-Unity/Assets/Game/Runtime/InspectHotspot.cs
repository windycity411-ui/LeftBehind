using System;
using UnityEngine;

namespace LeftBehind.Runtime
{
    /// <summary>
    /// InspectView 클로즈업 상태에서 클릭 가능한 개별 핫스팟.
    /// 마우스 호버 시 밝기 강조(MaterialPropertyBlock 사용으로 원본 머티리얼 오염 방지) 및 클릭 이벤트를 발생시킨다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class InspectHotspot : MonoBehaviour
    {
        [Header("Hotspot Identity")]
        public string hotspotId;
        public string displayName;
        public bool isClickable = true;

        [Header("Quest Data Binding (Optional)")]
        [Tooltip("playAnim | takeItem | consumeItem | setFlag | startDialogue")]
        public string actionType;
        public string actionTarget;
        public string textId;

        [Header("Hover Visual")]
        public Renderer[] highlightRenderers;
        public Color hoverTint = new Color(1.25f, 1.22f, 1.08f, 1f);
        public float hoverEmissionIntensity = 0.28f;
        public Texture2D hoverCursor;
        public Vector2 cursorHotspot = Vector2.zero;

        public bool IsHovered { get; private set; }

        public event Action<InspectHotspot> OnClicked;
        public event Action<InspectHotspot, bool> OnHoverChanged;

        private Collider _collider;
        private bool _inspectModeActive;
        private MaterialPropertyBlock _propBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _propBlock = new MaterialPropertyBlock();

            if (highlightRenderers == null || highlightRenderers.Length == 0)
            {
                highlightRenderers = GetComponentsInChildren<Renderer>(includeInactive: true);
            }

            // 클로즈업 밖에서는 클릭 충돌 비활성 유지
            SetInspectModeActive(false);
        }

        public void SetInspectModeActive(bool active)
        {
            _inspectModeActive = active;
            if (_collider != null)
            {
                _collider.enabled = active && isClickable;
            }

            if (!active)
            {
                SetHovered(false);
            }
        }

        public void SetClickable(bool clickable)
        {
            isClickable = clickable;
            // 이 핫스팟이 현재 클로즈업에 등록·활성화된 경우에만 충돌체를 켠다.
            // (다른 오브제 클로즈업 중이거나 복귀 전환 중에 켜지는 것 방지)
            if (_collider != null)
            {
                _collider.enabled = _inspectModeActive && isClickable;
            }

            if (!clickable && IsHovered)
            {
                SetHovered(false);
            }
        }

        public void SetHovered(bool hovered)
        {
            if (IsHovered == hovered)
            {
                return;
            }

            IsHovered = hovered;
            ApplyHighlight(hovered);

            if (hovered && hoverCursor != null)
            {
                Cursor.SetCursor(hoverCursor, cursorHotspot, CursorMode.Auto);
            }
            else if (!hovered)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            }

            OnHoverChanged?.Invoke(this, hovered);
        }

        public void TriggerClick()
        {
            if (!isClickable)
            {
                return;
            }

            OnClicked?.Invoke(this);
        }

        private void ApplyHighlight(bool highlighted)
        {
            if (highlightRenderers == null)
            {
                return;
            }

            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                Renderer r = highlightRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(_propBlock);
                if (highlighted)
                {
                    Color baseCol = r.sharedMaterial != null && r.sharedMaterial.HasProperty(BaseColorId)
                        ? r.sharedMaterial.GetColor(BaseColorId)
                        : (r.sharedMaterial != null && r.sharedMaterial.HasProperty(ColorId)
                            ? r.sharedMaterial.GetColor(ColorId)
                            : Color.white);

                    Color tinted = new Color(
                        Mathf.Clamp01(baseCol.r * hoverTint.r),
                        Mathf.Clamp01(baseCol.g * hoverTint.g),
                        Mathf.Clamp01(baseCol.b * hoverTint.b),
                        baseCol.a);

                    _propBlock.SetColor(BaseColorId, tinted);
                    _propBlock.SetColor(ColorId, tinted);
                    _propBlock.SetColor(EmissionColorId, Color.white * hoverEmissionIntensity);
                    r.SetPropertyBlock(_propBlock);
                }
                else
                {
                    _propBlock.Clear();
                    r.SetPropertyBlock(_propBlock);
                }
            }
        }
    }
}