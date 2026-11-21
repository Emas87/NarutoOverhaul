using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NarutoOverhaul.Common.Projectiles;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles.Bursts;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Projectiles
{
	// Wind Style: Rasenshuriken - a thrown Rasengan wrapped in wind blades. Flies straight until it
	// hits an enemy, a wall, or its range runs out, then detonates into a large sphere of wind that
	// shreds everything inside it several times. Reuses the Rasengan spin sheet (scaled up and
	// tinted) plus Wind bursts around the rim, so no new projectile art.
	public class RasenshurikenProjectile : ModProjectile
	{
		public override string Texture => "NarutoOverhaul/Content/Projectiles/RasenganProjectile";

		private const int FrameCount = 9;
		private const int FlightTicks = 50;
		private const int DetonationTicks = 36;
		private const int DetonationSize = 200;
		private const int DetonationHitCooldown = 6;

		private bool Detonating
		{
			get => Projectile.ai[0] == 1f;
			set => Projectile.ai[0] = value ? 1f : 0f;
		}

		private DelayedTileCollide delayedTileCollide = new(clearanceDistance: 32f);

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 30;
			Projectile.aiStyle = -1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Projectile.penetrate = -1;
			Projectile.timeLeft = FlightTicks + DetonationTicks;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = DetonationHitCooldown;
			Main.projFrames[Projectile.type] = FrameCount;
		}

		public override void AI()
		{
			Projectile.rotation += Detonating ? 0.6f : 0.45f;

			if (++Projectile.frameCounter >= 3)
			{
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % FrameCount;
			}

			if (!Detonating)
			{
				delayedTileCollide.Update(Projectile);

				if (Projectile.timeLeft <= DetonationTicks)
				{
					StartDetonation();
				}

				return;
			}

			// Resize here rather than only in StartDetonation so other clients, which learn about the
			// detonation through the synced ai[0], grow the hitbox too.
			if (Projectile.width != DetonationSize)
			{
				Projectile.Resize(DetonationSize, DetonationSize);
				Projectile.tileCollide = false;
				Projectile.velocity = Vector2.Zero;
				SoundEngine_PlayDetonation();
			}

			if (Projectile.timeLeft % 4 == 0)
			{
				Vector2 rim = Projectile.Center + Main.rand.NextVector2CircularEdge(DetonationSize / 2f, DetonationSize / 2f);
				Common.VFX.ChakraVFX.SpawnBurstEffect<WindBurstProjectile>(rim, 2.5f, Main.rand.NextFloat(MathHelper.TwoPi));
			}

			for (int i = 0; i < 3; i++)
			{
				Vector2 offset = Main.rand.NextVector2Circular(DetonationSize / 2f, DetonationSize / 2f);
				Dust dust = Dust.NewDustPerfect(Projectile.Center + offset, DustID.Cloud, offset.RotatedBy(MathHelper.PiOver2) * 0.05f, 120, Color.LightCyan, 1.2f);
				dust.noGravity = true;
			}
		}

		private void StartDetonation()
		{
			if (Detonating)
			{
				return;
			}

			Detonating = true;
			Projectile.timeLeft = DetonationTicks;
			Projectile.velocity = Vector2.Zero;
			Projectile.netUpdate = true;
		}

		private void SoundEngine_PlayDetonation()
		{
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item74, Projectile.Center);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			StartDetonation();
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			StartDetonation();
			return false;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Projectile.type].Value;
			Rectangle frame = texture.Frame(1, FrameCount, 0, Projectile.frame);
			Vector2 position = Projectile.Center - Main.screenPosition;
			Vector2 origin = frame.Size() / 2f;
			Color tint = new Color(190, 240, 255, 200);

			if (!Detonating)
			{
				// Core sphere plus a faster, larger, fainter copy as the wind-blade ring.
				Main.EntitySpriteDraw(texture, position, frame, tint * 0.6f, -Projectile.rotation * 1.5f, origin, 2.4f, SpriteEffects.None, 0);
				Main.EntitySpriteDraw(texture, position, frame, tint, Projectile.rotation, origin, 1.3f, SpriteEffects.None, 0);
				return false;
			}

			float progress = 1f - Projectile.timeLeft / (float)DetonationTicks;
			float scale = MathHelper.Lerp(2f, DetonationSize / (float)frame.Width, System.Math.Min(1f, progress * 3f));
			float opacity = progress > 0.7f ? (1f - progress) / 0.3f : 1f;

			Main.EntitySpriteDraw(texture, position, frame, tint * 0.45f * opacity, Projectile.rotation, origin, scale, SpriteEffects.None, 0);
			Main.EntitySpriteDraw(texture, position, frame, Color.White * 0.8f * opacity, -Projectile.rotation, origin, scale * 0.45f, SpriteEffects.None, 0);
			return false;
		}
	}
}
