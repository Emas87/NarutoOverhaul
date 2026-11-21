using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NarutoOverhaul.Common.Players;
using NarutoOverhaul.Common.Systems;
using Terraria;
using ReLogic.Content;
using Terraria.ModLoader;
using Terraria.UI;

namespace NarutoOverhaul.Content.UI
{
	// Same technique as ChakraBarElement with gold art (Content/UI/StaminaBarFrame.png +
	// StaminaBarFill.png) so it reads as a distinct resource from the blue Chakra bar.
	public class StaminaBarElement : UIElement
	{
		// Inset of the fill texture inside the frame texture (frame is 150x20, fill is 144x14).
		private const int FillInset = 3;

		private static Asset<Texture2D> frameTexture;
		private static Asset<Texture2D> fillTexture;

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			if (!ModContent.GetInstance<NarutoOverhaulConfig>().ShowResourceBars)
			{
				return;
			}

			StaminaPlayer staminaPlayer = Main.LocalPlayer.GetModPlayer<StaminaPlayer>();

			CalculatedStyle dimensions = GetDimensions();
			var backgroundRect = new Rectangle((int)dimensions.X, (int)dimensions.Y, (int)dimensions.Width, (int)dimensions.Height);

			frameTexture ??= ModContent.Request<Texture2D>("NarutoOverhaul/Content/UI/StaminaBarFrame", AssetRequestMode.ImmediateLoad);
			fillTexture ??= ModContent.Request<Texture2D>("NarutoOverhaul/Content/UI/StaminaBarFill", AssetRequestMode.ImmediateLoad);

			spriteBatch.Draw(frameTexture.Value, backgroundRect, Color.White);

			float fillPercent = staminaPlayer.MaxStamina > 0f ? staminaPlayer.Stamina / staminaPlayer.MaxStamina : 0f;
			fillPercent = MathHelper.Clamp(fillPercent, 0f, 1f);

			// Crop the fill texture by the same fraction it's drawn at, so its shine/streak detail is
			// revealed left to right as the bar fills instead of being squashed horizontally.
			int fillSourceWidth = (int)(fillTexture.Value.Width * fillPercent);
			var fillSource = new Rectangle(0, 0, fillSourceWidth, fillTexture.Value.Height);
			var fillRect = new Rectangle(
				backgroundRect.X + FillInset,
				backgroundRect.Y + FillInset,
				(int)((backgroundRect.Width - (FillInset * 2)) * fillPercent),
				backgroundRect.Height - (FillInset * 2));

			spriteBatch.Draw(fillTexture.Value, fillRect, fillSource, Color.White);

			string text = $"{(int)staminaPlayer.Stamina}/{(int)staminaPlayer.MaxStamina}";
			Vector2 center = new Vector2(backgroundRect.X + (backgroundRect.Width / 2f), backgroundRect.Y + (backgroundRect.Height / 2f));
			Utils.DrawBorderString(spriteBatch, text, center, Color.White, 0.8f, 0.5f, 0.5f);
		}
	}
}
