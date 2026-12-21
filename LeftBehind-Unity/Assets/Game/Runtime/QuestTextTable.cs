using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LeftBehind.Runtime
{
    [Serializable]
    public sealed class QuestTextEntry
    {
        public string id;
        public string speaker;
        public string text;
    }

    [Serializable]
    internal sealed class QuestTextFileData
    {
        public QuestTextEntry[] entries;
    }

    /// <summary>
    /// Assets/Game/Data/Quests/quest_text_ko.json 로더 및 조회 테이블.
    /// 외부 JSON 패키지 없이 Unity 기본 JsonUtility만으로 동작한다.
    /// </summary>
    public sealed class QuestTextTable : MonoBehaviour
    {
        public static QuestTextTable Instance { get; private set; }

        [Header("Data Source")]
        [Tooltip("인스펙터에서 quest_text_ko.json TextAsset을 직접 연결하면 빌드에서도 안전하게 로드된다.")]
        public TextAsset jsonAsset;

        [Tooltip("TextAsset이 비어 있을 때 Application.dataPath 기준으로 탐색할 상대 경로.")]
        public string relativeFilePath = "Game/Data/Quests/quest_text_ko.json";

        private readonly Dictionary<string, QuestTextEntry> _entries = new Dictionary<string, QuestTextEntry>(StringComparer.Ordinal);
        private bool _isLoaded;
        private bool _loadAttempted;

        public bool IsLoaded => _isLoaded;
        public int Count => _entries.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[QuestTextTable] 중복 인스턴스가 감지되어 현재 오브젝트를 비활성화합니다.", this);
                enabled = false;
                return;
            }

            Instance = this;
            EnsureLoaded();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void EnsureLoaded()
        {
            // 로드 실패 시 조회할 때마다 파일 읽기·경고가 반복되지 않도록 한 번만 시도한다. 재시도는 Reload() 직접 호출.
            if (_isLoaded || _loadAttempted)
            {
                return;
            }

            Reload();
        }

        public void Reload()
        {
            _entries.Clear();
            _isLoaded = false;
            _loadAttempted = true;

            string rawJson = null;

            if (jsonAsset != null && !string.IsNullOrWhiteSpace(jsonAsset.text))
            {
                rawJson = jsonAsset.text;
            }
            else if (!string.IsNullOrWhiteSpace(relativeFilePath))
            {
                string fullPath = Path.Combine(Application.dataPath, relativeFilePath);
                if (File.Exists(fullPath))
                {
                    rawJson = File.ReadAllText(fullPath);
                }
            }

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                Debug.LogWarning($"[QuestTextTable] 텍스트 파일을 찾을 수 없습니다: {relativeFilePath}", this);
                return;
            }

            LoadFromJson(rawJson);
        }

        public bool LoadFromJson(string rawJson)
        {
            _entries.Clear();
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                _isLoaded = false;
                return false;
            }

            try
            {
                QuestTextFileData parsed = JsonUtility.FromJson<QuestTextFileData>(rawJson);
                if (parsed?.entries != null)
                {
                    for (int i = 0; i < parsed.entries.Length; i++)
                    {
                        QuestTextEntry entry = parsed.entries[i];
                        if (entry == null || string.IsNullOrEmpty(entry.id))
                        {
                            continue;
                        }

                        _entries[entry.id] = entry;
                    }
                }

                _isLoaded = true;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[QuestTextTable] JSON 파싱 실패: {ex.Message}", this);
                _isLoaded = false;
                return false;
            }
        }

        public bool TryGetEntry(string textId, out QuestTextEntry entry)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(textId))
            {
                entry = null;
                return false;
            }

            return _entries.TryGetValue(textId, out entry);
        }

        public string GetText(string textId)
        {
            if (TryGetEntry(textId, out QuestTextEntry entry) && entry != null)
            {
                return entry.text ?? string.Empty;
            }

            return string.IsNullOrEmpty(textId) ? string.Empty : $"[{textId}]";
        }
    }
}