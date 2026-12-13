using System;

namespace ParryHero
{
    public enum DuelState { Ready, Fighting, Won, Lost }
    public enum Attack { Heavy, Flurry }
    public enum Grade { Miss, Good, Perfect }

    public readonly struct ParryResult
    {
        public readonly Attack Attack;
        public readonly int Index;
        public readonly Grade Grade;
        public readonly long TimeUs;
        public readonly long? ErrorUs;
        public readonly double Reward;

        public ParryResult(Attack attack, int index, Grade grade, long timeUs, long? errorUs, double reward)
        {
            Attack = attack;
            Index = index;
            Grade = grade;
            TimeUs = timeUs;
            ErrorUs = errorUs;
            Reward = reward;
        }
    }

    // All times are measured from the first cue. Deadlines and rewards use integer
    // microseconds so inclusive boundaries and repeated fractional rewards are exact.
    public sealed class Duel
    {
        public const long UsPerMs = 1000;
        public const double UsPerSecond = 1000000.0;
        public readonly DuelRules Rules;
        public DuelState State { get; private set; } = DuelState.Ready;
        public Attack Pattern { get; private set; }
        public long CueUs { get; private set; }
        public int HitIndex { get; private set; }
        public int Health { get; private set; }
        public double Balance => (double)balanceUnits / WindowUs;
        public long ElapsedUs { get; private set; }
        public int HeavyMisses { get; private set; }
        public int FlurryMisses { get; private set; }
        public int Successes { get; private set; }
        public int Perfects { get; private set; }
        public double MeanErrorMs => Successes == 0 ? 0 : (double)sumErrorUs / Successes / UsPerMs;
        public ParryResult? Last { get; private set; }
        public event Action<ParryResult> Judged;

        public int HitCount => Pattern == Attack.Heavy ? 1 : 3;
        public bool CueVisible => State == DuelState.Fighting && ElapsedUs >= CueUs;
        public bool IsFlashing => CueVisible && ElapsedUs - CueUs < Rules.flashDuration * UsPerMs;
        public bool CurrentResolved { get; private set; }
        long WindowUs => Rules.successWindow * UsPerMs;
        readonly ParryResult?[] flurry = new ParryResult?[3];
        long balanceUnits;
        long sumErrorUs;

        public Duel(DuelRules rules)
        {
            Rules = rules;
            Health = rules.startingHealth;
            balanceUnits = rules.startingBalance * WindowUs;
        }

        public void Start()
        {
            State = DuelState.Fighting;
            Health = Rules.startingHealth;
            balanceUnits = Rules.startingBalance * WindowUs;
            Pattern = Attack.Heavy;
            CueUs = 0;
            HitIndex = 0;
            ElapsedUs = 0;
            CurrentResolved = false;
            HeavyMisses = FlurryMisses = Successes = Perfects = 0;
            sumErrorUs = 0;
            Last = null;
            Array.Clear(flurry, 0, flurry.Length);
        }

        public long TargetUs(int index)
        {
            return CueUs + (Rules.firstHitDelay + index * (long)Rules.flurrySpacing) * UsPerMs;
        }

        public ParryResult? FlurryResult(int index) => flurry[index];

        public void Advance(long nowUs)
        {
            if (State != DuelState.Fighting) return;
            ElapsedUs = Math.Max(ElapsedUs, nowUs);
            while (State == DuelState.Fighting)
            {
                long target = TargetUs(HitIndex);
                long deadline = target + WindowUs;
                if (nowUs <= deadline) return;
                if (!CurrentResolved) Resolve(deadline, null);
                if (State != DuelState.Fighting) return;

                CurrentResolved = false;
                HitIndex++;
                if (HitIndex < HitCount) continue;
                CueUs = target + Rules.patternRest * UsPerMs;
                Pattern = Pattern == Attack.Heavy ? Attack.Flurry : Attack.Heavy;
                HitIndex = 0;
                if (Pattern == Attack.Flurry) Array.Clear(flurry, 0, flurry.Length);
            }
        }

        public void Press(long nowUs)
        {
            Advance(nowUs);
            if (State != DuelState.Fighting || CurrentResolved || nowUs < CueUs) return;
            Resolve(nowUs, nowUs - TargetUs(HitIndex));
        }

        void Resolve(long timeUs, long? error)
        {
            CurrentResolved = true;
            Grade grade = Grade.Miss;
            long rewardUnits = 0;
            if (error.HasValue && Math.Abs(error.Value) <= WindowUs)
            {
                long magnitude = Math.Abs(error.Value);
                grade = magnitude <= Rules.perfectWindow * UsPerMs ? Grade.Perfect : Grade.Good;
                var range = Pattern == Attack.Heavy ? Rules.heavyReward : Rules.flurryReward;
                rewardUnits = range.y * WindowUs - (range.y - range.x) * magnitude;
                balanceUnits = Math.Max(0, balanceUnits - rewardUnits);
                sumErrorUs += magnitude;
                Successes++;
                if (grade == Grade.Perfect) Perfects++;
                if (balanceUnits == 0) State = DuelState.Won;
            }
            else
            {
                Health--;
                if (Pattern == Attack.Heavy) HeavyMisses++;
                else FlurryMisses++;
                if (Health == 0) State = DuelState.Lost;
            }

            if (State != DuelState.Fighting) ElapsedUs = timeUs;
            var result = new ParryResult(Pattern, HitIndex, grade, timeUs, error, (double)rewardUnits / WindowUs);
            Last = result;
            if (Pattern == Attack.Flurry) flurry[HitIndex] = result;
            Judged?.Invoke(result);
        }
    }
}
