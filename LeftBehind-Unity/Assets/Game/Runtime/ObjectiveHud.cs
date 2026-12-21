using UnityEngine;

namespace LeftBehind.Runtime
{
    /// <summary>
    /// 화면 왼쪽 위 현재 목표 1줄 표시 + 미니맵/전체지도 목표 마커 데이터 제공.
    /// 목표 변경 시 0.3초 페이드 및 짧은 효과음 재생. 퀘스트 로그 창은 만들지 않는다.
    /// </summary>
    public sealed class ObjectiveHud : MonoBehaviour
    {
        public static ObjectiveHud Instance { get; private set; }

        [Header("References")]
        public QuestTextTable textTable;
        public AudioSource sfxSource;
        public AudioClip objectiveChangeClip;

        [Header("Layout (BasicHudOverlay 좌상단 박스·L 버튼 아래)")]
        public Vector2 hudOffset = new Vector2(12f, 182f);
        public float hudWidth = 360f;
        public float hudHeight = 32f;
        public int fontSize = 14;

        [Header("Fade")]
        [Min(0.05f)] public float fadeDuration = 0.3f;

        [Header("Floor Estimation (202동 기준)")]
        public float firstFloorBaseY = 0f;
        public float floorHeightMeters = 3.2f;

        public string CurrentText { get; private set; }
        public bool HasMarker { get; private set; }
        public Vector3 MarkerWorldPosition { get; private set; }
        public int MarkerFloor { get; private set; }

        private float _fadeTimer = 1f;
        private float _currentAlpha = 1f;

        private Texture2D _bgTex;
        private GUIStyle _labelStyle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[ObjectiveHud] 중복 인스턴스가 감지되어 현재 오브젝트를 비활성화합니다.", this);
                enabled = false;
                return;
            }

            Instance = this;
            if (textTable == null)
            {
                textTable = FindFirstObjectByType<QuestTextTable>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (_bgTex != null)
            {
                Destroy(_bgTex);
                _bgTex = null;
            }
        }

        /// <summary>
        /// QuestTextTable의 ID로 목표를 설정한다.
        /// markerFloor: 0이면 층 표시 생략(실외 등), 1 이상이면 플레이어 층과 다를 때 "↑3층" 형태로 표시.
        /// </summary>
        public void SetObjectiveById(string textId, Vector3? markerWorldPos = null, int markerFloor = 0, bool playFeedback = true)
        {
            if (textTable == null)
            {
                textTable = FindFirstObjectByType<QuestTextTable>();
            }

            string resolved = textTable != null ? textTable.GetText(textId) : $"[{textId}]";
            SetObjectiveText(resolved, markerWorldPos, markerFloor, playFeedback);
        }

        /// <summary>
        /// 목표 문구와 미니맵 마커 위치를 갱신한다.
        /// </summary>
        public void SetObjectiveText(string text, Vector3? markerWorldPos = null, int markerFloor = 0, bool playFeedback = true)
        {
            bool changed = !string.Equals(CurrentText, text);
            CurrentText = text ?? string.Empty;

            if (markerWorldPos.HasValue)
            {
                HasMarker = true;
                MarkerWorldPosition = markerWorldPos.Value;
                MarkerFloor = Mathf.Max(0, markerFloor);
            }
            else
            {
                HasMarker = false;
                MarkerWorldPosition = Vector3.zero;
                MarkerFloor = 0;
            }

            if (playFeedback && changed && !string.IsNullOrEmpty(CurrentText))
            {
                _fadeTimer = 0f;
                _currentAlpha = 0f;

                if (sfxSource != null && objectiveChangeClip != null)
                {
                    sfxSource.PlayOneShot(objectiveChangeClip);
                }
            }
            else
            {
                _fadeTimer = fadeDuration;
                _currentAlpha = 1f;
            }
        }

        /// <summary>
        /// 세이브 불러오기 등에서 페이드·효과음 없이 목표를 즉시 복원한다.
        /// </summary>
        public void ForceSetObjectiveSilent(string textId, Vector3? markerWorldPos = null, int markerFloor = 0)
        {
            SetObjectiveById(textId, markerWorldPos, markerFloor, playFeedback: false);
        }

        public void ClearObjective()
        {
            CurrentText = string.Empty;
            HasMarker = false;
            MarkerWorldPosition = Vector3.zero;
            MarkerFloor = 0;
        }

        /// <summary>
        /// 플레이어의 월드 Y 좌표로 현재 층(1층~)을 추정한다.
        /// </summary>
        public int EstimateFloorFromY(float playerWorldY)
        {
            if (floorHeightMeters <= 0.1f)
            {
                return 1;
            }

            int floor = Mathf.FloorToInt((playerWorldY - firstFloorBaseY) / floorHeightMeters) + 1;
            return Mathf.Max(1, floor);
        }

        /// <summary>
        /// BasicHudOverlay.DrawMinimap에서 마커 옆에 표시할 라벨을 반환한다.
        /// 같은 층이거나 실외(MarkerFloor == 0)면 "★", 다른 층이면 "★ ↑3층" / "★ ↓2층".
        /// </summary>
        public string GetMinimapMarkerLabel(float playerWorldY)
        {
            if (!HasMarker)
            {
                return string.Empty;
            }

            if (MarkerFloor <= 0)
            {
                return "★";
            }

            int playerFloor = EstimateFloorFromY(playerWorldY);
            if (playerFloor == MarkerFloor)
            {
                return "★";
            }

            string arrow = MarkerFloor > playerFloor ? "↑" : "↓";
            return $"★ {arrow}{MarkerFloor}층";
        }

        private void Update()
        {
            if (string.IsNullOrEmpty(CurrentText) || _currentAlpha >= 1f)
            {
                return;
            }

            _fadeTimer += Time.unscaledDeltaTime;
            _currentAlpha = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.05f, fadeDuration));
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(CurrentText))
            {
                return;
            }

            EnsureStyles();

            Rect boxRect = new Rect(hudOffset.x, hudOffset.y, hudWidth, hudHeight);

            Color prevColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f * _currentAlpha);
            GUI.DrawTexture(boxRect, _bgTex);
            GUI.color = prevColor;

            Color textCol = new Color(1f, 0.96f, 0.82f, _currentAlpha);
            _labelStyle.normal.textColor = textCol;

            Rect labelRect = new Rect(boxRect.x + 12f, boxRect.y, boxRect.width - 24f, boxRect.height);
            GUI.Label(labelRect, $"목표: {CurrentText}", _labelStyle);
        }

        private void EnsureStyles()
        {
            if (_bgTex == null)
            {
                _bgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _bgTex.SetPixel(0, 0, Color.white);
                _bgTex.Apply();
            }

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Bold,
                    fontSize = fontSize,
                    wordWrap = false
                };
            }
        }
    }
}