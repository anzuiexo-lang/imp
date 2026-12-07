using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ImpalerMod.Players
{
    // Getar layar untuk skill dan hantaman besar
    public class ImpalerShake : ModSystem
    {
        public static float Amount;

        public static void Add(float amount) {
            Amount = Math.Max(Amount, amount);
        }

        // getar hanya kalau kejadiannya dekat pemain lokal
        public static void AddAt(Vector2 pos, float amount) {
            if (Main.dedServ)
                return;
            float d = Vector2.Distance(pos, Main.LocalPlayer.Center);
            if (d < 1400f)
                Add(amount * (1f - d / 1400f * 0.6f));
        }

        public override void ModifyScreenPosition() {
            if (Main.dedServ)
                return;
            if (Amount > 0.4f) {
                Main.screenPosition += Main.rand.NextVector2Circular(Amount, Amount);
                Amount *= 0.88f;
            }
            else {
                Amount = 0f;
            }
        }
    }
}
