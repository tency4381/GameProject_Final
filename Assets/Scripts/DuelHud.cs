using System;
using UnityEngine;
using UnityEngine.UI;

namespace ParryHero
{
    public sealed class DuelHud : MonoBehaviour
    {
        public static readonly Color Gold = new Color32(250, 194, 112, 255);
        public static readonly Color Jade = new Color32(115, 238, 213, 255);
        static readonly Color Ivory = new Color32(250, 246, 229, 255);
        static readonly Color Muted = new Color32(184, 202, 204, 255);
        static readonly Color Red = new Color32(255, 145, 126, 255);
        static readonly Color Panel = new Color32(14, 25, 33, 253);
        static readonly Vector2 TL = new Vector2(0, 1);
        static readonly Vector2 BL = Vector2.zero, C = new Vector2(.5f, .5f);
        [SerializeField] Renderer enemyBody;
        Camera arenaCamera;
        Font face;
        Duel duel;
        RectTransform ready, combat, result;
        Text[] healthDots;
        RectTransform balanceBar, balanceFill;
        Image flash;
        Text grade, detail, resultTitle;
        DuelState displayedState;
        int displayedHp = -1;
        double displayedBalance = -1;
        ParryResult? displayedHit;

        public void Initialize(Duel session)
        {
            duel = session;
            arenaCamera = GetComponent<Canvas>().worldCamera;
            face = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 32);
            var root = (RectTransform)transform;
            ready = Label(root, "StartPrompt", "Press to start", C, C, 0, 0, 640, 84, 48,
                Ivory, true, TextAnchor.MiddleCenter).rectTransform;

            combat = Box(root, "CombatHUD", C, C, 0, 0, 0, 0);
            combat.anchorMin = Vector2.zero; combat.anchorMax = Vector2.one;
            healthDots = new Text[duel.Rules.startingHealth];
            for (int i = 0; i < healthDots.Length; i++)
                healthDots[i] = Label(combat, "HealthDot_" + (i + 1), "●", TL, TL,
                    56 + i * 42, -34, 40, 48, 36, Gold, false, TextAnchor.MiddleCenter);

            balanceBar = Block(combat, "EnemyBalanceBar", C, new Vector2(.5f, 0), 0, 16, 190, 10, Panel);
            balanceFill = Block(balanceBar, "BalanceFill", BL, BL, 0, 0, 0, 0, Jade);
            balanceFill.anchorMax = Vector2.one;
            grade = Label(combat, "ParryGrade", "", C, C, 0, -315, 980, 54, 38, Ivory, true, TextAnchor.MiddleCenter);
            detail = Label(combat, "HitFeedback", "", C, C, 0, -370, 1550, 58, 26, Ivory, false, TextAnchor.MiddleCenter);
            var overlay = Block(combat, "AttackFlash", C, C, 0, 0, 0, 0, new Color32(255, 255, 255, 100));
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            flash = overlay.GetComponent<Image>();
            flash.enabled = false;

            result = Box(root, "ResultScreen", C, C, 0, 0, 640, 160);
            resultTitle = Label(result, "OutcomeText", "", C, C, 0, 28, 640, 80, 54, Ivory, true, TextAnchor.MiddleCenter);
            Label(result, "RetryPrompt", "스페이스바로 재도전", C, C, 0, -40, 640, 44, 26, Muted, false, TextAnchor.MiddleCenter);
            ShowState();
        }

        public void Present()
        {
            if (duel.State != displayedState) ShowState();
            if (duel.State != DuelState.Fighting) return;
            if (displayedHp != duel.Health)
            {
                displayedHp = duel.Health;
                for (int i = 0; i < healthDots.Length; i++)
                    healthDots[i].gameObject.SetActive(i < displayedHp);
            }
            Bounds body = enemyBody.bounds;
            Vector2 head = arenaCamera.WorldToViewportPoint(new Vector3(body.center.x, body.max.y, body.center.z));
            balanceBar.anchorMin = balanceBar.anchorMax = head;
            if (displayedBalance != duel.Balance)
            {
                displayedBalance = duel.Balance;
                balanceFill.anchorMax = new Vector2((float)(displayedBalance / duel.Rules.startingBalance), 1f);
            }
            flash.enabled = duel.IsFlashing;
            var last = duel.Last;
            bool recent = last.HasValue && duel.ElapsedUs - last.Value.TimeUs < 2350000;
            grade.enabled = recent;
            detail.enabled = recent && last.Value.Grade != Grade.Perfect;
            if (recent && (!displayedHit.HasValue || displayedHit.Value.TimeUs != last.Value.TimeUs))
            {
                var hit = last.Value; displayedHit = hit;
                grade.text = GradeName(hit); grade.color = GradeColor(hit.Grade);
                if (!detail.enabled) return;
                detail.text = hit.Attack == Attack.Flurry ?
                    (hit.Index == 2 ? FlurrySummary() : (hit.Index + 1) + " / 3     " + Feedback(hit)) : Feedback(hit);
            }
        }

        void ShowState()
        {
            displayedState = duel.State;
            ready.gameObject.SetActive(duel.State == DuelState.Ready);
            combat.gameObject.SetActive(duel.State == DuelState.Fighting);
            flash.enabled = false;
            bool ended = duel.State == DuelState.Won || duel.State == DuelState.Lost;
            result.gameObject.SetActive(ended);
            displayedHp = -1; displayedBalance = -1; displayedHit = null;
            if (!ended) return;
            resultTitle.text = duel.State == DuelState.Won ? "결투 승리" : "결투 패배";
            resultTitle.color = duel.State == DuelState.Won ? Jade : Red;
        }

        string FlurrySummary()
        {
            string summary = "";
            for (int i = 0; i < 3; i++)
            {
                var item = duel.FlurryResult(i);
                if (!item.HasValue) break;
                var hit = item.Value;
                if (i > 0) summary += "     /     ";
                summary += (i + 1) + "  " + GradeName(hit);
                if (hit.Grade != Grade.Perfect && hit.ErrorUs.HasValue) summary += " " + Offset(hit);
            }
            return summary;
        }
        static string GradeName(ParryResult hit) => hit.Grade == Grade.Perfect ? "완벽" : hit.Grade == Grade.Good ? "성공" : hit.ErrorUs.HasValue ? "실패" : "놓침";
        static Color GradeColor(Grade g) => g == Grade.Perfect ? Jade : g == Grade.Good ? Gold : Red;
        static string Offset(ParryResult h)
        {
            long us = h.ErrorUs.Value;
            return us == 0 ? "정확히 일치" : (us < 0 ? "빠름 " : "늦음 ") + Math.Round(Math.Abs(us) / 1000.0, 1) + "ms";
        }
        static string Feedback(ParryResult h)
        {
            if (!h.ErrorUs.HasValue) return "체력 −1";
            string timing = Offset(h);
            if (h.Grade == Grade.Miss) return timing + "   /   체력 −1";
            return timing;
        }

        static RectTransform Box(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
            r.sizeDelta = new Vector2(width, height); r.anchoredPosition = new Vector2(x, y);
            return r;
        }
        static RectTransform Block(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height, Color color)
        {
            var r = Box(parent, name, anchor, pivot, x, y, width, height);
            var image = r.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            return r;
        }
        Text Label(RectTransform parent, string name, string value, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var r = Box(parent, name, anchor, pivot, x, y, width, height);
            var label = r.gameObject.AddComponent<Text>();
            label.font = face; label.fontSize = size; label.color = color; label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.text = value; label.alignment = align; label.raycastTarget = false; label.supportRichText = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = r.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, .62f); shadow.effectDistance = new Vector2(1, -2);
            return label;
        }

        void OnDestroy() { if (face) Destroy(face); }
    }
}
