using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Players;
using NarutoOverhaul.Content.Projectiles.Bursts;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Projectiles
{
	// Hidden Mist Jutsu - a thick mist bank at the cast spot. While the caster stands inside it,
	// enemies have a much harder time targeting them (see HiddenMistPlayer); non-boss enemies inside
	// it are left confused. Pure utility, no damage. Drawn entirely with Smoke bursts and dust.
	public class HiddenMistProjectile : ModProjectile
	{
		public override string Texture => "NarutoOverhaul/Content/Projectiles/TaijutsuKickBlank";

		public const float Radius = 170f;
		private const int LifetimeTicks = 8 * 60;
		private const int ConfuseTicks = 60;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.aiStyle = -1;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = LifetimeTicks;
		}

		public override bool? CanDamage() => false;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			Player owner = Main.player[Projectile.owner];
			if (owner.active && !owner.dead && owner.Distance(Projectile.Center) < Radius)
			{
				owner.GetModPlayer<HiddenMistPlayer>().MistTicks = 2;
			}

			// Cosmetic, every client: a constant churn of pale mist.
			for (int i = 0; i < 3; i++)
			{
				Vector2 spot = Projectile.Center + Main.rand.NextVector2Circular(Radius, Radius * 0.7f);
				Dust dust = Dust.NewDustPerfect(spot, DustID.Smoke, Main.rand.NextVector2Circular(0.6f, 0.3f), 160, new Color(220, 230, 240), Main.rand.NextFloat(1.2f, 2f));
				dust.noGravity = true;
			}

			if (Projectile.timeLeft % 8 == 0)
			{
				Vector2 spot = Projectile.Center + Main.rand.NextVector2Circular(Radius * 0.85f, Radius * 0.6f);
				Common.VFX.ChakraVFX.SpawnBurstEffect<SmokeBurstProjectile>(spot, Main.rand.NextFloat(2.5f, 3.5f));
			}

			// NPC debuffs are server-authoritative.
			if (Main.netMode == NetmodeID.MultiplayerClient || Projectile.timeLeft % 20 != 0)
			{
				return;
			}

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.friendly && !npc.boss && npc.Distance(Projectile.Center) < Radius)
				{
					npc.AddBuff(BuffID.Confused, ConfuseTicks);
				}
			}
		}
	}
}
