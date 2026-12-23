using UnityEngine;
using LeftBehind.Simulation;

namespace LeftBehind.Runtime
{
    // Gives the player the modular survivor model and keeps it in sync with GameSession.Appearance (saved in
    // SaveGameV2.appearance). PlayerAdapter keeps driving movement and the "Speed" animator parameter.
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerAppearanceBinder : MonoBehaviour
    {
        public GameSession session;
        public SurvivorModelSet models;
        public PlayerAdapter adapter;
        [Tooltip("Replace a model that is already attached (e.g. the Starter Assets armature).")]
        public bool replaceExistingModel = true;

        private CharacterAppearanceView _view;
        private int _appliedVersion = -1;

        public CharacterAppearanceView View => _view;

        private void Awake()
        {
            if (adapter == null) adapter = GetComponent<PlayerAdapter>();
            if (session == null && adapter != null) session = adapter.session;
            if (session == null) session = FindFirstObjectByType<GameSession>();
            Rebuild();
        }

        private void Update()
        {
            if (session == null || session.Appearance == null) return;
            if (session.Appearance.Version == _appliedVersion) return;
            var look = session.Appearance.Current;
            if (_view == null || AppearanceCatalog.ResolveBody(look.presetId) != _view.Current.bodyId)
                Rebuild();
            else
            {
                _view.Apply(look);
                _appliedVersion = session.Appearance.Version;
            }
        }

        public void Rebuild()
        {
            if (session == null || models == null) return;
            session.EnsureInitialized();
            if (adapter != null && adapter.characterAnimator != null &&
                (_view == null || adapter.characterAnimator.gameObject != _view.gameObject))
            {
                if (!replaceExistingModel) return;
                Destroy(adapter.characterAnimator.gameObject);
                adapter.characterAnimator = null;
            }
            if (_view != null) Destroy(_view.gameObject);

            _view = models.Spawn(session.Appearance.Current, transform, Vector3.zero, Quaternion.identity, "CharacterModel");
            if (_view == null) return;
            foreach (var c in _view.GetComponentsInChildren<Collider>()) Destroy(c);
            if (adapter != null)
            {
                adapter.characterAnimator = _view.GetComponentInChildren<Animator>();
                adapter.EnsureVisualFallback();
            }
            _appliedVersion = session.Appearance.Version;
        }
    }
}
