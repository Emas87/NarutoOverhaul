using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NarutoOverhaul.Common.Systems;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Projectiles
{
	// A column of earth/wood that erupts out of the ground and stays for a while. Drawn from a vanilla
	// tile texture (mud, living wood, ...) rather than custom art, so it reads as "the ground itself
	// rose up" and needs no new sprite. Spawn with Projectile.Bottom on the ground surface (see
	// GroundFinder); the bottom stays pinned there while the hitbox grows upward.
	public abstract class TilePillarProjectile : ModProjectile
	{
		// Blank 2x2 texture - this projectile draws tiles in PreDraw instead.
		public override string Texture => "NarutoOverhaul/Content/Projectiles/TaijutsuKickBlank";

		protected abstract int TileType { get; }

		protected abstract int WidthTiles { get; }

		protected abstract int HeightTiles { get; }

		protected abstract int RiseTicks { get; }

		protected abstract int LifetimeTicks { get; }

		private const int FadeTicks = 20;

		private Vector2 anchorBottom;
		private bool anchored;

		private int Age => LifetimeTicks - Projectile.timeLeft;

		public override void SetDefaults()
		{
			Projectile.width = WidthTiles * 16;
			Projectile.height = 2;
			Projectile.aiStyle = -1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = LifetimeTicks;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1; // each pillar hits a given enemy once
		}

		public override void AI()
		{
			if (!anchored)
			{
				anchorBottom = Projectile.Bottom;
				anchored = true;
			}

			float riseProgress = MathHelper.Clamp(Age / (float)RiseTicks, 0f, 1f);
			int height = System.Math.Max(2, (int)(HeightTiles * 16 * riseProgress));

			if (Projectile.height != height)
			{
				Projectile.height = height;
			}

			Projectile.Bottom = anchorBottom;
			Projectile.velocity = Vector2.Zero;

			PillarAI();
		}

		protected virtual void PillarAI()
		{
		}

		// Damage only while erupting - a finished wall/spike is terrain, not a hazard.
		public override bool? CanDamage() => Age <= RiseTicks + 2 ? null : false;

		public override bool PreDraw(ref Color lightColor)
		{
			Main.instance.LoadTiles(TileType);
			Texture2D texture = TextureAssets.Tile[TileType].Value;

			float opacity = Projectile.timeLeft < FadeTicks ? Projectile.timeLeft / (float)FadeTicks : 1f;
			int visibleRows = (int)System.Math.Ceiling(Projectile.height / 16f);

			for (int row = 0; row < visibleRows; row++)
			{
				for (int col = 0; col < WidthTiles; col++)
				{
					// Standard tile-sheet frames: (18, 18) is a fully surrounded middle tile, (18, 0)
					// the same tile with an exposed top edge.
					// Cycling the three variants per column breaks up the repetition.
					bool isTop = row == visibleRows - 1;
					var source = new Rectangle(18 + (col % 3) * 18, isTop ? 0 : 18, 16, 16);

					var worldPos = new Vector2(Projectile.position.X + col * 16, anchorBottom.Y - (row + 1) * 16);
					Color light = Lighting.GetColor((int)(worldPos.X / 16f), (int)(worldPos.Y / 16f));

					Main.EntitySpriteDraw(texture, worldPos - Main.screenPosition, source, light * opacity, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0);
				}
			}

			return false;
		}
	}
}
