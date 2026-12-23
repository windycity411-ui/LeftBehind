using System.Collections.Generic;
using UnityEngine;
using LeftBehind.Simulation;

namespace LeftBehind.Runtime
{
    // Puts a survivor model in the scene for every living NPC and keeps its look in sync with
    // GameSession.NpcAppearances (re-applies when the service version changes, e.g. after load or the HUD button).
    public sealed class NpcVisualSpawner : MonoBehaviour
    {
        public GameSession session;
        public SurvivorModelSet models;
        [Tooltip("Optional stand points. Without them NPCs line up next to this object.")]
        public Transform[] standPoints;
        public float spacing = 1.2f;

        private readonly Dictionary<string, CharacterAppearanceView> _views = new Dictionary<string, CharacterAppearanceView>();
        private int _appliedVersion = -1;
        private int _knownNpcCount = -1;

        public IReadOnlyDictionary<string, CharacterAppearanceView> Views => _views;

        private void Start()
        {
            if (session == null) session = FindFirstObjectByType<GameSession>();
            Sync();
        }

        private void Update()
        {
            if (session == null || session.NpcAppearances == null) return;
            if (session.NpcAppearances.Version != _appliedVersion || session.Npcs.Capture().Length != _knownNpcCount)
                Sync();
        }

        public void Sync()
        {
            if (session == null || models == null) return;
            session.EnsureInitialized();
            var npcs = session.Npcs.Capture();
            var alive = new HashSet<string>();
            int slot = 0;
            for (int i = 0; i < npcs.Length; ++i)
            {
                var npc = npcs[i];
                if (!npc.alive) continue;
                alive.Add(npc.npcId);
                var look = session.NpcAppearances.Get(npc.npcId, npc.role);
                if (_views.TryGetValue(npc.npcId, out var view) && view != null &&
                    AppearanceCatalog.ResolveBody(view.Current.bodyId) == AppearanceCatalog.ResolveBody(look.presetId))
                {
                    view.Apply(look);
                }
                else
                {
                    if (view != null) Destroy(view.gameObject);
                    GetStand(slot, out var pos, out var rot);
                    _views[npc.npcId] = models.Spawn(look, transform, pos, rot, "NPC_" + npc.npcId);
                }
                slot++;
            }
            var stale = new List<string>();
            foreach (var kv in _views)
                if (!alive.Contains(kv.Key)) stale.Add(kv.Key);
            foreach (var id in stale)
            {
                if (_views[id] != null) Destroy(_views[id].gameObject);
                _views.Remove(id);
            }
            _appliedVersion = session.NpcAppearances.Version;
            _knownNpcCount = npcs.Length;
        }

        private void GetStand(int slot, out Vector3 localPos, out Quaternion localRot)
        {
            if (standPoints != null && slot < standPoints.Length && standPoints[slot] != null)
            {
                localPos = transform.InverseTransformPoint(standPoints[slot].position);
                localRot = Quaternion.Inverse(transform.rotation) * standPoints[slot].rotation;
                return;
            }
            localPos = new Vector3(slot * spacing, 0f, 0f);
            localRot = Quaternion.identity;
        }
    }
}
