using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ImpalerMod.Content.Projectiles;

namespace ImpalerMod.Content.Items
{
    public class ImpalerBlade : ModItem
    {
        private const float ImpaleRange = 700f; // jarak "musuh di dekat" (piksel)

        public override void SetDefaults() {
            Item.damage = 1200;
            Item.DamageType = DamageClass.Melee;
            Item.width = 64;
            Item.height = 64;
            Item.useTime = 18;
            Item.useAnimation = 18;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6f;
            Item.value = Item.sellPrice(gold: 10);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player) {
            if (player.altFunctionUse == 2) {
                Item.useTime = 45;
                Item.useAnimation = 45;
                Item.UseSound = SoundID.Item71;
            }
            else {
                Item.useTime = 18;
                Item.useAnimation = 18;
                Item.UseSound = SoundID.Item1;
            }
            return true;
        }

        public override bool? UseItem(Player player) {
            if (player.altFunctionUse != 2 || Main.myPlayer != player.whoAmI)
                return null;

            int damage = player.GetWeaponDamage(Item);
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC npc = Main.npc[i];
                if (!npc.active || npc.friendly || npc.dontTakeDamage || !npc.CanBeChasedBy())
                    continue;
                if (Vector2.Distance(npc.Center, player.Center) > ImpaleRange)
                    continue;

                Projectile.NewProjectile(player.GetSource_ItemUse(Item), npc.Center, Vector2.Zero,
                    ModContent.ProjectileType<ImpalerSpike>(), damage, Item.knockBack * 1.5f, player.whoAmI, npc.whoAmI);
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
