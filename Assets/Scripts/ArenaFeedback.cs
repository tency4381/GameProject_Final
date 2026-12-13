using UnityEngine;

namespace ParryHero
{
    public sealed class ArenaFeedback : MonoBehaviour
    {
        public Transform guardian;
        public Transform shield;
        public Renderer ground;

        Vector3 guardianRest, shieldRest;
        Quaternion shieldAngle;
        double raisedAt, impactAt;

        void Awake()
        {
            guardianRest = guardian.localPosition;
            shieldRest = shield.localPosition;
            shieldAngle = shield.localRotation;
            var tint = new MaterialPropertyBlock();
            Tint(ground, new Color(.24f, .29f, .32f), tint);
            Tint(guardian.GetComponentInChildren<MeshRenderer>(), new Color(.32f, .47f, .53f), tint);
            Tint(shield.GetComponent<Renderer>(), new Color(.45f, .47f, .49f), tint);
            BeginRound();
        }

        static void Tint(Renderer renderer, Color color, MaterialPropertyBlock properties)
        {
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
        }

        public void BeginRound()
        {
            raisedAt = impactAt = double.NegativeInfinity;
        }

        public void RaiseShield() => raisedAt = Time.unscaledTimeAsDouble;

        public void React(ParryResult hit)
        {
            if (hit.Grade != Grade.Miss) impactAt = Time.unscaledTimeAsDouble;
        }

        public void Present(Duel duel)
        {
            double now = Time.unscaledTimeAsDouble;
            float lift = Mathf.Clamp01(1f - (float)(now - raisedAt) / .24f);
            float recoil = Mathf.Clamp01(1f - (float)(now - impactAt) / .22f);
            float impact = 0;
            if (duel.CueVisible)
            {
                long sinceHit = duel.ElapsedUs - duel.TargetUs(duel.HitIndex);
                if (sinceHit >= 0)
                    impact = Mathf.Clamp01(1f - sinceHit / 110000f);
            }
            guardian.localPosition = guardianRest + Vector3.forward * (.13f * recoil - .16f * impact);
            shield.localPosition = shieldRest + new Vector3(.13f, .18f, -.03f) * lift;
            shield.localRotation = shieldAngle * Quaternion.Euler(-14f * lift, 10f * lift, 0);
        }
    }
}
