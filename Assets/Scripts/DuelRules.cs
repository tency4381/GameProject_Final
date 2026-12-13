using System;
using UnityEngine;

namespace ParryHero
{
    [Serializable]
    public sealed class DuelRules
    {
        [Header("결투")]
        [Min(1)] public int startingHealth = 5;
        [Min(1)] public int startingBalance = 80;

        [Header("패턴 시간 (ms)")]
        [Min(1)] public int firstHitDelay = 1000;
        [Min(1)] public int flashDuration = 100;
        [Min(1)] public int flurrySpacing = 350;
        [Min(1)] public int patternRest = 3000;

        [Header("패링 판정 (ms)")]
        [Min(0)] public int perfectWindow = 40;
        [Min(1)] public int successWindow = 120;

        [Header("균형 감소량 (최소, 최대)")]
        public Vector2Int heavyReward = new Vector2Int(6, 18);
        public Vector2Int flurryReward = new Vector2Int(2, 6);
    }
}
