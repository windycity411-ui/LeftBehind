using System;
using System.Collections.Generic;
using UnityEngine;

namespace LeftBehind.Runtime
{
    /// <summary>
    /// 화면 하단 중앙 반투명 검은 띠 위 흰 글씨(최대 2줄) 텍스트 바.
    /// 초당 약 30자 타이핑 연출, 클릭 시 전체 표시 → 다시 클릭 시 다음 줄 진행.
    /// 클로즈업 중이 아닐 때도 혼잣말·알림 표시용으로 재사용한다.
    /// </summary>
    public sealed class NarrationBar : MonoBehaviour
    {
        public static NarrationBar Instance { get; private set; }

        [Header("References")]
        public QuestTextTable textTable;

        [Header("Typewriter")]
        [Min(1f)] public float charsPerSecond = 30f;

        [Header("Layout")]
        public float barWidthRatio = 0.68f;
        public float minBarWidth = 420f;
        public float maxBarWidth = 860f;
        public float barHeight = 84f;
        public float bottomMargin = 28f;
        public int fontSize = 18;
        public int speakerFontSize = 14;

        public bool IsShowing => _isShowing;

        /// <summary>
        /// 이번 프레임에 텍스트 바가 클릭/키 입력을 사용했는지 여부.
        /// 마지막 줄을 닫는 클릭은 같은 프레임에 IsShowing이 false가 되므로,
        /// InspectView 등은 IsShowing과 함께 이 값도 확인해 뒤쪽 핫스팟 동시 클릭을 막는다.
        /// </summary>
        public bool ConsumedInputThisFrame => _lastInputFrame == Time.frameCount;

        private struct LineItem
        {
            public string Speaker;
            public string Text;
            public float AutoHideSeconds;
        }

        private readonly Queue<LineItem> _queue = new Queue<LineItem>();
        private bool _isShowing;
        private LineItem _currentLine;
        private float _revealedChars;
        private bool _lineFullyRevealed;
        private float _autoHideTimer;
        private Action _onSequenceComplete;
        private int _lastInputFrame = -1;

        private struct PendingSequence
        {
            public List<LineItem> Lines;
            public Action OnComplete;
        }

        // 표시 중에 새 시퀀스가 요청되면 덮어쓰지 않고 뒤에 대기시킨다.
        // (덮어쓰면 앞 시퀀스의 완료 콜백 — 예: 대화 종료 → ExitInspect — 이 사라져 대화 모드에 갇힐 수 있음)
        private readonly Queue<PendingSequence> _pendingSequences = new Queue<PendingSequence>();

        private Texture2D _bgTex;
        private GUIStyle _textStyle;
        private GUIStyle _speakerStyle;
        private GUIStyle _hintStyle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[NarrationBar] 중복 인스턴스가 감지되어 현재 오브젝트를 비활성화합니다.", this);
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
        /// QuestTextTable의 단일 ID를 표시한다.
        /// </summary>
        public void ShowById(string textId, Action onComplete = null, float autoHideSeconds = 0f)
        {
            if (string.IsNullOrEmpty(textId))
            {
                onComplete?.Invoke();
                return;
            }

            ShowSequenceByIds(new[] { textId }, onComplete, autoHideSeconds);
        }

        /// <summary>
        /// QuestTextTable의 여러 ID를 순서대로 표시한다.
        /// </summary>
        public void ShowSequenceByIds(IReadOnlyList<string> textIds, Action onComplete = null, float autoHideSeconds = 0f)
        {
            if (textIds == null || textIds.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            if (textTable == null)
            {
                textTable = FindFirstObjectByType<QuestTextTable>();
            }

            var lines = new List<LineItem>();
            for (int i = 0; i < textIds.Count; i++)
            {
                string id = textIds[i];
                if (string.IsNullOrEmpty(id)) continue;

                string speaker = string.Empty;
                string body;
                if (textTable != null && textTable.TryGetEntry(id, out QuestTextEntry entry) && entry != null)
                {
                    speaker = entry.speaker ?? string.Empty;
                    body = entry.text ?? string.Empty;
                }
                else
                {
                    body = $"[{id}]";
                }

                lines.Add(new LineItem
                {
                    Speaker = speaker,
                    Text = TrimToTwoLines(body),
                    AutoHideSeconds = autoHideSeconds
                });
            }

            if (lines.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            if (_isShowing)
            {
                _pendingSequences.Enqueue(new PendingSequence { Lines = lines, OnComplete = onComplete });
                return;
            }

            StartSequence(lines, onComplete);
        }

        private void StartSequence(List<LineItem> lines, Action onComplete)
        {
            _queue.Clear();
            for (int i = 0; i < lines.Count; i++)
            {
                _queue.Enqueue(lines[i]);
            }

            _onSequenceComplete = onComplete;
            AdvanceToNextLine();
        }

        /// <summary>
        /// 대화 모드(InspectView.EnterDialogue)용 편의 메서드.
        /// 모든 대사가 끝나면 InspectView.ExitInspect()를 자동 호출하고 완료 콜백을 실행한다.
        /// </summary>
        public void ShowDialogueAndExitInspect(IReadOnlyList<string> textIds, Action onComplete = null)
        {
            ShowSequenceByIds(textIds, () =>
            {
                if (InspectView.Instance != null && InspectView.Instance.IsInspecting)
                {
                    InspectView.Instance.ExitInspect();
                }

                onComplete?.Invoke();
            });
        }

        /// <summary>
        /// 세이브 불러오기 등에서 콜백 부작용 없이 즉시 닫는다.
        /// </summary>
        public void ForceClear()
        {
            _queue.Clear();
            _pendingSequences.Clear();
            _isShowing = false;
            _lineFullyRevealed = false;
            _revealedChars = 0f;
            _autoHideTimer = 0f;
            _onSequenceComplete = null;
        }

        private void Update()
        {
            if (!_isShowing)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;

            if (!_lineFullyRevealed)
            {
                _revealedChars += charsPerSecond * dt;
                if (_revealedChars >= _currentLine.Text.Length)
                {
                    _revealedChars = _currentLine.Text.Length;
                    _lineFullyRevealed = true;
                }
            }
            else if (_currentLine.AutoHideSeconds > 0f)
            {
                _autoHideTimer += dt;
                if (_autoHideTimer >= _currentLine.AutoHideSeconds)
                {
                    AdvanceToNextLine();
                    return;
                }
            }

            // 좌클릭 또는 Enter로 즉시 표시 / 다음 줄 진행.
            // Space는 클로즈업 밖에서 점프(PlayerAdapter)와 겹치므로 사용하지 않는다.
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                _lastInputFrame = Time.frameCount;
                HandleAdvanceInput();
            }
        }

        public void HandleAdvanceInput()
        {
            if (!_isShowing)
            {
                return;
            }

            if (!_lineFullyRevealed)
            {
                _revealedChars = _currentLine.Text.Length;
                _lineFullyRevealed = true;
                return;
            }

            AdvanceToNextLine();
        }

        private void AdvanceToNextLine()
        {
            if (_queue.Count > 0)
            {
                _currentLine = _queue.Dequeue();
                _revealedChars = 0f;
                _lineFullyRevealed = string.IsNullOrEmpty(_currentLine.Text);
                _autoHideTimer = 0f;
                _isShowing = true;
                return;
            }

            _isShowing = false;
            _lineFullyRevealed = false;
            Action callback = _onSequenceComplete;
            _onSequenceComplete = null;
            callback?.Invoke();

            // 콜백에서 새 시퀀스를 바로 시작하지 않았다면 대기 중인 시퀀스를 이어서 표시한다.
            if (!_isShowing && _pendingSequences.Count > 0)
            {
                PendingSequence next = _pendingSequences.Dequeue();
                StartSequence(next.Lines, next.OnComplete);
            }
        }

        private void OnGUI()
        {
            if (!_isShowing)
            {
                return;
            }

            EnsureStyles();

            float width = Mathf.Clamp(Screen.width * barWidthRatio, minBarWidth, maxBarWidth);
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - barHeight - bottomMargin;
            Rect boxRect = new Rect(x, y, width, barHeight);

            Color prevColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(boxRect, _bgTex);
            GUI.color = prevColor;

            int visibleCount = Mathf.Clamp(Mathf.FloorToInt(_revealedChars), 0, _currentLine.Text.Length);
            string shownText = _currentLine.Text.Substring(0, visibleCount);

            float textTop = y + 12f;
            float textHeight = barHeight - 24f;

            if (!string.IsNullOrEmpty(_currentLine.Speaker))
            {
                Rect speakerRect = new Rect(x + 20f, y + 8f, width - 40f, 20f);
                GUI.Label(speakerRect, _currentLine.Speaker, _speakerStyle);
                textTop = y + 28f;
                textHeight = barHeight - 36f;
            }

            Rect textRect = new Rect(x + 20f, textTop, width - 40f, textHeight);
            GUI.Label(textRect, shownText, _textStyle);

            if (_lineFullyRevealed && _currentLine.AutoHideSeconds <= 0f)
            {
                Rect nextHintRect = new Rect(x + width - 34f, y + barHeight - 22f, 24f, 18f);
                GUI.Label(nextHintRect, "▼", _hintStyle);
            }
        }

        private void EnsureStyles()
        {
            if (_bgTex == null)
            {
                _bgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _bgTex.SetPixel(0, 0, Color.white);
                _bgTex.Apply();
            }

            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    fontSize = fontSize
                };
                _textStyle.normal.textColor = Color.white;
            }

            if (_speakerStyle == null)
            {
                _speakerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = speakerFontSize
                };
                _speakerStyle.normal.textColor = new Color(1f, 0.9f, 0.6f, 1f);
            }

            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontSize = 12
                };
                _hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            }
        }

        private static string TrimToTwoLines(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string normalized = text.Replace("\r\n", "\n");
            string[] lines = normalized.Split('\n');
            if (lines.Length <= 2)
            {
                return normalized;
            }

            return lines[0] + "\n" + lines[1];
        }
    }
}