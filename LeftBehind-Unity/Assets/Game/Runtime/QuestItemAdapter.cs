using UnityEngine;

namespace LeftBehind.Runtime
{
    public sealed class QuestItemAdapter : InteractableAdapterBase
    {
        public string displayName = "엄마의 일기장";
        public string questId = "q_moms_diary";

        public override string InteractionPrompt => $"E {displayName} 줍기";

        protected override void Start()
        {
            base.Start();
            if (session != null && session.Interaction.IsConsumed(TargetId))
                gameObject.SetActive(false);
        }

        public override bool CanInteract(string actorId)
        {
            return base.CanInteract(actorId) && !session.Interaction.IsConsumed(TargetId);
        }

        public override bool TryInteract(string actorId)
        {
            if (session == null || session.Interaction.IsConsumed(TargetId))
                return false;

            session.Interaction.MarkConsumed(TargetId);
            if (!string.IsNullOrEmpty(questId))
                session.Quests.Advance(questId, 1, complete: true);

            string msg = $"{displayName} 발견! (퀘스트 완료)";
            session.LastMessage = msg;

            var hud = FindFirstObjectByType<BasicHudOverlay>();
            if (hud != null)
                hud.ShowOverheadFeedback(msg, isSuccess: true);

            gameObject.SetActive(false);
            return true;
        }
    }
}
