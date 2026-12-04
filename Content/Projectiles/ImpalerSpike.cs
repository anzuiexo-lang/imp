using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ImpalerMod.Content.Projectiles
{
    // Tusukan yang muncul di musuh. ai[0] = index NPC target.
    public class ImpalerSpike : ModProjectile
    {
        public override void SetDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 20;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1; // tiap musuh kena sekali
        }

        public override void AI() {
            int idx = (int)Projectile.ai[0];
            Player owner = Main.player[Projectile.owner];
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active) {
                NPC t = Main.npc[idx];
                Projectile.Center = t.Center;
                Projectile.rotation = (t.Center - owner.Center).ToRotation() + MathHelper.PiOver2;
            }
            if (Projectile.timeLeft % 3 == 0)
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Frost, 0f, 0f, 100, default, 1.4f);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height);
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(tex, pos, null, Color.White, Projectile.rotation, origin, 1.6f, SpriteEffects.None, 0);
            return false;
        }
    }
}
