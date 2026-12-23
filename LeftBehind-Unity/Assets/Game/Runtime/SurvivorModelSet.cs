using UnityEngine;
using LeftBehind.Simulation;

namespace LeftBehind.Runtime
{
    // Asset that points at the two survivor models and the shared animator. Created by
    // LeftBehind > Characters > Setup Survivor Assets (Assets/Art/Characters/LB_SurvivorModelSet.asset).
    [CreateAssetMenu(menuName = "LeftBehind/Survivor Model Set", fileName = "LB_SurvivorModelSet")]
    public sealed class SurvivorModelSet : ScriptableObject
    {
        public GameObject femaleModel;
        public GameObject maleModel;
        public RuntimeAnimatorController animator;
        [Tooltip("Ground speed of the fastest locomotion clip (humanoid units). Written by LeftBehind/Characters/Update Locomotion.")]
        public float locomotionTopSpeed;
        [Tooltip("Dedicated protagonist model (1-B heroine). When set, the player uses it instead of a modular survivor.")]
        public GameObject protagonistModel;

        // Instantiates the protagonist model with the shared animator. Returns null when no protagonist model is set.
        public Animator SpawnProtagonist(Transform parent, string name = "CharacterModel")
        {
            if (protagonistModel == null) return null;
            var go = Instantiate(protagonistModel, parent);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var animatorComp = go.GetComponentInChildren<Animator>();
            if (animatorComp == null) animatorComp = go.AddComponent<Animator>();
            if (animator != null) animatorComp.runtimeAnimatorController = animator;
            animatorComp.applyRootMotion = false;
            return animatorComp;
        }

        public GameObject ModelFor(string bodyId)
        {
            return AppearanceCatalog.ResolveBody(bodyId) == AppearanceCatalog.Male ? maleModel : femaleModel;
        }

        // Instantiates the right body, applies the look and the shared idle/walk animator.
        public CharacterAppearanceView Spawn(CharacterAppearanceState state, Transform parent, Vector3 localPosition,
            Quaternion localRotation, string name = "Survivor")
        {
            var prefab = ModelFor(state.presetId);
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent);
            go.name = name;
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            var animatorComp = go.GetComponentInChildren<Animator>();
            if (animatorComp == null) animatorComp = go.AddComponent<Animator>();
            if (animator != null) animatorComp.runtimeAnimatorController = animator;
            animatorComp.applyRootMotion = false;
            var view = go.GetComponent<CharacterAppearanceView>();
            if (view == null) view = go.AddComponent<CharacterAppearanceView>();
            view.Apply(state);
            return view;
        }
    }
}
