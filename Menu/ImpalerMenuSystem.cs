using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using ImpalerMod.Players;

namespace ImpalerMod.Menu
{
    public class ImpalerMenuSystem : ModSystem
    {
        internal UserInterface ui;
        internal ImpalerMenuState state;

        public override void Load() {
            if (Main.dedServ)
                return;
            ui = new UserInterface();
            state = new ImpalerMenuState();
        }

        public override void Unload() {
            ui = null;
            state = null;
            ImpalerMenuState.ResetCaches();
        }

        public void Toggle() {
            if (ui == null)
                return;
            if (ui.CurrentState == null) {
                ui.SetState(state);
                SoundEngine.PlaySound(SoundID.MenuOpen);
            }
            else {
                ui.SetState(null);
                SoundEngine.PlaySound(SoundID.MenuClose);
            }
        }

        public override void UpdateUI(GameTime gameTime) {
            if (ui?.CurrentState != null)
                ui.Update(gameTime);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
            int idx = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (idx == -1)
                return;
            layers.Insert(idx, new LegacyGameInterfaceLayer("ImpalerMod: Menu", delegate {
                if (ui?.CurrentState != null)
                    ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            }, InterfaceScaleType.UI));
        }
    }

    // ================= elemen UI buatan sendiri =================

    // Tombol bergradasi merah dengan efek hover/pilih dan suara klik
    internal class FancyButton : UIElement
    {
        public string Text;
        public float Scale;
        public bool Selected;
        public bool AlignLeft;

        public FancyButton(string text, Action click, float scale = 0.7f) {
            Text = text;
            Scale = scale;
            OnLeftClick += (evt, el) => {
                SoundEngine.PlaySound(SoundID.MenuTick);
                click();
            };
        }

        public void SetText(string text) => Text = text;

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Texture2D px = TextureAssets.MagicPixel.Value;
            bool hover = IsMouseHovering;

            Color top = Selected ? new Color(205, 38, 62) : hover ? new Color(120, 24, 44) : new Color(68, 13, 26);
            Color bot = Selected ? new Color(120, 14, 34) : hover ? new Color(76, 13, 30) : new Color(34, 6, 14);
            int half = r.Height / 2;
            sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, half), top);
            sb.Draw(px, new Rectangle(r.X, r.Y + half, r.Width, r.Height - half), bot);

            Color border = Selected ? new Color(255, 150, 165) : hover ? new Color(255, 110, 130) : new Color(185, 48, 68);
            sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, 1), border);
            sb.Draw(px, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), border * 0.7f);
            sb.Draw(px, new Rectangle(r.X, r.Y, 1, r.Height), border);
            sb.Draw(px, new Rectangle(r.Right - 1, r.Y, 1, r.Height), border * 0.7f);
            if (Selected)
                sb.Draw(px, new Rectangle(r.X + 2, r.Bottom - 3, r.Width - 4, 2), new Color(255, 200, 210) * 0.8f);

            if (string.IsNullOrEmpty(Text))
                return;
            Vector2 size = FontAssets.MouseText.Value.MeasureString(Text);
            float s = Scale;
            if (size.X * s > r.Width - 10)
                s = (r.Width - 10) / size.X;
            Color tc = Selected || hover ? Color.White : new Color(255, 220, 225);
            if (AlignLeft)
                Utils.DrawBorderString(sb, Text, new Vector2(r.X + 8, r.Center.Y + 1), tc, s, 0f, 0.5f);
            else
                Utils.DrawBorderString(sb, Text, new Vector2(r.Center.X, r.Center.Y + 1), tc, s, 0.5f, 0.5f);
        }
    }

    // Panel utama: latar gradasi, bara api melayang, bingkai bercahaya, judul dan lambang
    internal class FancyPanel : UIElement
    {
        private static float Hash(float v) {
            float s = (float)Math.Sin(v) * 43758.5453f;
            return s - (float)Math.Floor(s);
        }

        private static void Outline(SpriteBatch sb, Texture2D px, Rectangle r, int w, Color c) {
            sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, w), c);
            sb.Draw(px, new Rectangle(r.X, r.Bottom - w, r.Width, w), c);
            sb.Draw(px, new Rectangle(r.X, r.Y, w, r.Height), c);
            sb.Draw(px, new Rectangle(r.Right - w, r.Y, w, r.Height), c);
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Texture2D px = TextureAssets.MagicPixel.Value;
            float t = Main.GlobalTimeWrappedHourly * 60f;

            // latar gradasi
            const int strips = 18;
            for (int i = 0; i < strips; i++) {
                int y0 = r.Y + r.Height * i / strips;
                int y1 = r.Y + r.Height * (i + 1) / strips;
                Color c = Color.Lerp(new Color(52, 9, 19), new Color(13, 3, 8), i / (float)(strips - 1)) * 0.97f;
                sb.Draw(px, new Rectangle(r.X, y0, r.Width, y1 - y0 + 1), c);
            }

            // bara api melayang naik
            for (int i = 0; i < 30; i++) {
                float sp = 0.25f + Hash(i * 3.7f) * 0.7f;
                float x = r.X + Hash(i * 7.13f) * r.Width + (float)Math.Sin(t * 0.03f + i) * 6f;
                float y = r.Bottom - ((t * sp + Hash(i * 1.9f) * r.Height) % r.Height);
                float a = 0.22f + 0.28f * (float)Math.Sin(t * 0.06f + i * 1.7f);
                if (a > 0f)
                    sb.Draw(px, new Rectangle((int)x, (int)y, 2, 2), new Color(255, 80, 100) * a);
            }

            // bingkai bercahaya
            float pulse = 0.55f + 0.25f * (float)Math.Sin(t * 0.05f);
            Outline(sb, px, new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), 1, new Color(255, 40, 70) * (0.25f * pulse));
            Outline(sb, px, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), 1, new Color(255, 70, 95) * (0.5f * pulse));
            Outline(sb, px, r, 2, new Color(215, 45, 68));
            Outline(sb, px, new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8), 1, new Color(120, 20, 40) * 0.7f);
            // sudut berhias
            Color corner = new Color(255, 130, 150);
            foreach (Point p in new[] { new Point(r.X, r.Y), new Point(r.Right - 14, r.Y), new Point(r.X, r.Bottom - 14), new Point(r.Right - 14, r.Bottom - 14) }) {
                sb.Draw(px, new Rectangle(p.X, p.Y, 14, 2), corner);
                sb.Draw(px, new Rectangle(p.X, p.Y, 2, 14), corner);
                sb.Draw(px, new Rectangle(p.X + 12, p.Y, 2, 14), corner * 0.0f);
            }

            // judul + lambang
            Vector2 titlePos = new Vector2(r.Center.X, r.Y + 26);
            Utils.DrawBorderStringBig(sb, "IMPALER MENU", titlePos, new Color(255, 120, 140), 0.55f, 0.5f, 0.5f);
            Utils.DrawBorderString(sb, "Items  -  Spawner  -  Stats  -  World", new Vector2(r.Center.X, r.Y + 48), new Color(200, 110, 125), 0.55f, 0.5f, 0.5f);
            Texture2D emblem = ModContent.Request<Texture2D>("ImpalerMod/Content/Items/ImpalerCharm", AssetRequestMode.ImmediateLoad).Value;
            float bob = (float)Math.Sin(t * 0.05f) * 2f;
            Vector2 eo = emblem.Size() / 2f;
            sb.Draw(emblem, new Vector2(r.Center.X - 125, r.Y + 28 + bob), null, Color.White, 0f, eo, 0.95f, SpriteEffects.None, 0f);
            sb.Draw(emblem, new Vector2(r.Center.X + 125, r.Y + 28 + bob), null, Color.White, 0f, eo, 0.95f, SpriteEffects.FlipHorizontally, 0f);
        }
    }

    internal static class MenuUi
    {
        public static FancyButton Btn(string text, Action click, float scale = 0.7f) => new FancyButton(text, click, scale);

        public static void Place(UIElement parent, UIElement el, float leftPct, float topPx, float widthPct, float heightPx) {
            el.Left.Set(0f, leftPct);
            el.Top.Set(topPx, 0f);
            el.Width.Set(0f, widthPct);
            el.Height.Set(heightPx, 0f);
            parent.Append(el);
        }

        public static void Mark(List<FancyButton> list, int index) {
            for (int i = 0; i < list.Count; i++)
                list[i].Selected = i == index;
        }

        public static UIElement NewTab() {
            var c = new UIElement();
            c.Width.Set(0f, 1f);
            c.Height.Set(-84f, 1f);
            c.Top.Set(84f, 0f);
            return c;
        }

        public static void Say(string text) => Main.NewText(text, new Color(255, 130, 140));
    }

    // Kotak item di daftar item giver (border sesuai rarity)
    internal class ItemCell : UIElement
    {
        public readonly int ItemType;

        public ItemCell(int type, Action<int> onPick) {
            ItemType = type;
            Width.Set(46f, 0f);
            Height.Set(46f, 0f);
            OnLeftClick += (evt, el) => {
                SoundEngine.PlaySound(SoundID.Grab);
                onPick(type);
            };
        }

        protected override void DrawSelf(SpriteBatch sb) {
            CalculatedStyle dims = GetDimensions();
            Rectangle rect = dims.ToRectangle();
            Texture2D px = TextureAssets.MagicPixel.Value;
            Item sample = ContentSamples.ItemsByType[ItemType];
            Color rarity = ItemRarity.GetColor(sample.rare);
            bool hover = IsMouseHovering;

            sb.Draw(px, rect, new Color(26, 6, 12) * 0.92f);
            sb.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, rect.Height / 2), new Color(58, 12, 24) * (hover ? 0.9f : 0.5f));
            Color bc = rarity * (hover ? 1f : 0.6f);
            sb.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, 1), bc);
            sb.Draw(px, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), bc);
            sb.Draw(px, new Rectangle(rect.X, rect.Y, 1, rect.Height), bc);
            sb.Draw(px, new Rectangle(rect.Right - 1, rect.Y, 1, rect.Height), bc);
            if (hover) {
                sb.Draw(px, rect, new Color(255, 70, 90) * 0.18f);
                string mod = sample.ModItem?.Mod.Name;
                Main.hoverItemName = Lang.GetItemNameValue(ItemType) + (mod != null ? "  [" + mod + "]" : "");
            }

            Main.instance.LoadItem(ItemType);
            Texture2D tex = TextureAssets.Item[ItemType].Value;
            DrawAnimation anim = Main.itemAnimations[ItemType];
            Rectangle frame = anim != null ? anim.GetFrame(tex) : tex.Frame();
            float scale = Math.Min(1f, 36f / Math.Max(frame.Width, frame.Height)) * (hover ? 1.1f : 1f);
            sb.Draw(tex, dims.Center(), frame, Color.White, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
        }
    }

    // Tab daftar dengan: kategori, keyboard di layar (search), filter mod, jumlah, halaman
    internal class BrowserTab
    {
        public readonly UIElement Root;

        private readonly Func<List<int>> source;
        private readonly Func<int, string> nameOf;
        private readonly Func<int, string> modOf;
        private readonly Func<int, int, bool> catMatch;
        private readonly Func<int, UIElement> makeCell;
        private readonly string[] cats;
        private readonly int[] amounts;
        private readonly int cols, rowH, pageSize;

        private UIList list;
        private UIText pageText;
        private FancyButton searchBox, modBtn, modeBtn;
        private readonly List<FancyButton> catBtns = new List<FancyButton>();
        private readonly List<FancyButton> amountBtns = new List<FancyButton>();
        private List<string> mods = new List<string> { "All" };

        private int cat, page, amount, modIdx;
        private string query = "";
        private bool contains;

        public int Amount => amount;

        public BrowserTab(string[] cats, int[] amounts, int cols, int rowH, int pageSize,
            Func<List<int>> source, Func<int, string> nameOf, Func<int, string> modOf,
            Func<int, int, bool> catMatch, Func<int, UIElement> makeCell) {
            this.cats = cats;
            this.amounts = amounts;
            this.cols = cols;
            this.rowH = rowH;
            this.pageSize = pageSize;
            this.source = source;
            this.nameOf = nameOf;
            this.modOf = modOf;
            this.catMatch = catMatch;
            this.makeCell = makeCell;
            amount = amounts[0];
            Root = Build();
        }

        private UIElement Build() {
            UIElement c = MenuUi.NewTab();

            for (int i = 0; i < cats.Length; i++) {
                int idx = i;
                var b = MenuUi.Btn(cats[i], () => { cat = idx; page = 0; MenuUi.Mark(catBtns, idx); Refresh(); }, 0.65f);
                catBtns.Add(b);
                MenuUi.Place(c, b, i / (float)cats.Length, 0f, 1f / cats.Length - 0.006f, 30f);
            }
            MenuUi.Mark(catBtns, 0);

            string keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZ_<";
            for (int i = 0; i < keys.Length; i++) {
                char k = keys[i];
                string label = k == '_' ? "Spc" : k == '<' ? "Del" : k.ToString();
                var b = MenuUi.Btn(label, () => PressKey(k), 0.62f);
                MenuUi.Place(c, b, (i % 14) / 14f, 34f + (i / 14) * 30f, 1f / 14f - 0.004f, 28f);
            }

            searchBox = MenuUi.Btn("Search: |", () => { }, 0.7f);
            searchBox.AlignLeft = true;
            MenuUi.Place(c, searchBox, 0f, 98f, 0.5f, 28f);
            MenuUi.Place(c, MenuUi.Btn("Clear", () => { query = ""; page = 0; Refresh(); }, 0.65f), 0.52f, 98f, 0.2f, 28f);
            modeBtn = MenuUi.Btn("Starts with", () => { contains = !contains; page = 0; Refresh(); }, 0.6f);
            MenuUi.Place(c, modeBtn, 0.74f, 98f, 0.26f, 28f);

            MenuUi.Place(c, MenuUi.Btn("<", () => { modIdx--; page = 0; Refresh(); }, 0.8f), 0f, 130f, 0.1f, 28f);
            modBtn = MenuUi.Btn("Mod: All", () => { modIdx++; page = 0; Refresh(); }, 0.7f);
            MenuUi.Place(c, modBtn, 0.11f, 130f, 0.78f, 28f);
            MenuUi.Place(c, MenuUi.Btn(">", () => { modIdx++; page = 0; Refresh(); }, 0.8f), 0.9f, 130f, 0.1f, 28f);

            for (int i = 0; i < amounts.Length; i++) {
                int idx = i;
                var b = MenuUi.Btn("x" + amounts[i], () => { amount = amounts[idx]; MenuUi.Mark(amountBtns, idx); }, 0.65f);
                amountBtns.Add(b);
                MenuUi.Place(c, b, i * 0.125f, 162f, 0.12f, 28f);
            }
            MenuUi.Mark(amountBtns, 0);
            MenuUi.Place(c, MenuUi.Btn("<", () => { page--; Refresh(); }, 0.8f), 0.56f, 162f, 0.12f, 28f);
            pageText = new UIText("1/1", 0.8f);
            pageText.Left.Set(0f, 0.71f);
            pageText.Top.Set(168f, 0f);
            c.Append(pageText);
            MenuUi.Place(c, MenuUi.Btn(">", () => { page++; Refresh(); }, 0.8f), 0.86f, 162f, 0.12f, 28f);

            list = new UIList();
            list.ListPadding = 4f;
            list.ManualSortMethod = items => { };
            list.Left.Set(0f, 0f);
            list.Top.Set(196f, 0f);
            list.Width.Set(-28f, 1f);
            list.Height.Set(-196f, 1f);
            var sb = new UIScrollbar();
            sb.Left.Set(-22f, 1f);
            sb.Top.Set(200f, 0f);
            sb.Height.Set(-206f, 1f);
            sb.SetView(100f, 1000f);
            list.SetScrollbar(sb);
            c.Append(list);
            c.Append(sb);
            return c;
        }

        private void PressKey(char k) {
            if (k == '<') {
                if (query.Length > 0)
                    query = query.Substring(0, query.Length - 1);
            }
            else if (k == '_') {
                query += " ";
            }
            else {
                query += k;
            }
            page = 0;
            Refresh();
        }

        private bool NameMatches(int id) {
            if (query.Length == 0)
                return true;
            string n = nameOf(id);
            return contains
                ? n.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                : n.StartsWith(query, StringComparison.OrdinalIgnoreCase);
        }

        public void Refresh() {
            List<int> all = source();

            mods = new List<string> { "All" };
            mods.AddRange(all.Select(modOf).Distinct().OrderBy(m => m == "Vanilla" ? "" : m, StringComparer.OrdinalIgnoreCase));
            modIdx = ((modIdx % mods.Count) + mods.Count) % mods.Count;
            string mod = modIdx == 0 ? null : mods[modIdx];

            List<int> res = all.Where(id => (mod == null || modOf(id) == mod) && catMatch(cat, id) && NameMatches(id)).ToList();

            int pages = Math.Max(1, (res.Count + pageSize - 1) / pageSize);
            page = Math.Clamp(page, 0, pages - 1);

            list.Clear();
            UIElement row = null;
            int n = 0;
            foreach (int id in res.Skip(page * pageSize).Take(pageSize)) {
                if (n % cols == 0) {
                    row = new UIElement();
                    row.Width.Set(0f, 1f);
                    row.Height.Set(rowH, 0f);
                    list.Add(row);
                }
                UIElement cell = makeCell(id);
                cell.Left.Set(0f, (n % cols) / (float)cols);
                cell.Width.Set(-4f, 1f / cols);
                cell.Height.Set(rowH - 4f, 0f);
                row.Append(cell);
                n++;
            }

            pageText.SetText((page + 1) + "/" + pages);
            searchBox.SetText("Search: " + query + "|   (" + res.Count + ")");
            modBtn.SetText("Mod: " + (mod ?? "All"));
            modeBtn.SetText(contains ? "Contains" : "Starts with");
        }
    }

    internal class StatDef
    {
        public string Name;
        public Func<ImpalerPlayer, int> Get;
        public Action<ImpalerPlayer, int> Set;
        public int Step;
        public int Max;
    }

    internal class ImpalerMenuState : UIState
    {
        private static readonly int[] BossIds = { 50, 4, 13, 266, 222, 35, 668, 113, 657, 125, 134, 127, 262, 245, 370, 636, 439, 398 };
        private static List<int> allItems;
        private static List<int> allNpcs;

        private FancyPanel root;
        private readonly UIElement[] tabs = new UIElement[4];
        private readonly List<FancyButton> tabButtons = new List<FancyButton>();
        private int currentTab = -1;

        private BrowserTab itemsTab, mobsTab;
        private int statMult = 1;
        private readonly List<Action> refreshers = new List<Action>();

        private static ImpalerPlayer MP() => Main.LocalPlayer.GetModPlayer<ImpalerPlayer>();

        internal static void ResetCaches() {
            allItems = null;
            allNpcs = null;
        }

        public override void OnInitialize() {
            root = new FancyPanel();
            root.Width.Set(0f, 0.94f);
            root.Height.Set(0f, 0.84f);
            root.HAlign = 0.5f;
            root.VAlign = 0.5f;
            root.SetPadding(14f);
            Append(root);

            string[] names = { "Items", "Mobs/Boss", "Player", "World" };
            for (int i = 0; i < 4; i++) {
                int idx = i;
                var b = MenuUi.Btn(names[i], () => ShowTab(idx), 0.75f);
                tabButtons.Add(b);
                MenuUi.Place(root, b, i * 0.21f, 46f, 0.2f, 32f);
            }
            MenuUi.Place(root, MenuUi.Btn("Close", () => ModContent.GetInstance<ImpalerMenuSystem>().Toggle(), 0.7f), 0.86f, 46f, 0.14f, 32f);

            itemsTab = new BrowserTab(
                new[] { "All", "Weapon", "Armor", "Acc.", "Tool", "Ammo" },
                new[] { 1, 10, 100, 999 }, 8, 50, 80,
                GetAllItems, id => ContentSamples.ItemsByType[id].Name, ItemMod, ItemCat,
                id => new ItemCell(id, GiveItem));
            mobsTab = new BrowserTab(
                new[] { "Boss", "Hostile", "Town", "All" },
                new[] { 1, 5, 10, 25 }, 3, 34, 60,
                GetAllNpcs, id => Lang.GetNPCNameValue(id), NpcMod, NpcCat,
                id => {
                    int type = id;
                    return MenuUi.Btn(Lang.GetNPCNameValue(id), () => SpawnMob(type), 0.6f);
                });

            tabs[0] = itemsTab.Root;
            tabs[1] = mobsTab.Root;
            tabs[2] = BuildPlayerTab();
            tabs[3] = BuildWorldTab();
            ShowTab(0);
        }

        private void ShowTab(int i) {
            if (currentTab >= 0)
                root.RemoveChild(tabs[currentTab]);
            currentTab = i;
            root.Append(tabs[i]);
            MenuUi.Mark(tabButtons, i);
            if (i == 0) itemsTab.Refresh();
            else if (i == 1) mobsTab.Refresh();
            else if (i == 2) RefreshStats();
            Recalculate();
        }

        // ================= data item =================
        private static List<int> GetAllItems() {
            if (allItems != null)
                return allItems;
            var list = new List<int>();
            for (int t = 1; t < ItemLoader.ItemCount; t++) {
                if (!ContentSamples.ItemsByType.TryGetValue(t, out Item it))
                    continue;
                string n = it.Name;
                if (string.IsNullOrWhiteSpace(n) || n.StartsWith("Unloaded"))
                    continue;
                list.Add(t);
            }
            allItems = list.OrderBy(t => ContentSamples.ItemsByType[t].Name, StringComparer.OrdinalIgnoreCase).ToList();
            return allItems;
        }

        private static string ItemMod(int id) => ContentSamples.ItemsByType[id].ModItem?.Mod.Name ?? "Vanilla";

        private static bool ItemCat(int cat, int id) {
            Item it = ContentSamples.ItemsByType[id];
            switch (cat) {
                case 1: return it.damage > 0 && it.ammo == 0 && it.pick == 0 && it.axe == 0 && it.hammer == 0 && !it.accessory;
                case 2: return it.headSlot >= 0 || it.bodySlot >= 0 || it.legSlot >= 0;
                case 3: return it.accessory;
                case 4: return it.pick > 0 || it.axe > 0 || it.hammer > 0 || it.fishingPole > 0;
                case 5: return it.ammo > 0;
                default: return true;
            }
        }

        private static void GiveItem(int type) {
            Player p = Main.LocalPlayer;
            int amount = Instance()?.itemsTab?.Amount ?? 1;
            p.QuickSpawnItem(p.GetSource_GiftOrReward(), type, amount);
        }

        private static ImpalerMenuState Instance() => ModContent.GetInstance<ImpalerMenuSystem>().state;

        // ================= data mob =================
        private static List<int> GetAllNpcs() {
            if (allNpcs != null)
                return allNpcs;
            var list = new List<int>();
            for (int t = 1; t < NPCLoader.NPCCount; t++) {
                if (!ContentSamples.NpcsByNetId.TryGetValue(t, out NPC n))
                    continue;
                if (NPCID.Sets.ProjectileNPC[t])
                    continue;
                if (string.IsNullOrWhiteSpace(Lang.GetNPCNameValue(t)))
                    continue;
                list.Add(t);
            }
            allNpcs = list.OrderBy(t => Lang.GetNPCNameValue(t), StringComparer.OrdinalIgnoreCase).ToList();
            return allNpcs;
        }

        private static string NpcMod(int id) => ContentSamples.NpcsByNetId[id].ModNPC?.Mod.Name ?? "Vanilla";

        private static bool IsBoss(int t) => ContentSamples.NpcsByNetId[t].boss || Array.IndexOf(BossIds, t) >= 0;

        private static bool NpcCat(int cat, int id) {
            NPC n = ContentSamples.NpcsByNetId[id];
            switch (cat) {
                case 0: return IsBoss(id);
                case 1: return !n.friendly && !n.townNPC && !IsBoss(id);
                case 2: return n.townNPC;
                default: return true;
            }
        }

        private static void SpawnMob(int type) {
            Player p = Main.LocalPlayer;
            if (type == 113) { // Wall of Flesh
                if (p.Center.Y / 16f < Main.UnderworldLayer) {
                    MenuUi.Say("Wall of Flesh can only be summoned in the Underworld.");
                    return;
                }
                if (Main.netMode == NetmodeID.SinglePlayer)
                    NPC.SpawnWOF(p.Center);
                else
                    MenuUi.Say("Wall of Flesh: singleplayer only.");
                return;
            }

            bool boss = IsBoss(type);
            int count = boss ? 1 : (Instance()?.mobsTab?.Amount ?? 1);
            for (int i = 0; i < count; i++) {
                if (Main.netMode == NetmodeID.MultiplayerClient) {
                    NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, -1, -1, null, p.whoAmI, type);
                }
                else if (boss) {
                    NPC.SpawnOnPlayer(p.whoAmI, type);
                }
                else {
                    NPC.NewNPC(p.GetSource_Misc("ImpalerMenu"), (int)p.Center.X + Main.rand.Next(-300, 301), (int)p.Center.Y - Main.rand.Next(0, 200), type);
                }
            }
            if (type == 125 && Main.netMode != NetmodeID.MultiplayerClient) // The Twins
                NPC.SpawnOnPlayer(p.whoAmI, 126);
        }

        // ================= TAB PLAYER =================
        private UIElement BuildPlayerTab() {
            UIElement c = MenuUi.NewTab();

            var stepBtns = new List<FancyButton>();
            int[] mults = { 1, 10, 100 };
            for (int i = 0; i < 3; i++) {
                int idx = i;
                var b = MenuUi.Btn("x" + mults[i], () => { statMult = mults[idx]; MenuUi.Mark(stepBtns, idx); }, 0.65f);
                stepBtns.Add(b);
                MenuUi.Place(c, b, i * 0.15f, 0f, 0.14f, 30f);
            }
            MenuUi.Mark(stepBtns, 0);
            MenuUi.Place(c, MenuUi.Btn("Reset Stats", () => {
                ImpalerPlayer mp = MP();
                mp.lifeBonus = mp.manaBonus = mp.damageBonus = mp.critBonus = 0;
                mp.reductionBonus = mp.speedBonus = mp.minionBonus = mp.miningBonus = 0;
                RefreshStats();
            }, 0.65f), 0.5f, 0f, 0.25f, 30f);

            var defs = new List<StatDef> {
                new StatDef { Name = "Max Life +", Get = p => p.lifeBonus, Set = (p, v) => p.lifeBonus = v, Step = 50, Max = 100000 },
                new StatDef { Name = "Max Mana +", Get = p => p.manaBonus, Set = (p, v) => p.manaBonus = v, Step = 20, Max = 10000 },
                new StatDef { Name = "Damage %", Get = p => p.damageBonus, Set = (p, v) => p.damageBonus = v, Step = 10, Max = 100000 },
                new StatDef { Name = "Crit Chance %", Get = p => p.critBonus, Set = (p, v) => p.critBonus = v, Step = 5, Max = 1000 },
                new StatDef { Name = "Damage Reduction %", Get = p => p.reductionBonus, Set = (p, v) => p.reductionBonus = v, Step = 5, Max = 90 },
                new StatDef { Name = "Move Speed %", Get = p => p.speedBonus, Set = (p, v) => p.speedBonus = v, Step = 10, Max = 1000 },
                new StatDef { Name = "Minion Slots +", Get = p => p.minionBonus, Set = (p, v) => p.minionBonus = v, Step = 1, Max = 1000 },
                new StatDef { Name = "Mining Speed %", Get = p => p.miningBonus, Set = (p, v) => p.miningBonus = v, Step = 25, Max = 5000 },
            };

            float top = 38f;
            foreach (StatDef def in defs) {
                StatDef d = def;
                var label = new UIText(d.Name, 0.8f);
                label.Left.Set(0f, 0f);
                label.Top.Set(top + 6f, 0f);
                c.Append(label);

                var val = new UIText("0", 0.8f);
                val.Left.Set(0f, 0.64f);
                val.Top.Set(top + 6f, 0f);
                c.Append(val);
                refreshers.Add(() => val.SetText(d.Get(MP()).ToString()));

                MenuUi.Place(c, MenuUi.Btn("-", () => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Max(0, d.Get(mp) - d.Step * statMult)); RefreshStats(); }, 0.8f), 0.48f, top, 0.1f, 30f);
                MenuUi.Place(c, MenuUi.Btn("+", () => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Min(d.Max, d.Get(mp) + d.Step * statMult)); RefreshStats(); }, 0.8f), 0.82f, top, 0.1f, 30f);
                top += 34f;
            }

            top += 8f;
            FancyButton god = null, mana = null, ammo = null;
            god = MenuUi.Btn("", () => { MP().godMode = !MP().godMode; RefreshStats(); }, 0.65f);
            mana = MenuUi.Btn("", () => { MP().infMana = !MP().infMana; RefreshStats(); }, 0.65f);
            ammo = MenuUi.Btn("", () => { MP().infAmmo = !MP().infAmmo; RefreshStats(); }, 0.65f);
            refreshers.Add(() => {
                ImpalerPlayer mp = MP();
                god.SetText("God Mode: " + (mp.godMode ? "ON" : "OFF")); god.Selected = mp.godMode;
                mana.SetText("Infinite Mana: " + (mp.infMana ? "ON" : "OFF")); mana.Selected = mp.infMana;
                ammo.SetText("Infinite Ammo: " + (mp.infAmmo ? "ON" : "OFF")); ammo.Selected = mp.infAmmo;
            });
            MenuUi.Place(c, god, 0f, top, 0.49f, 30f);
            MenuUi.Place(c, mana, 0.51f, top, 0.49f, 30f);
            top += 34f;
            MenuUi.Place(c, ammo, 0f, top, 0.49f, 30f);
            MenuUi.Place(c, MenuUi.Btn("Full Heal", () => Main.LocalPlayer.statLife = Main.LocalPlayer.statLifeMax2, 0.65f), 0.51f, top, 0.49f, 30f);
            top += 34f;
            MenuUi.Place(c, MenuUi.Btn("Full Mana", () => Main.LocalPlayer.statMana = Main.LocalPlayer.statManaMax2, 0.65f), 0f, top, 0.49f, 30f);
            MenuUi.Place(c, MenuUi.Btn("Clear Debuffs", () => {
                Player p = Main.LocalPlayer;
                for (int i = p.buffType.Length - 1; i >= 0; i--)
                    if (p.buffType[i] > 0 && Main.debuff[p.buffType[i]])
                        p.DelBuff(i);
            }, 0.65f), 0.51f, top, 0.49f, 30f);
            return c;
        }

        private void RefreshStats() {
            foreach (Action a in refreshers)
                a();
        }

        // ================= TAB WORLD =================
        private UIElement BuildWorldTab() {
            UIElement c = MenuUi.NewTab();
            var actions = new List<(string, Action)> {
                ("Time: Day", () => SetTime(true, 0)),
                ("Time: Noon", () => SetTime(true, 27000)),
                ("Time: Dusk", () => SetTime(false, 0)),
                ("Time: Midnight", () => SetTime(false, 16200)),
                ("Start Rain", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StartRain(); else MenuUi.Say("Singleplayer only."); }),
                ("Stop Rain", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StopRain(); else MenuUi.Say("Singleplayer only."); }),
                ("Kill All Enemies", KillAll),
                ("Clear Dropped Items", ClearItems),
            };
            for (int i = 0; i < actions.Count; i++) {
                (string name, Action act) = actions[i];
                MenuUi.Place(c, MenuUi.Btn(name, act, 0.7f), (i % 2) * 0.51f, (i / 2) * 42f, 0.49f, 36f);
            }
            return c;
        }

        private static void SetTime(bool day, double time) {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                MenuUi.Say("Singleplayer only.");
                return;
            }
            Main.dayTime = day;
            Main.time = time;
        }

        private static void KillAll() {
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (n.active && !n.friendly && !n.townNPC)
                    n.StrikeInstantKill();
            }
        }

        private static void ClearItems() {
            for (int i = 0; i < Main.maxItems; i++) {
                if (!Main.item[i].active)
                    continue;
                Main.item[i].active = false;
                if (Main.netMode == NetmodeID.MultiplayerClient)
                    NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i);
            }
        }
    }
}
