using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NarutoOverhaul.Common.Projectiles;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles.Bursts;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Projectiles
{
	// Water Style: Water Shark Bomb - a fast, lightly homing water shark that bursts on impact and
	// splashes everything around it. Reuses the Water Dragon's swimming sheet at a smaller scale;
	// the quick, cheap counterpart to Water Dragon's slow piercing sweep.
	public class WaterSharkBombProjectile : ModProjectile
	{
		public override string Texture => "NarutoOverhaul/Content/Projectiles/WaterDragonProjectile";

		private const int FrameCount = 6;
		private const int TicksPerFrame = 5;
		private const float HomingRange = 360f;
		private const float HomingStrength = 0.06f;
		private const int SplashSize = 110;

		private DelayedTileCollide delayedTileCollide = new(clearanceDistance: 32f);

		public override void SetDefaults()
		{
			Projectile.width = 26;
			Projectile.height = 26;
			Projectile.scale = 0.55f;
			Projectile.aiStyle = -1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Projectile.penetrate = 1;
			Projectile.timeLeft = 120;
			Projectile.tileCollide = false;
			Main.projFrames[Projectile.type] = FrameCount;
		}

		public override void AI()
		{
			delayedTileCollide.Update(Projectile);

			NPC target = FindTarget();
			if (target != null)
			{
				float speed = Projectile.velocity.Length();
				Vector2 desired = Projectile.DirectionTo(target.Center) * speed;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, HomingStrength);
			}

			Projectile.rotation = Projectile.velocity.ToRotation();
			Projectile.spriteDirection = Projectile.velocity.X < 0f ? -1 : 1;

			if (++Projectile.frameCounter >= TicksPerFrame)
			{
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % FrameCount;
			}

			if (Main.rand.NextBool(3))
			{
				Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, Terraria.ID.DustID.Water, 0f, 0f, 100, default, 1.1f);
			}
		}

		private NPC FindTarget()
		{
			NPC best = null;
			float bestDistance = HomingRange;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy(Projectile))
				{
					continue;
				}

				float distance = Vector2.Distance(npc.Center, Projectile.Center);
				if (distance < bestDistance)
				{
					bestDistance = distance;
					best = npc;
				}
			}

			return best;
		}

		public override void OnKill(int timeLeft)
		{
			Common.VFX.ChakraVFX.SpawnBurstEffect<WaterBurstProjectile>(Projectile.Center, 3.5f);
			Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.Splash, Projectile.Center);

			// Splash damage: grow the hitbox and deal one more round of damage, the same way vanilla
			// explosives do in their Kill(). Owner-only so the splash isn't applied once per client.
			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.Resize(SplashSize, SplashSize);
				Projectile.penetrate = -1;
				Projectile.Damage();
			}
		}

		// The source sheet's 130x130 frames are far bigger than the hitbox; draw centered on the
		// frame like WaterDragonProjectile does, rotated toward travel.
		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Projectile.type].Value;
			Rectangle frame = texture.Frame(1, FrameCount, 0, Projectile.frame);
			SpriteEffects effects = Projectile.spriteDirection == -1 ? SpriteEffects.FlipVertically : SpriteEffects.None;

			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, frame, Projectile.GetAlpha(lightColor), Projectile.rotation, frame.Size() / 2f, Projectile.scale, effects, 0);

			return false;
		}
	}
}
