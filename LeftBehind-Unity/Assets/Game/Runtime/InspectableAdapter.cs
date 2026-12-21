using UnityEngine;

namespace LeftBehind.Runtime
{
    /// <summary>
    /// E 키로 InspectView 클로즈업에 진입할 수 있는 범용 조사 오브제 어댑터.
    /// 기존 InteractableAdapterBase / TryInteractNearest 경로를 그대로 사용한다.
    /// 오브제별 차이는 인스펙터 설정값(카메라 위치, 핫스팟 목록, 텍스트 ID)으로만 구분한다.
    /// </summary>
    public class InspectableAdapter : InteractableAdapterBase
    {
        [Header("Inspect Metadata")]
        public string displayName = "오브제";
        public string promptVerb = "조사하기";
        [Tooltip("진입 직후 NarrationBar에 출력할 텍스트 ID (선택).")]
        public string enterTextId;

        [Header("Camera & Hotspots")]
        [Tooltip("오브제 자식으로 배치한 클로즈업 카메라 위치/방향 Transform.")]
        public Transform inspectCameraPoint;
        [Tooltip("비워두면 Awake에서 자식 InspectHotspot을 자동으로 수집한다.")]
        public InspectHotspot[] hotspots;

        [Header("State")]
        public bool allowInteract = true;

        public override string InteractionPrompt => $"E {displayName} {promptVerb}";

        protected virtual void Awake()
        {
            if (hotspots == null || hotspots.Length == 0)
            {
                hotspots = GetComponentsInChildren<InspectHotspot>(includeInactive: true);
            }
        }

        public override bool CanInteract(string actorId)
        {
            if (!allowInteract || !base.CanInteract(actorId))
            {
                return false;
            }

            if (inspectCameraPoint == null)
            {
                return false;
            }

            // 이미 클로즈업 중이면 재진입 차단
            if (InspectView.Instance != null && InspectView.Instance.IsInspecting)
            {
                return false;
            }

            return true;
        }

        public override bool TryInteract(string actorId)
        {
            if (!CanInteract(actorId))
            {
                return false;
            }

            if (InspectView.Instance == null)
            {
                Debug.LogWarning("[InspectableAdapter] 씬에 InspectView 인스턴스가 없습니다.", this);
                return false;
            }

            return InspectView.Instance.EnterInspect(this);
        }
    }
}