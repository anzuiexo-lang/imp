using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ImpalerMod.Content.Items;
using ImpalerMod.Content.Projectiles;

namespace ImpalerMod.Players
{
    public class ImpalerPlayer : ModPlayer
    {
        public bool charmEquipped;
        public float critDamageBonus; // 1.7f = +170% crit damage
        public int slashCounter;      // hitung tembakan pedang (tiap ke-4 = 3 slash)

        public override void ResetEffects() {
            charmEquipped = false;
            critDamageBonus = 0f;
        }

        public override void PostUpdateEquips() {
            if (!charmEquipped)
                return;

            const float flySpeed = 12f;
            if (Player.controlJump) {
                Player.velocity.Y = -flySpeed;
            }
            else if (Player.controlDown) {
                Player.velocity.Y = flySpeed;
            }
            else if (Player.velocity.Y != 0f) {
                Player.velocity.Y *= 0.8f; // melayang
                if (System.Math.Abs(Player.velocity.Y) < 0.3f)
                    Player.velocity.Y = 0f;
            }
            Player.runAcceleration *= 2f;
            Player.fallStart = (int)(Player.position.Y / 16f);
            Player.noFallDmg = true;

            // jejak partikel saat melayang/terbang
            if (Main.rand.NextBool(3) && (Player.velocity.Length() > 2f || Player.controlJump)) {
                Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.PurpleTorch, 0f, 0f, 100, default, 1.3f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
            Lighting.AddLight(Player.Center, 0.4f, 0.2f, 0.7f);
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) {
            if (critDamageBonus > 0f)
                modifiers.CritDamage += critDamageBonus;
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) {
            if (critDamageBonus > 0f)
                modifiers.CritDamage += critDamageBonus;
        }

        // Lifesteal: serangan Impaler Blade menyembuhkan pemain
        private void LifeSteal(int damageDone) {
            int heal = System.Math.Min(damageDone / 150, 30);
            if (heal > 0 && Player.whoAmI == Main.myPlayer)
                Player.Heal(heal);
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) {
            if (item.type == ModContent.ItemType<ImpalerBlade>())
                LifeSteal(damageDone);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
            if (proj.type == ModContent.ProjectileType<ImpalerSlash>() || proj.type == ModContent.ProjectileType<ImpalerLance>())
                LifeSteal(damageDone);
        }
    }
}
