using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ImpalerMod.Menu;

namespace ImpalerMod.Content.Items
{
    // Pakai item ini untuk membuka/menutup Impaler Menu (OP menu)
    public class ImpalerMenu : ModItem
    {
        public override void SetDefaults() {
            Item.width = 40;
            Item.height = 40;
            Item.maxStack = 1;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.rare = ItemRarityID.Red;
        }

        public override bool? UseItem(Player player) {
            if (player.whoAmI == Main.myPlayer && !Main.dedServ)
                ModContent.GetInstance<ImpalerMenuSystem>().Toggle();
            return true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.DirtBlock, 1)
                .Register();
        }
    }
}
