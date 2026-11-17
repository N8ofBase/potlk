namespace LightKeeper.Core.Dice
{
    /// <summary>Die effects that change a d20 (the prototype's fx.lucky, fx.curse, fx.bless). The roll uses them up.</summary>
    public sealed class D20Charms
    {
        /// <summary>Lucky Star: rerolls charges left for a natural 1.</summary>
        public int Lucky;
        /// <summary>Die Curse: the next 2..9 becomes a 1.</summary>
        public bool Curse;
        /// <summary>Die Blessing: the next 11..19 becomes a 20.</summary>
        public bool Bless;
    }

    public enum D20Note { None, LuckyReroll, Cursed, Blessed }

    public readonly struct D20Result
    {
        public readonly int Value;
        /// <summary>What changed the roll, in order (at most Lucky then Curse or Bless).</summary>
        public readonly D20Note First, Second;
        public D20Result(int value, D20Note first, D20Note second) { Value = value; First = first; Second = second; }
    }

    public readonly struct AttackResult
    {
        public readonly int Natural, Total, Defense;
        public readonly bool Hit, Crit, Fumble;
        public AttackResult(int natural, int total, int defense, bool hit, bool crit, bool fumble)
        { Natural = natural; Total = total; Defense = defense; Hit = hit; Crit = crit; Fumble = fumble; }
    }

    /// <summary>The d20 rules from hex-3v3.html: d20(), strike()'s to-hit and doTalk()'s check.</summary>
    public static class D20
    {
        /// <summary>d20(u): roll, Lucky rerolls a 1, then Curse (2..9 to 1), then Bless (11..19 to 20).</summary>
        public static D20Result Roll(IDice dice, D20Charms charms = null)
        {
            int r = dice.Roll(20);
            D20Note a = D20Note.None, b = D20Note.None;
            if (charms == null) return new D20Result(r, a, b);
            if (r == 1 && charms.Lucky > 0) { charms.Lucky--; a = D20Note.LuckyReroll; r = dice.Roll(20); }
            if (charms.Curse) { charms.Curse = false; if (r >= 2 && r <= 9) { r = 1; Note(ref a, ref b, D20Note.Cursed); } }
            if (charms.Bless) { charms.Bless = false; if (r >= 11 && r <= 19) { r = 20; Note(ref a, ref b, D20Note.Blessed); } }
            return new D20Result(r, a, b);
        }

        static void Note(ref D20Note a, ref D20Note b, D20Note n) { if (a == D20Note.None) a = n; else b = n; }

        /// <summary>
        /// strike(): a natural 1 always misses (unless sure) and brings a Calamity; a natural roll of critMin or more
        /// (20 by default, never 1) is a crit and always hits; otherwise the total must BEAT Defense.
        /// </summary>
        public static AttackResult Attack(int natural, int mod, int defense, int critMin = 20, bool sure = false)
        {
            int total = natural + mod;
            bool crit = natural != 1 && natural >= critMin;
            bool hit = sure || (natural != 1 && (crit || total > defense));
            return new AttackResult(natural, total, defense, hit, crit, natural == 1 && !sure);
        }

        /// <summary>doTalk(): a natural 20 passes, a natural 1 fails, otherwise the total must MEET the DC.</summary>
        public static bool Check(int natural, int mod, int dc) => natural == 20 || (natural != 1 && natural + mod >= dc);
    }
}
