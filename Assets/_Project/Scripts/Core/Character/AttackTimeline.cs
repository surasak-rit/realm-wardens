using System;

namespace RealmWardens.Core.Character
{
    /// <summary>
    /// Timing of one attack motion over normalised time t ∈ [0, 1]:
    /// wind-up [0, WindUpEnd] → snap strike [WindUpEnd, StrikeEnd] → hold [StrikeEnd, HoldEnd] → recovery [HoldEnd, 1].
    /// Damage lands when the attack is cast, so strikes sit early in the timeline. Pure, no allocation.
    /// </summary>
    public readonly struct AttackTimeline
    {
        /// <summary>Shortest blend-in (fraction of the attack) so a motion never pops in.</summary>
        public const float MinBlendIn = 0.06f;

        public readonly float WindUpEnd;
        public readonly float StrikeEnd;
        public readonly float HoldEnd;

        public AttackTimeline(float windUpEnd, float strikeEnd, float holdEnd)
        {
            WindUpEnd = Clamp01(windUpEnd);
            StrikeEnd = Math.Max(WindUpEnd, Clamp01(strikeEnd));
            HoldEnd = Math.Max(StrikeEnd, Math.Min(Clamp01(holdEnd), 0.95f));
        }

        /// <summary>0 = wind-up pose, 1 = strike pose. Snaps in (ease-out) during the strike.</summary>
        public float Strike(float t)
        {
            if (t <= WindUpEnd) return 0f;
            if (t >= StrikeEnd) return 1f;
            float u = (t - WindUpEnd) / (StrikeEnd - WindUpEnd);
            float inv = 1f - u;
            return 1f - inv * inv * inv;
        }

        /// <summary>How much the attack overrides the base pose: 0 → 1 while winding up, 1 through the hold, → 0 in recovery.</summary>
        public float Envelope(float t)
        {
            if (t <= 0f || t >= 1f) return 0f;
            float rise = Math.Max(WindUpEnd, MinBlendIn);
            if (t < rise) return SmoothStep(t / rise);
            if (t <= HoldEnd) return 1f;
            return 1f - SmoothStep((t - HoldEnd) / (1f - HoldEnd));
        }

        /// <summary>Progress through the recovery (0 before it starts, 1 at the end).</summary>
        public float Recovery(float t)
        {
            if (t <= HoldEnd) return 0f;
            if (t >= 1f) return 1f;
            return (t - HoldEnd) / (1f - HoldEnd);
        }

        /// <summary>0 → 1 → 0 across the recovery (e.g. reaching back to nock the next arrow).</summary>
        public float RecoveryBump(float t) => (float)Math.Sin(Recovery(t) * Math.PI);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float SmoothStep(float u)
        {
            u = Clamp01(u);
            return u * u * (3f - 2f * u);
        }
    }
}
