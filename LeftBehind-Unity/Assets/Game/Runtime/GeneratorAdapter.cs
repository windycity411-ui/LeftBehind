namespace LeftBehind.Runtime
{
    public sealed class GeneratorAdapter : InteractableAdapterBase
    {
        public string regionId = "home202";

        protected override void Start()
        {
            if (session != null)
            {
                session.EnsureInitialized();
                session.BaseResources.RegisterGenerator(TargetId, false, regionId);
            }
            base.Start();
        }

        public override string InteractionPrompt =>
            session != null && session.BaseResources.IsGeneratorRepaired(TargetId) ? "가동 중인 발전기" : "E 발전기 수리";

        public override bool TryInteract(string actorId)
        {
            bool attempted = session.BaseResources.TryRepairGenerator(TargetId, session.Inventory, session.Skills, out bool ok);
            session.LastMessage = attempted && ok ? "발전기 가동 시작" : "수리 조건(드라이버/휘발유/전기 지식) 부족 또는 실패";
            return attempted && ok;
        }
    }
}
