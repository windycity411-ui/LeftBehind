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
        [Tooltip("Use the dedicated protagonist model from the model set when it has one (outfit/colour buttons then do nothing for the player).")]
        public bool useProtagonistModel = true;

        private GameObject _protagonist;
        public bool UsingProtagonist => _protagonist != null;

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
            if (_protagonist != null) return;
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
                (_view == null || adapter.characterAnimator.gameObject != _view.gameObject) &&
                (_protagonist == null || !adapter.characterAnimator.transform.IsChildOf(_protagonist.transform)))
            {
                if (!replaceExistingModel) return;
                Destroy(adapter.characterAnimator.gameObject);
                adapter.characterAnimator = null;
            }
            if (_view != null) Destroy(_view.gameObject);
            if (_protagonist != null) Destroy(_protagonist);
            _view = null; _protagonist = null;

            if (useProtagonistModel && models.protagonistModel != null)
            {
                var anim = models.SpawnProtagonist(transform);
                if (anim != null)
                {
                    var root = anim.transform;
                    while (root.parent != null && root.parent != transform) root = root.parent;
                    _protagonist = root.gameObject;
                    foreach (var c in _protagonist.GetComponentsInChildren<Collider>()) Destroy(c);
                    if (adapter != null) { adapter.characterAnimator = anim; adapter.animTopSpeed = models.locomotionTopSpeed; adapter.EnsureVisualFallback(); }
                    _appliedVersion = session.Appearance.Version;
                    return;
                }
            }

            _view = models.Spawn(session.Appearance.Current, transform, Vector3.zero, Quaternion.identity, "CharacterModel");
            if (_view == null) return;
            foreach (var c in _view.GetComponentsInChildren<Collider>()) Destroy(c);
            if (adapter != null)
            {
                adapter.characterAnimator = _view.GetComponentInChildren<Animator>();
                adapter.animTopSpeed = models.locomotionTopSpeed;
                adapter.EnsureVisualFallback();
            }
            _appliedVersion = session.Appearance.Version;
        }
    }
}
