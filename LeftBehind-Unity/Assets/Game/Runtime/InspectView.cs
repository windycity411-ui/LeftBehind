using System;
using System.Collections.Generic;
using UnityEngine;

namespace LeftBehind.Runtime
{
    /// <summary>
    /// 클로즈업 조사 화면 및 대화 모드 카메라/입력 제어 매니저.
    /// 오브제별 전용 스크립트 없이 InspectableAdapter의 설정값만으로 동작한다.
    /// </summary>
    public sealed class InspectView : MonoBehaviour
    {
        public static InspectView Instance { get; private set; }

        [Header("References")]
        public GameSession session;
        public Camera targetCamera;
        public IndoorWallTransparency indoorWallTransparency;
        public PlayerAdapter playerAdapter;

        [Header("Transition")]
        [Min(0.05f)] public float transitionDuration = 0.5f;

        [Header("Input")]
        public KeyCode exitKey = KeyCode.Escape;
        public int exitMouseButton = 1; // 우클릭
        public LayerMask hotspotLayerMask = ~0;
        [Tooltip("대화 모드에서 ESC/우클릭으로 빠져나갈 수 있는지 여부. 기본 false: 대화는 퀘스트 코드가 ExitInspect()로 끝낸다.")]
        public bool allowExitInDialogue = false;

        /// <summary>
        /// 클로즈업 또는 대화 모드가 활성(전환 포함) 상태인지 여부.
        /// PlayerAdapter / GameSession에서 이동·점프·드래그·단축키 잠금 기준으로 참조한다.
        /// </summary>
        public bool IsInspecting => _state != ViewState.Idle;

        /// <summary>전환 완료 후 핫스팟 클릭이 가능한 고정 상태인지 여부.</summary>
        public bool IsActiveReady => _state == ViewState.Active;

        /// <summary>현재 조사 중인 어댑터 (대화 모드일 때는 null 가능).</summary>
        public InspectableAdapter CurrentTarget => _currentTarget;

        /// <summary>현재 마우스가 올라간 핫스팟.</summary>
        public InspectHotspot HoveredHotspot => _hoveredHotspot;

        public event Action<InspectableAdapter> OnInspectEntered;
        public event Action<InspectableAdapter> OnInspectExited;
        public event Action<InspectHotspot> OnHotspotClicked;
        public event Action<InspectHotspot> OnHotspotHoverChanged;
        /// <summary>불러오기 등으로 ForceReset()이 클로즈업을 강제 해제했을 때 발생 (OnInspectExited 대신).</summary>
        public event Action OnInspectForceReset;

        private enum ViewState
        {
            Idle,
            Entering,
            Active,
            Exiting
        }

        private ViewState _state = ViewState.Idle;
        private InspectableAdapter _currentTarget;
        private Transform _dialogueCameraPoint;
        private bool _isDialogueMode;

        private Vector3 _originPos;
        private Quaternion _originRot;
        private Vector3 _destPos;
        private Quaternion _destRot;
        private float _transitionTimer;

        private bool _savedCursorVisible;
        private CursorLockMode _savedCursorLockMode;
        private bool _savedWallTransparencyEnabled;

        private InspectHotspot _hoveredHotspot;
        private readonly List<InspectHotspot> _registeredHotspots = new List<InspectHotspot>();
        private readonly RaycastHit[] _rayHits = new RaycastHit[32];

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[InspectView] 중복 인스턴스가 감지되어 현재 오브젝트를 비활성화합니다.", this);
                enabled = false;
                return;
            }

            Instance = this;
            ResolveReferences();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ResolveReferences()
        {
            if (session == null) session = FindFirstObjectByType<GameSession>();
            if (targetCamera == null) targetCamera = Camera.main;
            if (indoorWallTransparency == null) indoorWallTransparency = FindFirstObjectByType<IndoorWallTransparency>();
            if (playerAdapter == null) playerAdapter = FindFirstObjectByType<PlayerAdapter>();
        }

        /// <summary>
        /// InspectableAdapter에 E 입력으로 진입한다.
        /// </summary>
        public bool EnterInspect(InspectableAdapter adapter)
        {
            if (adapter == null || adapter.inspectCameraPoint == null)
            {
                Debug.LogWarning("[InspectView] inspectCameraPoint가 설정되지 않은 InspectableAdapter입니다.");
                return false;
            }

            if (_state != ViewState.Idle)
            {
                return false;
            }

            ResolveReferences();
            if (targetCamera == null)
            {
                Debug.LogWarning("[InspectView] targetCamera를 찾을 수 없습니다.");
                return false;
            }

            _currentTarget = adapter;
            _dialogueCameraPoint = null;
            _isDialogueMode = false;

            BeginEnterTransition(adapter.inspectCameraPoint, adapter.hotspots);
            OnInspectEntered?.Invoke(adapter);
            return true;
        }

        /// <summary>
        /// 민지 등 NPC 자동 대화용 클로즈업 모드(핫스팟 없음).
        /// </summary>
        public bool EnterDialogue(Transform cameraPoint)
        {
            if (cameraPoint == null || _state != ViewState.Idle)
            {
                return false;
            }

            ResolveReferences();
            if (targetCamera == null)
            {
                return false;
            }

            _currentTarget = null;
            _dialogueCameraPoint = cameraPoint;
            _isDialogueMode = true;

            BeginEnterTransition(cameraPoint, null);
            return true;
        }

        /// <summary>
        /// 클로즈업을 종료하고 원래 3인칭 카메라 위치로 0.5초 SmoothStep 복귀한다.
        /// ESC/우클릭 또는 퀘스트 자동 종료 시 호출한다.
        /// </summary>
        public void ExitInspect()
        {
            if (_state == ViewState.Idle || _state == ViewState.Exiting)
            {
                return;
            }

            ClearHover();
            SetRegisteredHotspotsActive(false);

            _destPos = targetCamera != null ? targetCamera.transform.position : _destPos;
            _destRot = targetCamera != null ? targetCamera.transform.rotation : _destRot;
            _transitionTimer = 0f;
            _state = ViewState.Exiting;
        }

        /// <summary>
        /// 저장 불러오기·씬 전환 등으로 클로즈업 상태를 즉시 해제한다.
        /// 카메라를 진입 전 위치로 바로 되돌리고 커서·벽 투명 처리·핫스팟을 복원한다. 애니메이션 없음.
        /// </summary>
        public void ForceReset()
        {
            if (_state == ViewState.Idle)
            {
                return;
            }

            ClearHover();
            SetRegisteredHotspotsActive(false);

            if (targetCamera != null)
            {
                targetCamera.transform.position = _originPos;
                targetCamera.transform.rotation = _originRot;
            }

            // 불러오기 등 강제 해제는 일반 종료(ESC/퀘스트 종료)와 구분해 OnInspectExited를 발생시키지 않는다.
            FinishExit(notify: false);
            OnInspectForceReset?.Invoke();
        }

        private Renderer[] hiddenPlayer = Array.Empty<Renderer>();

        private void BeginEnterTransition(Transform cameraPoint, InspectHotspot[] hotspots)
        {
            if (playerAdapter != null)
            {
                hiddenPlayer = Array.FindAll(playerAdapter.GetComponentsInChildren<Renderer>(), r => r.enabled);
                foreach (var r in hiddenPlayer) r.enabled = false;
            }
            _originPos = targetCamera.transform.position;
            _originRot = targetCamera.transform.rotation;
            _destPos = cameraPoint.position;
            _destRot = cameraPoint.rotation;
            _transitionTimer = 0f;

            // 커서 상태 백업 및 표시
            _savedCursorVisible = Cursor.visible;
            _savedCursorLockMode = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            // IndoorWallTransparency 끄기
            if (indoorWallTransparency != null)
            {
                _savedWallTransparencyEnabled = indoorWallTransparency.enabled;
                indoorWallTransparency.enabled = false;
            }

            // 등록된 핫스팟 활성화
            _registeredHotspots.Clear();
            if (hotspots != null)
            {
                for (int i = 0; i < hotspots.Length; i++)
                {
                    if (hotspots[i] != null)
                    {
                        _registeredHotspots.Add(hotspots[i]);
                    }
                }
            }

            SetRegisteredHotspotsActive(true);
            _state = ViewState.Entering;
        }

        private void LateUpdate()
        {
            if (_state == ViewState.Idle || targetCamera == null)
            {
                return;
            }

            if (_state == ViewState.Entering)
            {
                _transitionTimer += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(_transitionTimer / Mathf.Max(0.05f, transitionDuration));
                float t = Mathf.SmoothStep(0f, 1f, rawT);

                targetCamera.transform.position = Vector3.LerpUnclamped(_originPos, _destPos, t);
                targetCamera.transform.rotation = Quaternion.SlerpUnclamped(_originRot, _destRot, t);

                if (rawT >= 1f)
                {
                    _state = ViewState.Active;
                }
                return;
            }

            if (_state == ViewState.Active)
            {
                // 목표 지점에 고정
                targetCamera.transform.position = _destPos;
                targetCamera.transform.rotation = _destRot;

                // ESC 또는 우클릭으로 종료 (대화 모드는 퀘스트 진행 누락 방지를 위해 기본 차단)
                bool canExitByInput = !_isDialogueMode || allowExitInDialogue;
                if (canExitByInput && (Input.GetKeyDown(exitKey) || Input.GetMouseButtonDown(exitMouseButton)))
                {
                    ExitInspect();
                    return;
                }

                // 대화 모드는 핫스팟 클릭 비활성
                if (!_isDialogueMode)
                {
                    UpdateHotspotHoverAndClick();
                }
                return;
            }

            if (_state == ViewState.Exiting)
            {
                _transitionTimer += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(_transitionTimer / Mathf.Max(0.05f, transitionDuration));
                float t = Mathf.SmoothStep(0f, 1f, rawT);

                targetCamera.transform.position = Vector3.LerpUnclamped(_destPos, _originPos, t);
                targetCamera.transform.rotation = Quaternion.SlerpUnclamped(_destRot, _originRot, t);

                if (rawT >= 1f)
                {
                    FinishExit();
                }
            }
        }

        public bool DispatchHotspot(InspectHotspot spot)
        {
            if (!IsActiveReady || spot == null || !spot.isClickable || !_registeredHotspots.Contains(spot)
                || (NarrationBar.Instance != null && NarrationBar.Instance.IsShowing)) return false;
            OnHotspotClicked?.Invoke(spot);
            return true;
        }

        private void FinishExit(bool notify = true)
        {
            foreach (var r in hiddenPlayer) if (r != null) r.enabled = true;
            hiddenPlayer = Array.Empty<Renderer>();
            InspectableAdapter exitedTarget = _currentTarget;

            _currentTarget = null;
            _dialogueCameraPoint = null;
            _isDialogueMode = false;
            _registeredHotspots.Clear();
            _state = ViewState.Idle;

            // IndoorWallTransparency 복원
            if (indoorWallTransparency != null)
            {
                indoorWallTransparency.enabled = _savedWallTransparencyEnabled;
            }

            // 커서 상태 복원
            Cursor.visible = _savedCursorVisible;
            Cursor.lockState = _savedCursorLockMode;

            if (notify)
            {
                OnInspectExited?.Invoke(exitedTarget);
            }
        }

        private void UpdateHotspotHoverAndClick()
        {
            // 텍스트 바가 표시 중이거나, 이번 프레임 클릭을 텍스트 바가 사용했으면(마지막 줄 닫기 포함)
            // 뒤쪽 핫스팟이 같이 클릭되지 않도록 건너뛴다.
            if (NarrationBar.Instance != null &&
                (NarrationBar.Instance.IsShowing || NarrationBar.Instance.ConsumedInputThisFrame))
            {
                ClearHover();
                return;
            }

            Ray ray = targetCamera.ScreenPointToRay(Input.mousePosition);
            InspectHotspot hitHotspot = null;

            // 책상·패널 본체 등 핫스팟이 아닌 충돌체가 앞을 가려도 핫스팟을 찾도록,
            // 맞은 것 전체를 가까운 순서로 훑어 등록된 핫스팟 중 가장 가까운 것을 고른다.
            int hitCount = Physics.RaycastNonAlloc(ray, _rayHits, 20f, hotspotLayerMask, QueryTriggerInteraction.Collide);
            float nearest = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (hit.distance >= nearest || hit.collider == null)
                {
                    continue;
                }

                InspectHotspot candidate = hit.collider.GetComponentInParent<InspectHotspot>();
                if (candidate != null && candidate.isClickable && _registeredHotspots.Contains(candidate))
                {
                    hitHotspot = candidate;
                    nearest = hit.distance;
                }
            }

            if (hitHotspot != _hoveredHotspot)
            {
                if (_hoveredHotspot != null)
                {
                    _hoveredHotspot.SetHovered(false);
                }

                _hoveredHotspot = hitHotspot;

                if (_hoveredHotspot != null)
                {
                    _hoveredHotspot.SetHovered(true);
                }

                OnHotspotHoverChanged?.Invoke(_hoveredHotspot);
            }

            if (_hoveredHotspot != null && Input.GetMouseButtonDown(0))
            {
                InspectHotspot clicked = _hoveredHotspot;
                clicked.TriggerClick();
                DispatchHotspot(clicked);
            }
        }

        private void ClearHover()
        {
            if (_hoveredHotspot != null)
            {
                _hoveredHotspot.SetHovered(false);
                _hoveredHotspot = null;
                OnHotspotHoverChanged?.Invoke(null);
            }
        }

        private void SetRegisteredHotspotsActive(bool active)
        {
            for (int i = 0; i < _registeredHotspots.Count; i++)
            {
                if (_registeredHotspots[i] != null)
                {
                    _registeredHotspots[i].SetInspectModeActive(active);
                }
            }
        }
    }
}
