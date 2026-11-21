using NarutoOverhaul.Content.Projectiles.Bursts;
using Terraria.ID;

namespace NarutoOverhaul.Content.Projectiles
{
	// One living-wood spike of Wood Style: Deep Forest Emergence - spawned in a marching line by
	// DeepForestProjectile, each one bursting up under whatever is standing there.
	public class DeepForestSpikeProjectile : TilePillarProjectile
	{
		protected override int TileType => TileID.LivingWood;

		protected override int WidthTiles => 1;

		protected override int HeightTiles => 5;

		protected override int RiseTicks => 6;

		protected override int LifetimeTicks => 50;

		protected override void PillarAI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Common.VFX.ChakraVFX.SpawnBurstEffect<WoodBurstProjectile>(Projectile.Bottom, 2f);
			}
		}
	}
}
