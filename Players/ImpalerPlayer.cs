using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ImpalerMod.Content.Items;
using ImpalerMod.Content.Projectiles;

namespace ImpalerMod.Players
{
    public class ImpalerPlayer : ModPlayer
    {
        public const float FlySpeed = 13f;

        public bool charmEquipped;
        public bool wingsVisible;
        public float critDamageBonus; // 1.7f = +170% crit damage
        public int slashCounter;      // hitung tembakan pedang (tiap ke-4 = 3 slash)

        // Pengaturan dari Impaler Menu (tersimpan bersama karakter)
        public int lifeBonus, manaBonus, damageBonus, critBonus, reductionBonus, speedBonus, minionBonus, miningBonus;
        public bool godMode, infMana, infAmmo;
        private bool menuGiven;

        public override void ResetEffects() {
            charmEquipped = false;
            wingsVisible = false;
            critDamageBonus = 0f;
        }

        public override void SaveData(TagCompound tag) {
            tag["lifeBonus"] = lifeBonus;
            tag["manaBonus"] = manaBonus;
            tag["damageBonus"] = damageBonus;
            tag["critBonus"] = critBonus;
            tag["reductionBonus"] = reductionBonus;
            tag["speedBonus"] = speedBonus;
            tag["minionBonus"] = minionBonus;
            tag["miningBonus"] = miningBonus;
            tag["godMode"] = godMode;
            tag["infMana"] = infMana;
            tag["infAmmo"] = infAmmo;
        }

        public override void LoadData(TagCompound tag) {
            lifeBonus = tag.GetInt("lifeBonus");
            manaBonus = tag.GetInt("manaBonus");
            damageBonus = tag.GetInt("damageBonus");
            critBonus = tag.GetInt("critBonus");
            reductionBonus = tag.GetInt("reductionBonus");
            speedBonus = tag.GetInt("speedBonus");
            minionBonus = tag.GetInt("minionBonus");
            miningBonus = tag.GetInt("miningBonus");
            godMode = tag.GetBool("godMode");
            infMana = tag.GetBool("infMana");
            infAmmo = tag.GetBool("infAmmo");
        }

        // Kecepatan lari/terbang horizontal disamakan dengan kecepatan naik/turun
        public override void PostUpdateRunSpeeds() {
            if (!charmEquipped)
                return;
            Player.maxRunSpeed = System.Math.Max(Player.maxRunSpeed, FlySpeed);
            Player.accRunSpeed = System.Math.Max(Player.accRunSpeed, FlySpeed);
            Player.runAcceleration = System.Math.Max(Player.runAcceleration, 0.9f);
            Player.runSlowdown = System.Math.Max(Player.runSlowdown, 0.6f);
        }

        public override void PostUpdateEquips() {
            // stat dari Impaler Menu
            Player.statLifeMax2 += lifeBonus;
            Player.statManaMax2 += manaBonus;
            Player.GetDamage(DamageClass.Generic) += damageBonus / 100f;
            Player.GetCritChance(DamageClass.Generic) += critBonus;
            Player.endurance = System.Math.Min(Player.endurance + reductionBonus / 100f, 0.9f);
            Player.moveSpeed += speedBonus / 100f;
            Player.maxMinions += minionBonus;
            if (miningBonus > 0)
                Player.pickSpeed /= 1f + miningBonus / 100f;

            if (!charmEquipped)
                return;

            if (Player.controlJump) {
                Player.velocity.Y = -FlySpeed;
            }
            else if (Player.controlDown) {
                Player.velocity.Y = FlySpeed;
            }
            else if (Player.velocity.Y != 0f) {
                Player.velocity.Y *= 0.8f; // melayang
                if (System.Math.Abs(Player.velocity.Y) < 0.3f)
                    Player.velocity.Y = 0f;
            }
            Player.fallStart = (int)(Player.position.Y / 16f);
            Player.noFallDmg = true;

            // jejak partikel saat melayang/terbang
            if (Main.rand.NextBool(3) && (Player.velocity.Length() > 2f || Player.controlJump)) {
                Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.RedTorch, 0f, 0f, 100, default, 1.3f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
            Lighting.AddLight(Player.Center, 0.7f, 0.1f, 0.2f);
        }

        public override void PostUpdate() {
            if (godMode) {
                Player.statLife = Player.statLifeMax2;
                Player.immune = true;
                if (Player.immuneTime < 2)
                    Player.immuneTime = 2;
            }
            if (infMana)
                Player.statMana = Player.statManaMax2;

            // beri Impaler Menu sekali per sesi kalau belum punya
            if (!menuGiven && Player.whoAmI == Main.myPlayer && Main.GameUpdateCount > 120) {
                menuGiven = true;
                int type = ModContent.ItemType<ImpalerMenu>();
                if (!Player.HasItem(type))
                    Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), type);
            }
        }

        public override bool CanConsumeAmmo(Item weapon, Item ammo) => !infAmmo;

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
