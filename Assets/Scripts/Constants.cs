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
	}
}
