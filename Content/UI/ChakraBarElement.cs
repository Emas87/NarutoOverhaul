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
	// Framed bar art: Content/UI/ChakraBarFrame.png (150x20 frame + dark well) with Content/UI/ChakraBarFill.png
	// (144x14 blue fill) drawn inside it, cropped to the current Chakra fraction.
	public class ChakraBarElement : UIElement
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

			ChakraPlayer chakraPlayer = Main.LocalPlayer.GetModPlayer<ChakraPlayer>();

			CalculatedStyle dimensions = GetDimensions();
			var backgroundRect = new Rectangle((int)dimensions.X, (int)dimensions.Y, (int)dimensions.Width, (int)dimensions.Height);

			frameTexture ??= ModContent.Request<Texture2D>("NarutoOverhaul/Content/UI/ChakraBarFrame", AssetRequestMode.ImmediateLoad);
			fillTexture ??= ModContent.Request<Texture2D>("NarutoOverhaul/Content/UI/ChakraBarFill", AssetRequestMode.ImmediateLoad);

			spriteBatch.Draw(frameTexture.Value, backgroundRect, Color.White);

			float fillPercent = chakraPlayer.MaxChakra > 0f ? chakraPlayer.Chakra / chakraPlayer.MaxChakra : 0f;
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

			string text = $"{(int)chakraPlayer.Chakra}/{(int)chakraPlayer.MaxChakra}";
			Vector2 center = new Vector2(backgroundRect.X + (backgroundRect.Width / 2f), backgroundRect.Y + (backgroundRect.Height / 2f));
			Utils.DrawBorderString(spriteBatch, text, center, Color.White, 0.8f, 0.5f, 0.5f);
		}
	}
}
