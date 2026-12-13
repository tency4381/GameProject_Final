using System.Collections;
using System.Linq;
using NUnit.Framework;
using ParryHero;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SceneDuelTests
{
    Keyboard keyboard;
    DuelController controller;
    InputSettings.BackgroundBehavior previousBackground;
#if UNITY_EDITOR
    InputSettings.EditorInputBehaviorInPlayMode previousRouting;
#endif

    [UnitySetUp]
    public IEnumerator OpenMain()
    {
        // A batch-mode editor has no focused Game view. Route the test keyboard
        // through the same player input update as a focused standalone build.
        previousBackground = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        previousRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        keyboard = InputSystem.AddDevice<Keyboard>();
        controller = Object.FindFirstObjectByType<DuelController>();
        Assert.That(controller, Is.Not.Null);
        Assert.That(Camera.main.orthographic, Is.False);
        Assert.That(controller.Session.State, Is.EqualTo(DuelState.Ready));
    }

    [TearDown]
    public void ReleaseDevice()
    {
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode = previousRouting;
#endif
    }

    void Space(bool down, double time)
    {
        InputSystem.QueueStateEvent(keyboard, down ? new KeyboardState(Key.Space) : new KeyboardState(), time);
        InputSystem.Update();
    }

    static IEnumerator Until(double time)
    {
        while (Time.realtimeSinceStartupAsDouble < time) yield return null;
    }

    [UnityTest]
    public IEnumerator StartPromptAndOverheadBalanceBar()
    {
        var hud = Object.FindFirstObjectByType<DuelHud>();
        var arena = controller.GetComponent<ArenaFeedback>();
        Assert.That(Camera.main.transform.Find("Player"), Is.EqualTo(arena.shield));
        Assert.That(arena.guardian.name, Is.EqualTo("Enemy"));
        Assert.That(arena.guardian.Find("Enemy_body").GetComponent<Renderer>(), Is.Not.Null);
        var names = SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(item => item.name);
        Assert.That(names.All(name => name.All(character => character < 128)), Is.True);
        var labels = hud.GetComponentsInChildren<Text>();
        Assert.That(labels.Select(label => label.text), Is.EqualTo(new[] { "Press to start" }));
        Assert.That(hud.GetComponentsInChildren<Image>(), Is.Empty);
        Assert.That(labels[0].alignment, Is.EqualTo(TextAnchor.MiddleCenter));
        Assert.That(labels[0].rectTransform.anchorMin, Is.EqualTo(new Vector2(.5f, .5f)));
        Assert.That(labels[0].rectTransform.anchoredPosition, Is.EqualTo(Vector2.zero));

        Space(true, Time.realtimeSinceStartupAsDouble);
        hud.Present();
        var bar = GameObject.Find("EnemyBalanceBar").GetComponent<RectTransform>();
        var fill = GameObject.Find("BalanceFill").GetComponent<RectTransform>();
        Assert.That(bar.GetComponentsInChildren<Text>(), Is.Empty);
        Assert.That(hud.GetComponentsInChildren<Text>().Any(label => label.text == "SPACE"), Is.False);
        Assert.That(fill.anchorMax.x, Is.EqualTo(1f));

        var guardian = arena.guardian;
        guardian.position += Vector3.right * .4f;
        controller.Session.Press(1000000);
        hud.Present();
        Bounds body = guardian.GetComponentInChildren<Renderer>().bounds;
        Vector2 head = Camera.main.WorldToViewportPoint(new Vector3(body.center.x, body.max.y, body.center.z));
        Assert.That(Vector2.Distance(bar.anchorMin, head), Is.LessThan(.0001f));
        Assert.That(bar.anchoredPosition.y, Is.GreaterThan(0));
        Assert.That(fill.anchorMax.x, Is.EqualTo(62f / 80f).Within(.0001f));
        yield break;
    }

    [UnityTest]
    public IEnumerator HealthDotsAndPerfectFeedbackFollowTheDuel()
    {
        var hud = Object.FindFirstObjectByType<DuelHud>();
        var duel = controller.Session;
        int Dots() => hud.GetComponentsInChildren<Text>().Count(label => label.text == "●");
        Space(true, Time.realtimeSinceStartupAsDouble);
        hud.Present();
        Assert.That(Dots(), Is.EqualTo(5));
        duel.Advance(1120001);
        hud.Present();
        Assert.That(Dots(), Is.EqualTo(4));
        var grade = GameObject.Find("ParryGrade").GetComponent<Text>();
        var detail = GameObject.Find("HitFeedback").GetComponent<Text>();
        foreach (long time in new long[] { 4980000, 5370000, 5700000 })
        {
            duel.Press(time);
            hud.Present();
            Assert.That(grade.text, Is.EqualTo("완벽"));
            Assert.That(grade.isActiveAndEnabled, Is.True);
            Assert.That(detail.isActiveAndEnabled, Is.False);
            Assert.That(Dots(), Is.EqualTo(4));
        }
        duel.Press(9760000);
        hud.Present();
        Assert.That(grade.text, Is.EqualTo("성공"));
        Assert.That(detail.isActiveAndEnabled, Is.True);
        Assert.That(detail.text, Does.Contain("늦음"));
        yield break;
    }

    [UnityTest]
    public IEnumerator BothAttacksShareOneFlashAndUseDistinctAudioPatterns()
    {
        var shapes = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
            .Select(filter => filter.sharedMesh.name);
        CollectionAssert.AreEquivalent(new[] { "Plane", "Capsule", "Cube" }, shapes);
        Assert.That(Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None), Is.Empty);
        Space(true, Time.realtimeSinceStartupAsDouble);
        var duel = controller.Session;
        var hud = Object.FindFirstObjectByType<DuelHud>();
        var audio = controller.GetComponent<DuelAudio>();
        var source = audio.GetComponent<AudioSource>();
        hud.Present();
        var flash = GameObject.Find("AttackFlash").GetComponent<Image>();
        Assert.That(flash.rectTransform.anchorMin, Is.EqualTo(Vector2.zero));
        Assert.That(flash.rectTransform.anchorMax, Is.EqualTo(Vector2.one));
        var flashColor = flash.color;
        Assert.That(flashColor.a, Is.GreaterThan(0));
        Assert.That(GameObject.Find("AttackHint"), Is.Null);

        void CheckFlash(long time, bool expected)
        {
            duel.Advance(time);
            audio.PresentCue(duel);
            hud.Present();
            Assert.That(flash.isActiveAndEnabled, Is.EqualTo(expected), $"섬광 시각 {time}µs");
            Assert.That(flash.color, Is.EqualTo(flashColor));
        }
        CheckFlash(0, true);
        Assert.That(CountPulses(source.clip), Is.EqualTo(1));
        CheckFlash(99999, true);
        CheckFlash(100000, false);
        CheckFlash(1000000, false);
        CheckFlash(3999999, false);
        CheckFlash(4000000, true);
        Assert.That(CountPulses(source.clip), Is.EqualTo(3));
        CheckFlash(4099999, true);
        CheckFlash(4100000, false);
        CheckFlash(5000000, false);
        CheckFlash(5350000, false);
        CheckFlash(5700000, false);
        yield break;
    }

    // Count audible groups separated by at least 25 ms of digital silence.
    static int CountPulses(AudioClip clip)
    {
        Assert.That(clip, Is.Not.Null);
        var samples = new float[clip.samples];
        Assert.That(clip.GetData(samples, 0), Is.True);
        int gap = clip.frequency / 40;
        int silent = gap;
        int pulses = 0;
        foreach (float sample in samples)
        {
            if (Mathf.Abs(sample) < .00001f) silent++;
            else
            {
                if (silent >= gap) pulses++;
                silent = 0;
            }
        }
        return pulses;
    }

    [UnityTest]
    public IEnumerator HoldMissesAndFreshPressRestarts()
    {
        double start = Time.realtimeSinceStartupAsDouble;
        Space(true, start);
        yield return Until(start + 10.0);
        var d = controller.Session;
        Assert.That(d.State, Is.EqualTo(DuelState.Lost));
        Assert.That(d.Health, Is.Zero);
        Assert.That(d.ElapsedUs, Is.EqualTo(9820000));
        Assert.That(GameObject.Find("OutcomeText").GetComponent<Text>().text, Is.EqualTo("결투 패배"));
        var hud = Object.FindFirstObjectByType<DuelHud>();
        CollectionAssert.AreEquivalent(new[] { "결투 패배", "스페이스바로 재도전" },
            hud.GetComponentsInChildren<Text>().Select(label => label.text));
        Space(false, Time.realtimeSinceStartupAsDouble);
        Space(true, Time.realtimeSinceStartupAsDouble);
        Assert.That(d.State, Is.EqualTo(DuelState.Fighting));
        Assert.That(d.Health, Is.EqualTo(5));
        Assert.That(d.Balance, Is.EqualTo(80));
        Assert.That(d.Successes, Is.Zero);
        hud.Present();
        Assert.That(hud.GetComponentsInChildren<Text>().Count(label => label.text == "●"), Is.EqualTo(5));
    }

    [UnityTest]
    public IEnumerator TimedKeyboardEventsWinOnFourthHeavy()
    {
        var d = controller.Session;
        double start = Time.realtimeSinceStartupAsDouble;
        Space(true, start);
        Space(false, start + .001);
        Assert.That(d.State, Is.EqualTo(DuelState.Fighting));
        Vector3 cameraOrigin = Camera.main.transform.position;
        for (int cycle = 0; cycle < 4 && d.State == DuelState.Fighting; cycle++)
        {
            foreach (double offset in new[] { 1.0, 5.0, 5.35, 5.70 })
            {
                if (d.State != DuelState.Fighting) break;
                double time = start + 8.7 * cycle + offset + .060;
                yield return Until(time - .035);
                Space(true, time);
                Space(false, time + .001);
            }
        }
        yield return null;
        Assert.That(d.State, Is.EqualTo(DuelState.Won));
        Assert.That(d.ElapsedUs, Is.EqualTo(27160000));
        Assert.That(d.MeanErrorMs, Is.EqualTo(60));
        Assert.That(d.Health, Is.EqualTo(5));
        Assert.That(d.Balance, Is.Zero);
        Assert.That(Camera.main.transform.position, Is.EqualTo(cameraOrigin));
        Assert.That(GameObject.Find("OutcomeText").GetComponent<Text>().text, Is.EqualTo("결투 승리"));
    }
}
