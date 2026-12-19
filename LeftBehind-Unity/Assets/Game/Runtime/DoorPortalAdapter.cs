using UnityEngine;
using LeftBehind.Player;
using LeftBehind.World;

namespace LeftBehind.Runtime
{
    public sealed class DoorPortalAdapter : InteractableAdapterBase
    {
        public string label = "건물 출입";
        public Vector3 destination;
        public HomeEntrance targetHomeWay = HomeEntrance.Outside;
        public bool updateHomeWay = true;

        public override string InteractionPrompt => $"E {label}";

        public override bool TryInteract(string actorId)
        {
            if (session == null)
                return false;

            var dest = new Vec3(destination.x, destination.y, destination.z);
            if (updateHomeWay)
                session.WorldMap.TryTravelHome(session.Player, dest, targetHomeWay);
            else
                session.Player.Teleport(dest, session.Player.YawDegrees);

            session.LastMessage = $"{label} 이동 완료";
            return true;
        }
    }
}
