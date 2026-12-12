using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Collectible or hazard node:
    /// - LeafDroplet: absorbed during LeafSteer phase to grow until spill.
    /// - ImmediateWater (left choice): immediately adds Flow.
    /// - BankInlet (right choice): stores Flow to be released as a trickle in the dry stretch.
    /// - TrickleDroplet (dry stretch right lane): restores a portion of stored Flow.
    /// - DebrisHazard (center/lane obstacle): removes Flow once on contact.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RiverPickup : MonoBehaviour
    {
        public enum PickupKind
        {
            ImmediateWater,
            BankInlet,
            TrickleDroplet,
            LeafDroplet,
            DebrisHazard
        }

        [SerializeField] private PickupKind kind = PickupKind.ImmediateWater;
        [SerializeField] private float flowAmount = 28f;

        private bool _consumed;
        private PickupVisualCue _visualCue;

        private void Awake()
        {
            if (kind == PickupKind.ImmediateWater || kind == PickupKind.BankInlet ||
                kind == PickupKind.TrickleDroplet || kind == PickupKind.LeafDroplet)
            {
                if (GetComponent<PickupIdleBob>() == null)
                {
                    gameObject.AddComponent<PickupIdleBob>();
                }
            }

            _visualCue = GetComponent<PickupVisualCue>();
            if (_visualCue == null)
            {
                _visualCue = gameObject.AddComponent<PickupVisualCue>();
            }
            _visualCue.Initialize(kind);
        }

        public void Configure(PickupKind pickupKind, float amount)
        {
            kind = pickupKind;
            flowAmount = amount;
            if (_visualCue != null)
            {
                _visualCue.Initialize(kind);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_consumed)
            {
                return;
            }

            RainRunnerController player = other.GetComponent<RainRunnerController>();
            if (player == null || player.State != RainRunnerController.RunState.Playing)
            {
                return;
            }

            _consumed = true;

            string reactionKey = ResolveReactionKey();

            switch (kind)
            {
                case PickupKind.LeafDroplet:
                    player.CollectLeafDroplet(flowAmount);
                    player.FlashTint(new Color(0.35f, 1f, 1f, 1f), 0.18f);
                    FloatingFeedback.Spawn(transform.position, $"+{Mathf.RoundToInt(flowAmount)}", new Color(0.35f, 0.95f, 1f, 1f));
                    RainRunnerGameManager.Instance?.NotifyPickupCollected(transform.position, isBankInlet: false);
                    RainRunnerGameManager.Instance?.NotifyReaction(reactionKey, isHazard: false, isBankInlet: false);
                    gameObject.SetActive(false);
                    break;

                case PickupKind.ImmediateWater:
                case PickupKind.TrickleDroplet:
                    player.AddFlow(flowAmount);
                    player.FlashTint(new Color(0.35f, 1f, 1f, 1f), 0.2f);
                    FloatingFeedback.Spawn(transform.position, $"+{Mathf.RoundToInt(flowAmount)}", new Color(0.35f, 0.95f, 1f, 1f));
                    RainRunnerGameManager.Instance?.NotifyPickupCollected(transform.position, isBankInlet: false);
                    RainRunnerGameManager.Instance?.NotifyReaction(reactionKey, isHazard: false, isBankInlet: false);
                    gameObject.SetActive(false);
                    break;

                case PickupKind.BankInlet:
                    player.StoreFlow(flowAmount);
                    player.FlashTint(new Color(0.45f, 1f, 0.55f, 1f), 0.24f);
                    FloatingFeedback.Spawn(transform.position, $"BANKED +{Mathf.RoundToInt(flowAmount)}", new Color(0.45f, 1f, 0.55f, 1f));
                    RainRunnerGameManager.Instance?.NotifyPickupCollected(transform.position, isBankInlet: true);
                    RainRunnerGameManager.Instance?.NotifyReaction(reactionKey, isHazard: false, isBankInlet: true);
                    gameObject.SetActive(false);
                    break;

                case PickupKind.DebrisHazard:
                    player.DrainFlow(flowAmount, isHazardHit: true);
                    player.FlashTint(new Color(1f, 0.35f, 0.3f, 1f), 0.26f);
                    FloatingFeedback.Spawn(transform.position, $"-{Mathf.RoundToInt(flowAmount)}", new Color(1f, 0.38f, 0.3f, 1f));
                    RainRunnerGameManager.Instance?.NotifyReaction(reactionKey, isHazard: true, isBankInlet: false);
                    SpriteRenderer sr = GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        Color c = sr.color;
                        c.a = 0.4f;
                        sr.color = c;
                    }
                    _visualCue?.DimOnHit();
                    break;
            }
        }

        private string ResolveReactionKey()
        {
            if (kind == PickupKind.BankInlet) return "bank_inlet";
            if (kind == PickupKind.TrickleDroplet || kind == PickupKind.LeafDroplet) return "trickle_drop";

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            string n = (sr != null && sr.sprite != null ? sr.sprite.name : gameObject.name).ToLowerInvariant();

            if (n.Contains("trickle")) return "trickle_drop";
            if (n.Contains("water")) return "water_cluster";
            if (n.Contains("toxic")) return "industrial_toxic";
            if (n.Contains("encroach")) return "land_encroachment";
            if (n.Contains("sewage")) return "sewage_drain";
            if (n.Contains("waste")) return "municipal_waste";
            if (n.Contains("runoff") || n.Contains("farm")) return "farm_runoff";
            if (n.Contains("eroded")) return "eroded_bank";
            if (n.Contains("silt")) return "silt_bar";
            if (n.Contains("boulder")) return "boulder";
            if (n.Contains("log") || n.Contains("debris")) return "log_debris";
            return kind == PickupKind.DebrisHazard ? "log_debris" : "water_cluster";
        }
    }
}
