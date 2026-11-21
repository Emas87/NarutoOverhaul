using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Projectiles;
using Terraria;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Projectiles
{
	// Invisible controller for Wood Style: Deep Forest Emergence: marches forward from the caster
	// along the ground, raising one DeepForestSpikeProjectile every few ticks. ai[0] = facing
	// direction (+1/-1), set at spawn.
	public class DeepForestProjectile : ModProjectile
	{
		public override string Texture => "NarutoOverhaul/Content/Projectiles/TaijutsuKickBlank";

		private const int SpikeCount = 9;
		private const int TicksBetweenSpikes = 5;
		private const float FirstSpikeDistance = 40f;
		private const float SpikeSpacing = 26f;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.aiStyle = -1;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.timeLeft = SpikeCount * TicksBetweenSpikes + 1;
		}

		public override bool? CanDamage() => false;

		public override void AI()
		{
			int elapsed = (int)Projectile.localAI[0]++;

			// Only the caster's client spawns the spikes; they sync to everyone else as normal
			// projectiles.
			if (Projectile.owner != Main.myPlayer || elapsed % TicksBetweenSpikes != 0)
			{
				return;
			}

			int index = elapsed / TicksBetweenSpikes;
			if (index >= SpikeCount)
			{
				return;
			}

			float direction = Projectile.ai[0] == 0f ? 1f : Projectile.ai[0];
			float x = Projectile.Center.X + direction * (FirstSpikeDistance + index * SpikeSpacing);
			float groundY = GroundFinder.FindGroundY(new Vector2(x, Projectile.Center.Y));

			Projectile.NewProjectile(
				Projectile.GetSource_FromThis(),
				new Vector2(x, groundY - 1f),
				Vector2.Zero,
				ModContent.ProjectileType<DeepForestSpikeProjectile>(),
				Projectile.damage,
				Projectile.knockBack,
				Projectile.owner);
		}
	}
}
