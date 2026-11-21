using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NarutoOverhaul.Common.Players;
using NarutoOverhaul.Common.Systems;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace NarutoOverhaul.Common.PlayerDrawLayers
{
	// Per-form animated aura drawn behind the player while a TransformationForm is active. Each form
	// has its own 4-frame vertical strip in Content/PlayerAuras/<FormName>Aura.png (96x108 per
	// frame, a hollow envelope so the player stays readable in the middle), looked up by the form's
	// class name minus its "Form" suffix - adding a new form only needs a matching PNG, no code here.
	//
	// This is the "static aura anchored to the player" scope from ART_NEEDED.md (option 2), not a
	// full equip-layer overlay that follows individual body frames.
	public class TransformationAuraDrawLayer : PlayerDrawLayer
	{
		private const int FrameCount = 4;
		private const int FrameWidth = 96;
		private const int FrameHeight = 108;
		private const int TicksPerFrame = 6;
		private const float AuraOpacity = 0.9f;

		// Index-aligned with TransformationSystem.RegisteredForms; filled lazily because that list
		// is only populated in PostSetupContent, after this layer has already loaded.
		private static Asset<Texture2D>[] auraTextures;

		public override Position GetDefaultPosition() => global::Terraria.DataStructures.PlayerDrawLayers.BeforeFirstVanillaLayer;

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
		{
			// shadow != 0 means this is an afterimage copy of the player - drawing the aura on each
			// one would stack several opaque auras on top of each other.
			return drawInfo.shadow == 0f
				&& !drawInfo.drawPlayer.dead
				&& drawInfo.drawPlayer.GetModPlayer<TransformationPlayer>().ActiveFormIndex != -1;
		}

		public override void Unload()
		{
			auraTextures = null;
		}

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			Player player = drawInfo.drawPlayer;
			int formIndex = player.GetModPlayer<TransformationPlayer>().ActiveFormIndex;

			if (formIndex < 0 || formIndex >= TransformationSystem.RegisteredForms.Count)
			{
				return;
			}

			Texture2D texture = GetAuraTexture(formIndex);

			if (texture == null)
			{
				return;
			}

			int frame = (int)(Main.GameUpdateCount / TicksPerFrame % FrameCount);
			var sourceRect = new Rectangle(0, frame * FrameHeight, FrameWidth, FrameHeight);

			Vector2 position = drawInfo.Position
				+ new Vector2(player.width / 2f, player.height / 2f + player.gfxOffY)
				- Main.screenPosition;
			position = new Vector2((int)position.X, (int)position.Y);

			var auraDrawData = new DrawData(
				texture,
				position,
				sourceRect,
				Color.White * AuraOpacity,
				0f,
				new Vector2(FrameWidth / 2f, FrameHeight / 2f),
				1f,
				player.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally,
				0);

			drawInfo.DrawDataCache.Add(auraDrawData);
		}

		private static Texture2D GetAuraTexture(int formIndex)
		{
			if (auraTextures == null || auraTextures.Length != TransformationSystem.RegisteredForms.Count)
			{
				auraTextures = new Asset<Texture2D>[TransformationSystem.RegisteredForms.Count];
			}

			if (auraTextures[formIndex] == null)
			{
				string formName = TransformationSystem.RegisteredForms[formIndex].GetType().Name;

				if (formName.EndsWith("Form"))
				{
					formName = formName.Substring(0, formName.Length - "Form".Length);
				}

				string path = $"NarutoOverhaul/Content/PlayerAuras/{formName}Aura";

				if (!ModContent.HasAsset(path))
				{
					return null;
				}

				auraTextures[formIndex] = ModContent.Request<Texture2D>(path);
			}

			return auraTextures[formIndex].IsLoaded ? auraTextures[formIndex].Value : null;
		}
	}
}
