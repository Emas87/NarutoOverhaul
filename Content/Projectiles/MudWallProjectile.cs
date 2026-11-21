using NarutoOverhaul.Content.Projectiles.Bursts;
using Terraria;
using Terraria.ID;

namespace NarutoOverhaul.Content.Projectiles
{
	// Earth Style: Mud Wall - a short wall of mud that erupts in front of the caster and destroys
	// hostile projectiles that hit it for a few seconds. The first defensive Ninjutsu in the mod.
	public class MudWallProjectile : TilePillarProjectile
	{
		protected override int TileType => TileID.Mud;

		protected override int WidthTiles => 2;

		protected override int HeightTiles => 6;

		protected override int RiseTicks => 10;

		protected override int LifetimeTicks => 240;

		protected override void PillarAI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Common.VFX.ChakraVFX.SpawnBurstEffect<EarthBurstProjectile>(Projectile.Bottom, 2.5f);
			}

			// Hostile projectiles belong to the server, so only the server (or single-player) may
			// kill them - a client-side Kill() would just desync.
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				return;
			}

			foreach (Projectile other in Main.ActiveProjectiles)
			{
				if (other.hostile && !other.friendly && other.damage > 0 && other.Hitbox.Intersects(Projectile.Hitbox))
				{
					Common.VFX.ChakraVFX.SpawnBurstEffect<EarthBurstProjectile>(other.Center, 1.2f);
					other.Kill();
				}
			}
		}
	}
}
