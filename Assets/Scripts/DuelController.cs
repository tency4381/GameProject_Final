using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ParryHero
{
    public sealed class DuelController : MonoBehaviour
    {
        [SerializeField] DuelRules rules = new DuelRules();
        [SerializeField] DuelHud hud;
        [SerializeField] ArenaFeedback arena;
        [SerializeField] DuelAudio sound;

        public Duel Session { get; private set; }
        public double RoundStartTime { get; private set; }
        InputAction parry;
        double? suspendedAt;
        int finishedFrame = -1;

        void Awake()
        {
            Session = new Duel(rules);
            Session.Judged += OnJudged;
            hud.Initialize(Session);
            parry = new InputAction("방패 패링", InputActionType.Button, "<Keyboard>/space");
            parry.performed += OnPress;
            Debug.Log("패링 결투 준비 완료");
        }

        void OnEnable() => parry.Enable();
        void OnDisable() => parry.Disable();

        void OnDestroy()
        {
            parry.Dispose();
            Session.Judged -= OnJudged;
        }

        void OnPress(InputAction.CallbackContext input)
        {
            if (suspendedAt.HasValue) return;
            // Input System event time shares the realtimeSinceStartup clock, even
            // when several keyboard events are delivered during a single frame.
            if (Session.State != DuelState.Fighting)
            {
                if (finishedFrame == Time.frameCount) return;
                RoundStartTime = input.time;
                Session.Start();
                arena.BeginRound();
                sound.BeginRound();
                return;
            }
            arena.RaiseShield();
            Session.Press(RoundTime(input.time));
        }

        void Update()
        {
            if (!suspendedAt.HasValue)
                Session.Advance(RoundTime(Time.realtimeSinceStartupAsDouble));
            arena.Present(Session);
            sound.PresentCue(Session);
            hud.Present();
        }

        long RoundTime(double time) =>
            (long)Math.Round((time - RoundStartTime) * Duel.UsPerSecond, MidpointRounding.AwayFromZero);

        void OnJudged(ParryResult result)
        {
            arena.React(result);
            sound.PlayResult(result);
            if (Session.State == DuelState.Fighting) return;
            finishedFrame = Time.frameCount;
            DuelRecord.Save(Session);
        }

        void OnApplicationFocus(bool focused)
        {
            if (Application.isBatchMode || Session == null) return;
            double clock = Time.realtimeSinceStartupAsDouble;
            if (!focused && !suspendedAt.HasValue) suspendedAt = clock;
            if (focused && suspendedAt.HasValue)
            {
                if (Session.State == DuelState.Fighting) RoundStartTime += clock - suspendedAt.Value;
                suspendedAt = null;
            }
        }
    }
}
