using Terraria;
using Terraria.ModLoader;

namespace ImpalerMod.Players
{
    public class ImpalerPlayer : ModPlayer
    {
        public bool charmEquipped;
        public float critDamageBonus; // 1.7f = +170% crit damage

        public override void ResetEffects() {
            charmEquipped = false;
            critDamageBonus = 0f;
        }

        public override void PostUpdateEquips() {
            if (!charmEquipped)
                return;

            const float flySpeed = 9f;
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
            Player.maxRunSpeed += 6f;
            Player.runAcceleration *= 2f;
            Player.fallStart = (int)(Player.position.Y / 16f);
            Player.noFallDmg = true;
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) {
            if (critDamageBonus > 0f)
                modifiers.CritDamage += critDamageBonus;
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) {
            if (critDamageBonus > 0f)
                modifiers.CritDamage += critDamageBonus;
        }
    }
}
