using Terraria.ModLoader;

namespace NarutoOverhaul.Common.Players
{
	// Hidden Mist's stealth effect. HiddenMistProjectile refreshes MistTicks every tick the caster
	// stands inside the mist; it's applied here in PostUpdateEquips because player.aggro is reset in
	// ResetEffects and read by NPC targeting before projectiles update - setting it straight from
	// the projectile's AI would be wiped before any NPC saw it.
	public class HiddenMistPlayer : ModPlayer
	{
		private const int MistAggro = 1200; // well past GenjutsuVeilItem's -400, it's a full smokescreen

		public int MistTicks;

		public override void PostUpdateEquips()
		{
			if (MistTicks <= 0)
			{
				return;
			}

			MistTicks--;
			Player.aggro -= MistAggro;
		}
	}
}
