using UnityEngine;
using System.Collections;

namespace Assets.Scripts
{
	public static class Constants
	{
        // The default value to reset initiative to
        public static readonly int BaseInitiative = 50;

        // The next-turn initiative after using a double action
        public static readonly int ExhaustedInitiative = 100;

        // Damage multipliers for the archetype combat triangle (see CombatTriangle)
        public static readonly float StrongMatchupDamageFactor = 1.25f;
        public static readonly float WeakMatchupDamageFactor = 0.75f;
	}
}
