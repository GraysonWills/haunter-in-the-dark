using UnityEngine;

namespace Haunter
{
    /// <summary>Teaches the quiet room through a real cane tap, collision, and hand contact.</summary>
    public sealed class QuietRoomIntroduction : MonoBehaviour
    {
        internal enum Step { AwaitingCane, Searching, Bumped, Felt }

        private GameSession session;
        private HaunterCampaign campaign;
        private bool heardCane;
        internal Step Phase { get; private set; }

        internal void Begin(GameSession game, HaunterCampaign owner)
        {
            session = game;
            campaign = owner;
            campaign.SetHint("THE QUIET ROOM", "Tap your cane to get your bearings, then head forward.", float.PositiveInfinity);
        }

        private void OnEnable() => NoiseSystem.Emitted += Heard;
        private void OnDisable() => NoiseSystem.Emitted -= Heard;

        private void Heard(NoiseEvent noise)
        {
            if (!session || session.State != SessionState.Playing || heardCane || noise.Kind != NoiseKind.Cane
                || noise.Source != session.Player.gameObject) return;
            heardCane = true;
            if (Phase == Step.Felt) return;
            if (Phase == Step.Bumped)
            {
                ShowContactHint();
                return;
            }
            Phase = Step.Searching;
            campaign.SetHint("THE ROOM SOUNDS EMPTY", "The cane found the walls. Walk ahead.", float.PositiveInfinity);
        }

        internal void NotifyBump(Collider contact)
        {
            if (Phase == Step.Bumped || Phase == Step.Felt || !OwnsObstacle(contact)) return;
            Phase = Step.Bumped;
            ShowContactHint();
        }

        internal void NotifyTouch(Collider contact)
        {
            if (Phase == Step.Felt || !OwnsObstacle(contact)) return;
            Phase = Step.Felt;
            campaign.SetHint("TOUCH REVEALS THE SURFACE", "Feel the edge, step around it, and find the far door.", 8f);
        }

        private void ShowContactHint()
        {
            string reach = TouchControls.Enabled ? "Tap Feel to check what is ahead." : "Press G to feel what is ahead.";
            campaign.SetHint("SOMETHING BLOCKS YOUR WAY",
                heardCane ? "The cane sent no echo from it. " + reach : "Tap the cane to listen. " + reach, float.PositiveInfinity);
        }

        private bool OwnsObstacle(Collider contact)
        {
            if (!session || session.State != SessionState.Playing || !contact) return false;
            var surface = contact.GetComponentInParent<TouchableSurface>();
            return surface && surface.transform.IsChildOf(transform);
        }
    }
}
