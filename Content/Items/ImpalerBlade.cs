using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ImpalerMod.Content.Projectiles;
using ImpalerMod.Players;

namespace ImpalerMod.Content.Items
{
    public class ImpalerBlade : ModItem
    {
        private const float SkillRange = 850f; // jarak "musuh di dekat" (piksel)

        public override void SetDefaults() {
            Item.damage = 1900;
            Item.DamageType = DamageClass.Melee;
            Item.width = 160;
            Item.height = 170;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6f;
            Item.value = Item.sellPrice(gold: 25);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<ImpalerSlash>();
            Item.shootSpeed = 18f;
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player) {
            if (player.altFunctionUse == 2) {
                Item.useTime = 50;
                Item.useAnimation = 50;
                Item.UseSound = SoundID.Item71;
            }
            else {
                Item.useTime = 20;
                Item.useAnimation = 20;
                Item.UseSound = SoundID.Item1;
            }
            return true;
        }

        private static void Popup(Player player, string text) =>
            CombatText.NewText(player.Hitbox, new Color(255, 80, 100), text, true);

        private static List<NPC> Targets(Player player, float range) {
            var list = new List<NPC>();
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (n.active && !n.friendly && !n.dontTakeDamage && n.CanBeChasedBy() && Vector2.Distance(n.Center, player.Center) <= range)
                    list.Add(n);
            }
            return list.OrderBy(n => Vector2.Distance(n.Center, player.Center)).ToList();
        }

        // ===== Klik kiri: kombo 5 serangan =====
        // 1-3: slash homing | 4: kipas 3 slash | 5: Crimson Dash (menerjang ke arah kursor)
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            if (player.altFunctionUse == 2)
                return false;

            var mp = player.GetModPlayer<ImpalerPlayer>();
            int step = mp.slashCounter % 5;
            mp.slashCounter++;
            Vector2 dir = velocity.SafeNormalize(Vector2.UnitX);
            Vector2 start = player.Center + dir * 36f;

            if (step == 4) {
                SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Quake") { Volume = 0.6f, Pitch = 0.3f }, player.Center);
                Popup(player, "Crimson Dash!");
                ImpalerShake.Add(7f);
                mp.StartDash(dir);
                Projectile.NewProjectile(source, player.Center, Vector2.Zero, ModContent.ProjectileType<ImpalerDashSlash>(),
                    (int)(damage * 1.5f), knockback * 2f, player.whoAmI, dir.ToRotation());
                return false;
            }

            SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Slash") { Volume = 0.8f, PitchVariance = 0.15f }, player.Center);
            if (step == 3) {
                for (int k = -1; k <= 1; k++)
                    Projectile.NewProjectile(source, start, dir.RotatedBy(k * 0.3f) * Item.shootSpeed, type, damage, knockback, player.whoAmI);
            }
            else {
                Projectile.NewProjectile(source, start, dir * Item.shootSpeed, type, damage, knockback, player.whoAmI);
            }
            return false;
        }

        // ===== Klik kanan: skill bergantian =====
        // Rift Impale -> Blood Eruption -> Phantom Barrage
        public override bool? UseItem(Player player) {
            if (player.altFunctionUse != 2 || Main.myPlayer != player.whoAmI)
                return null;

            var mp = player.GetModPlayer<ImpalerPlayer>();
            int skill = mp.rightSkill % 3;
            mp.rightSkill++;
            int damage = player.GetWeaponDamage(Item);
            List<NPC> targets = Targets(player, SkillRange);
            IEntitySource src = player.GetSource_ItemUse(Item);

            if (skill == 0) {
                Popup(player, "Rift Impale!");
                foreach (NPC npc in targets) {
                    Vector2 away = (npc.Center - player.Center).SafeNormalize(Vector2.UnitX);
                    float offset = Math.Max(npc.width, npc.height) * 0.5f + 70f;
                    Projectile.NewProjectile(src, npc.Center + away * offset, Vector2.Zero,
                        ModContent.ProjectileType<ImpalerRift>(), damage * 2, Item.knockBack * 1.5f, player.whoAmI, npc.whoAmI);
                }
            }
            else if (skill == 1) {
                Popup(player, "Blood Eruption!");
                int type = ModContent.ProjectileType<ImpalerEruption>();
                if (targets.Count > 0) {
                    foreach (NPC npc in targets)
                        Projectile.NewProjectile(src, new Vector2(npc.Center.X, npc.Bottom.Y - 110f), Vector2.Zero, type, (int)(damage * 1.6f), Item.knockBack * 2f, player.whoAmI);
                }
                else {
                    Vector2 dir = (Main.MouseWorld - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
                    for (int i = 1; i <= 6; i++)
                        Projectile.NewProjectile(src, new Vector2(player.Center.X + dir.X * i * 120f, player.Bottom.Y - 110f), Vector2.Zero, type, (int)(damage * 1.6f), Item.knockBack * 2f, player.whoAmI, 0f, i * 3f);
                }
            }
            else {
                Popup(player, "Phantom Barrage!");
                int type = ModContent.ProjectileType<ImpalerPhantom>();
                for (int i = 0; i < 10; i++) {
                    Vector2 tgt = targets.Count > 0 ? targets[i % targets.Count].Center : Main.MouseWorld;
                    Vector2 from = tgt + new Vector2(Main.rand.Next(-380, 381), -650f - Main.rand.Next(0, 150));
                    Vector2 vel = (tgt - from).SafeNormalize(Vector2.UnitY) * 36f;
                    Projectile.NewProjectile(src, from, vel, type, damage, Item.knockBack, player.whoAmI, 0f, i * 4f);
                }
            }
            return true;
        }

        // ===== efek =====
        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustDirect(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.RedTorch, 0f, 0f, 100, default, 1.8f);
                d.noGravity = true;
                d.velocity *= 1.4f;
            }
            if (Main.rand.NextBool(3)) {
                Dust s = Dust.NewDustDirect(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.Smoke, 0f, 0f, 200, Color.Black, 1.6f);
                s.noGravity = true;
            }
        }

        public override void HoldItem(Player player) {
            Lighting.AddLight(player.Center, 0.5f, 0.08f, 0.15f);
            if (Main.rand.NextBool(8)) {
                Vector2 pos = player.Center + new Vector2(player.direction * 50f, -20f) + Main.rand.NextVector2Circular(30f, 40f);
                Dust d = Dust.NewDustPerfect(pos, DustID.RedTorch, new Vector2(0f, -1.2f), 100, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone) {
            for (int i = 0; i < 8; i++) {
                Dust d = Dust.NewDustDirect(target.position, target.width, target.height, DustID.RedTorch, 0f, 0f, 100, default, 1.6f);
                d.noGravity = true;
                d.velocity = Main.rand.NextVector2Circular(6f, 6f);
            }
            if (player.whoAmI == Main.myPlayer) {
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, player.whoAmI, 0.7f);
                if (hit.Crit) {
                    SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Impact") { Volume = 0.8f, PitchVariance = 0.15f }, target.Center);
                    Projectile.NewProjectile(player.GetSource_ItemUse(Item), target.Center, Vector2.Zero, ModContent.ProjectileType<ImpalerShards>(), 0, 0f, player.whoAmI, 1.1f);
                }
            }
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.DirtBlock, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}
