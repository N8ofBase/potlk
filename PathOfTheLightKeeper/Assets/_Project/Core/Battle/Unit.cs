using System.Collections.Generic;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;

namespace LightKeeper.Core.Battle
{
    /// <summary>A Keeper build: the prototype's spec (Lifeform, Role, Focus, picks, level-2 stat).</summary>
    public sealed class KeeperSpec
    {
        public string Lifeform, Role, Branch;
        /// <summary>Which of the two abilities in the level 1 and level 3 Focus slots (0 or 1).</summary>
        public int Pick1, Pick3;
        /// <summary>The level 2 +1 stat.</summary>
        public Stat Level2;
        /// <summary>Which of the Lifeform's 4 Create Your Past colors (KeeperLook.SkinChoices). Looks only.</summary>
        public int Skin;
        public KeeperSpec(string lifeform, string role, string branch, int pick1, int pick3, Stat level2, int skin = 0)
        { Lifeform = lifeform; Role = role; Branch = branch; Pick1 = pick1; Pick3 = pick3; Level2 = level2; Skin = skin; }
    }

    /// <summary>
    /// Every timed effect a unit can carry, one field per prototype `fx` key.
    /// Timed values tick down at the end of the unit's own turn (endTurnTick).
    /// </summary>
    public sealed class Effects
    {
        // penalties and buffs that last [value, rounds]
        public Timed? Hit, Weak, Def, Dot, DefUp, HitUp, DmgUp, MoveUp, Move, Charm, Mark;
        /// <summary>Speed penalty for initiative: [amount, rounds]. Ticks at the round start.</summary>
        public Timed? Slow;
        public int Root, Stun, Thorns, ThornsN, MoveNow, Lucky, Talk;
        public List<DiceSpec> HeldDice; public int HeldRounds;
        public List<DiceSpec> BarbsDice; public int BarbsRounds;
        public bool Last, Exposed, Guard, Curse, Bless, Fumble, Winded, Keen, Rally, Light;
        /// <summary>Bout-long: Twisted Ankle (Move -2), Fleet Foot (Move +2), Far Sight (ranges +2).</summary>
        public int Ankle, Fleet, Far;
    }

    public sealed class Unit
    {
        public string Id, Team, Name, Role, Lifeform, Branch, Weapon, Color;
        public KeeperSpec Spec;
        public Hex Pos;
        public bool Alive = true;
        /// <summary>"ko" when brought to 0 Life, "talk" when talked down.</summary>
        public string Out;
        public int Life, Max, Def, WeaponRange, RoleDamage;
        /// <summary>The weapon's damage dice (u.wDice; Rotfang's Rotting Bite is 2d6). Null is the usual 1d6.</summary>
        public List<DiceSpec> WeaponDice;
        public Stat Main;
        public StatBlock St;
        public AbilityData[] Abilities;
        /// <summary>Rounds left before each ability is ready again.</summary>
        public int[] Cooldown;
        public Effects Fx = new Effects();
        public int Actions;
        public bool FreeMove, AbilityUsed, Spent;
        /// <summary>A boss (Rotfang): rolls no Calamities or Enhancements (N8, Nov 24).</summary>
        public bool Boss;
        /// <summary>Gremlins, Rotfang and the red cloaks: they feel no Fear (fears() in the prototypes).</summary>
        public bool Monster;
        /// <summary>The Fear meter, 0 to 10 (N8, Dec 3): see <see cref="Bout.AddFear"/>.</summary>
        public int Fear;
        public Unit LastHitBy;

        public override string ToString() => Name;
    }
}
