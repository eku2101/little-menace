using System;

namespace LittleMenace
{
    // The same combined-input rules as the browser prototype.
    public enum Mood { Cozy, Quiet, Bored, Mischief, Reacting, Away }

    public class BuddyState
    {
        public string Character = "cat";
        public string Name = "Miso";
        public int Mischief = 65;
        public bool Quiet, Sound, Paused;
        public double IdleSeconds;
        public Mood Mode = Mood.Cozy;
    }

    public static class Behavior
    {
        public const double IdleThreshold = 8;
        public const int MischiefThreshold = 60;

        public static Mood Choose(BuddyState state)
        {
            if (state.Paused) return state.Mode;
            if (state.Mode == Mood.Reacting || state.Mode == Mood.Away) return state.Mode;
            if (state.Quiet) return Mood.Quiet;
            if (state.IdleSeconds >= IdleThreshold)
                return state.Mischief >= MischiefThreshold ? Mood.Mischief : Mood.Bored;
            return Mood.Cozy;
        }

        public static bool CanPlaySound(BuddyState state)
        {
            return state.Sound && !state.Quiet && !state.Paused;
        }

        public static string SelfTest()
        {
            int count = 0;
            Action<bool, string> check = delegate(bool okay, string name) {
                if (!okay) throw new Exception("FAILED: " + name);
                count++;
            };
            BuddyState s = new BuddyState();
            check(Choose(s) == Mood.Cozy, "Starts cozy");
            s.IdleSeconds = 7.99;
            check(Choose(s) == Mood.Cozy, "Waits for eight seconds");
            s.IdleSeconds = 8;
            check(Choose(s) == Mood.Mischief, "Idle and high mischief combine");
            s.Mischief = 59;
            check(Choose(s) == Mood.Bored, "59 is gentle");
            s.Mischief = 60;
            check(Choose(s) == Mood.Mischief, "60 is mischievous");
            s.Quiet = true;
            check(Choose(s) == Mood.Quiet, "Quiet has priority");
            s.Mode = Mood.Away;
            check(Choose(s) == Mood.Away, "Break finishes before quiet return");
            s.Mode = Mood.Reacting;
            check(Choose(s) == Mood.Reacting, "Reaction finishes before break");
            s.Mode = Mood.Cozy; s.Paused = true;
            check(Choose(s) == Mood.Cozy, "Pause freezes state");
            s.Sound = true;
            check(!CanPlaySound(s), "Paused quiet buddy makes no sound");
            s.Paused = false; s.Quiet = false;
            check(CanPlaySound(s), "Enabled sound can play");
            s.Quiet = true;
            check(!CanPlaySound(s), "Quiet suppresses sound");
            return "PASS: " + count + " desktop behavior checks.\r\n";
        }
    }
}
