using Microsoft.Xna.Framework;
using Terraria;

namespace NarutoOverhaul.Common.Projectiles
{
	// Finds the walkable surface under a world point, for jutsu that erupt out of the ground (Mud
	// Wall, Deep Forest) or strike down onto it (Kirin). Deterministic from the tile map alone, so
	// every client computes the same answer from the same spawn position without extra netcode.
	public static class GroundFinder
	{
		// Returns the world Y of the top edge of the first solid tile at or below `worldPos`, scanning
		// at most maxTiles down. If worldPos starts inside solid ground, scans upward instead to the
		// surface. Falls back to worldPos.Y when nothing is found (e.g. casting over a chasm).
		public static float FindGroundY(Vector2 worldPos, int maxTiles = 30)
		{
			int tileX = (int)(worldPos.X / 16f);
			int tileY = (int)(worldPos.Y / 16f);

			if (IsSolid(tileX, tileY))
			{
				for (int y = tileY; y > tileY - maxTiles && y > 1; y--)
				{
					if (!IsSolid(tileX, y - 1))
					{
						return y * 16f;
					}
				}

				return worldPos.Y;
			}

			for (int y = tileY; y < tileY + maxTiles && y < Main.maxTilesY - 1; y++)
			{
				if (IsSolid(tileX, y))
				{
					return y * 16f;
				}
			}

			return worldPos.Y;
		}

		private static bool IsSolid(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 1))
			{
				return false;
			}

			Tile tile = Framing.GetTileSafely(x, y);
			return tile.HasTile && !tile.IsActuated && (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType]);
		}
	}
}
