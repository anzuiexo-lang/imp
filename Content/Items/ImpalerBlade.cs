using System;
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
        private const float ImpaleRange = 800f; // jarak "musuh di dekat" (piksel)

        public override void SetDefaults() {
            Item.damage = 1900;
            Item.DamageType = DamageClass.Melee;
            Item.width = 112;
            Item.height = 112;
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

        // Klik kiri: slash melesat ke arah kursor dan otomatis mengejar musuh.
        // Setiap tembakan ke-4 melepaskan 3 slash sekaligus (kipas).
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            if (player.altFunctionUse == 2)
                return false;

            SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Slash") { Volume = 0.8f, PitchVariance = 0.15f }, player.Center);
            var mp = player.GetModPlayer<ImpalerPlayer>();
            mp.slashCounter++;
            Vector2 dir = velocity.SafeNormalize(Vector2.UnitX);
            Vector2 start = player.Center + dir * 36f;

            if (mp.slashCounter % 4 == 0) {
                for (int k = -1; k <= 1; k++)
                    Projectile.NewProjectile(source, start, dir.RotatedBy(k * 0.3f) * Item.shootSpeed, type, damage, knockback, player.whoAmI);
            }
            else {
                Projectile.NewProjectile(source, start, dir * Item.shootSpeed, type, damage, knockback, player.whoAmI);
            }
            return false;
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustDirect(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.RedTorch, 0f, 0f, 100, default, 1.6f);
                d.noGravity = true;
            }
        }

        // Klik kanan: tiap musuh di dekat kena tusukan dari portal di belakangnya (2x damage)
        public override bool? UseItem(Player player) {
            if (player.altFunctionUse != 2 || Main.myPlayer != player.whoAmI)
                return null;

            int damage = player.GetWeaponDamage(Item) * 2;
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC npc = Main.npc[i];
                if (!npc.active || npc.friendly || npc.dontTakeDamage || !npc.CanBeChasedBy())
                    continue;
                if (Vector2.Distance(npc.Center, player.Center) > ImpaleRange)
                    continue;

                Vector2 away = (npc.Center - player.Center).SafeNormalize(Vector2.UnitX);
                float offset = Math.Max(npc.width, npc.height) * 0.5f + 70f;
                Vector2 riftPos = npc.Center + away * offset;

                Projectile.NewProjectile(player.GetSource_ItemUse(Item), riftPos, Vector2.Zero,
                    ModContent.ProjectileType<ImpalerRift>(), damage, Item.knockBack * 1.5f, player.whoAmI, npc.whoAmI);
            }
            return true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.DirtBlock, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}
