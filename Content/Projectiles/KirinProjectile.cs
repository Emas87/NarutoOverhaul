using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NarutoOverhaul.Common.Projectiles;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles.Bursts;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Projectiles
{
	// Kirin - a single colossal bolt of lightning called down onto the targeted spot. Short
	// telegraph (crackling sparks over the target), then a tall column strike that hits everything
	// in it once. The column is drawn by stretching the existing Lightning burst sheet, so no new
	// projectile art. Spawned at the cursor; snaps down to the ground under it.
	public class KirinProjectile : ModProjectile
	{
		public override string Texture => "NarutoOverhaul/Content/Projectiles/TaijutsuKickBlank";

		private const int TelegraphTicks = 40;
		private const int StrikeTicks = 18;
		private const int ColumnWidth = 96;
		private const int ColumnHeight = 640;

		private bool initialized;

		private int Age => TelegraphTicks + StrikeTicks - Projectile.timeLeft;

		private bool Striking => Age >= TelegraphTicks;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.aiStyle = -1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = TelegraphTicks + StrikeTicks;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1; // one hit per enemy
		}

		public override void AI()
		{
			if (!initialized)
			{
				initialized = true;
				float groundY = GroundFinder.FindGroundY(Projectile.Center, 40);
				Projectile.Resize(ColumnWidth, ColumnHeight);
				Projectile.Bottom = new Vector2(Projectile.Center.X, groundY);
				SoundEngine.PlaySound(SoundID.Item8, Projectile.Bottom);
			}

			Projectile.velocity = Vector2.Zero;

			if (!Striking)
			{
				// Telegraph: sparks gathering in the sky and on the ground at the impact point.
				Vector2 sky = new Vector2(Projectile.Center.X + Main.rand.NextFloat(-60f, 60f), Projectile.position.Y + Main.rand.NextFloat(0f, 60f));
				Dust.NewDustPerfect(sky, DustID.Electric, Main.rand.NextVector2Circular(1.5f, 1.5f), 0, default, 1.1f).noGravity = true;
				Dust.NewDustPerfect(Projectile.Bottom + new Vector2(Main.rand.NextFloat(-ColumnWidth / 2f, ColumnWidth / 2f), -4f), DustID.Electric, new Vector2(0f, -Main.rand.NextFloat(1f, 3f)), 0, default, 0.9f).noGravity = true;
				return;
			}

			if (Age == TelegraphTicks)
			{
				SoundEngine.PlaySound(SoundID.Item122, Projectile.Bottom);
				Common.VFX.ChakraVFX.SpawnBurstEffect<LightningBurstProjectile>(Projectile.Bottom - new Vector2(0f, 24f), 6f);
				Common.VFX.ChakraVFX.SpawnBurstEffect<ImpactBurstProjectile>(Projectile.Bottom - new Vector2(0f, 12f), 4f);

				if (!Main.dedServ && Main.LocalPlayer.Distance(Projectile.Bottom) < 1200f)
				{
					Main.instance.CameraModifiers.Add(new Terraria.Graphics.CameraModifiers.PunchCameraModifier(Projectile.Bottom, Vector2.UnitY, 12f, 8f, 20, 1200f, "Kirin"));
				}
			}

			Lighting.AddLight(Projectile.Bottom, 0.6f, 0.8f, 1.4f);

			for (int i = 0; i < 4; i++)
			{
				Vector2 spot = new Vector2(Projectile.Center.X + Main.rand.NextFloat(-ColumnWidth / 2f, ColumnWidth / 2f), Projectile.position.Y + Main.rand.NextFloat(ColumnHeight));
				Dust.NewDustPerfect(spot, DustID.Electric, Main.rand.NextVector2Circular(3f, 3f), 0, default, 1.3f).noGravity = true;
			}
		}

		public override bool? CanDamage() => Striking && Age < TelegraphTicks + 6 ? null : false;

		public override bool PreDraw(ref Color lightColor)
		{
			if (!Striking)
			{
				return false;
			}

			Texture2D texture = TextureAssets.Projectile[ModContent.ProjectileType<LightningBurstProjectile>()].Value;
			const int frames = 4;
			int frameHeight = texture.Height / frames;
			int strikeAge = Age - TelegraphTicks;
			Rectangle frame = new Rectangle(0, (strikeAge / 3 % frames) * frameHeight, texture.Width, frameHeight);

			float fade = 1f - strikeAge / (float)StrikeTicks;
			// Stretch one frame into the whole column: wide enough to read at a distance, and tall
			// enough to reach from the top of the hitbox down to the ground.
			Vector2 scale = new Vector2(ColumnWidth * (0.5f + 0.5f * fade) / texture.Width, ColumnHeight / (float)frameHeight);
			Vector2 origin = new Vector2(texture.Width / 2f, frameHeight);
			Vector2 position = Projectile.Bottom - Main.screenPosition;

			Main.EntitySpriteDraw(texture, position, frame, new Color(170, 210, 255, 0) * fade, 0f, origin, scale, SpriteEffects.None, 0);
			Main.EntitySpriteDraw(texture, position, frame, new Color(255, 255, 255, 0) * fade, 0f, origin, scale * new Vector2(0.4f, 1f), SpriteEffects.FlipHorizontally, 0);
			return false;
		}
	}
}
