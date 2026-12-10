using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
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

    // ================= info bar & ikon =================
    internal static class MenuInfo
    {
        public static string Title = "", Desc = "", Count = "";

        public static void Set(string title, string desc) {
            Title = title ?? "";
            Desc = desc ?? "";
        }

        public static void ClearHover() {
            Title = "";
            Desc = "";
        }
    }

    internal static class Icons
    {
        public static Action<SpriteBatch, Rectangle> Item(int type) => (sb, r) => {
            Main.instance.LoadItem(type);
            Texture2D tex = TextureAssets.Item[type].Value;
            DrawAnimation anim = Main.itemAnimations[type];
            Rectangle frame = anim != null ? anim.GetFrame(tex) : tex.Frame();
            Fit(sb, tex, frame, r, 1.8f);
        };

        public static Action<SpriteBatch, Rectangle> Npc(int type) => (sb, r) => {
            Main.instance.LoadNPC(type);
            Texture2D tex = TextureAssets.Npc[type].Value;
            int frames = Math.Max(1, Main.npcFrameCount[type]);
            Rectangle frame = new Rectangle(0, 0, tex.Width, tex.Height / frames);
            Fit(sb, tex, frame, r, 1.6f);
        };

        public static Action<SpriteBatch, Rectangle> Buff(int type) => (sb, r) => {
            Texture2D tex = TextureAssets.Buff[type].Value;
            Fit(sb, tex, tex.Bounds, r, 1.6f);
        };

        private static void Fit(SpriteBatch sb, Texture2D tex, Rectangle frame, Rectangle area, float maxScale) {
            if (frame.Width <= 0 || frame.Height <= 0)
                return;
            float s = Math.Min(maxScale, Math.Min(area.Width / (float)frame.Width, area.Height / (float)frame.Height));
            sb.Draw(tex, area.Center.ToVector2(), frame, Color.White, 0f, frame.Size() / 2f, s, SpriteEffects.None, 0f);
        }
    }

    internal static class Ui
    {
        public static readonly Color PanelFill = new Color(58, 76, 146);
        public static readonly Color PanelBorder = new Color(12, 14, 40);
        public static readonly Color SlotFill = new Color(36, 46, 108);
        public static readonly Color SlotHover = new Color(58, 72, 156);
        public static readonly Color SlotBorder = new Color(16, 20, 58);

        public static void Box(SpriteBatch sb, Rectangle r, Color fill, Color border) {
            Texture2D px = TextureAssets.MagicPixel.Value;
            sb.Draw(px, r, border);
            sb.Draw(px, new Rectangle(r.X + 2, r.Y + 2, Math.Max(1, r.Width - 4), Math.Max(1, r.Height - 4)), fill);
            sb.Draw(px, new Rectangle(r.X + 2, r.Y + 2, Math.Max(1, r.Width - 4), 1), Color.White * 0.16f);
        }

        public static void At(UIElement parent, UIElement el, float lpx, float lpc, float top, float wpx, float wpc, float h) {
            el.Left.Set(lpx, lpc);
            el.Top.Set(top, 0f);
            el.Width.Set(wpx, wpc);
            el.Height.Set(h, 0f);
            parent.Append(el);
        }

        public static void Say(string text) => Main.NewText(text, new Color(255, 200, 120));
    }

    // Tombol/slot serbaguna: ikon, label, gaya (emas/hijau/menyala), info saat hover
    internal class IconButton : UIElement
    {
        public Action<SpriteBatch, Rectangle> DrawIcon;
        public string Label, Title, Desc;
        public Func<string> DescFunc;
        public Func<bool> IsOn;
        public bool Selected, Horizontal;
        public int Style;            // 0 = emas, 1 = hijau, 2 = menyala (toggle)
        public float TextScale = 0.75f;
        public Color? Rim;
        private readonly Action click;

        public IconButton(Action click, Action<SpriteBatch, Rectangle> icon = null, string label = null, string title = null, string desc = null) {
            this.click = click;
            DrawIcon = icon;
            Label = label;
            Title = title;
            Desc = desc;
            OnLeftClick += (evt, el) => {
                SoundEngine.PlaySound(SoundID.MenuTick);
                this.click?.Invoke();
            };
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            bool on = IsOn != null ? IsOn() : Selected;
            bool hover = IsMouseHovering;

            Color fill = hover ? Ui.SlotHover : Ui.SlotFill;
            Color border = Rim ?? Ui.SlotBorder;
            if (on) {
                if (Style == 1) { fill = new Color(48, 165, 72); border = new Color(14, 64, 26); }
                else if (Style == 2) { fill = new Color(82, 104, 190); border = new Color(250, 236, 150); }
                else { fill = new Color(238, 194, 64); border = new Color(98, 68, 14); }
            }
            Ui.Box(sb, r, fill, border);

            Color textColor = on && Style == 0 ? new Color(60, 36, 8) : Color.White;
            if (Horizontal && DrawIcon != null) {
                int pad = 4;
                Rectangle ir = new Rectangle(r.X + pad, r.Y + pad, r.Height - pad * 2, r.Height - pad * 2);
                DrawIcon(sb, ir);
                if (!string.IsNullOrEmpty(Label))
                    Utils.DrawBorderString(sb, Label, new Vector2(ir.Right + 6, r.Center.Y + 1), Color.White, TextScale, 0f, 0.5f);
            }
            else if (DrawIcon != null && !string.IsNullOrEmpty(Label)) {
                Rectangle ir = new Rectangle(r.X + 6, r.Y + 5, r.Width - 12, (int)(r.Height * 0.55f));
                DrawIcon(sb, ir);
                DrawLabel(sb, r, new Vector2(r.Center.X, r.Bottom - 7), 1f);
            }
            else if (DrawIcon != null) {
                DrawIcon(sb, new Rectangle(r.X + 5, r.Y + 5, r.Width - 10, r.Height - 10));
            }
            else if (!string.IsNullOrEmpty(Label)) {
                DrawLabel(sb, r, new Vector2(r.Center.X, r.Center.Y + 1), 0.5f, textColor);
            }

            if (hover)
                MenuInfo.Set(Title ?? Label ?? "", DescFunc != null ? DescFunc() : Desc);
        }

        private void DrawLabel(SpriteBatch sb, Rectangle r, Vector2 pos, float anchorY, Color? color = null) {
            Vector2 size = FontAssets.MouseText.Value.MeasureString(Label);
            float s = TextScale;
            if (size.X * s > r.Width - 8)
                s = (r.Width - 8) / size.X;
            Utils.DrawBorderString(sb, Label, pos, color ?? Color.White, s, 0.5f, anchorY);
        }
    }

    // Kolom pencarian "Name or id" dengan input keyboard asli (kalau tersedia) dan caret berkedip
    internal class SearchField : UIElement
    {
        public string Text = "";
        public bool Focused;
        public Action OnChanged;

        public SearchField() {
            OnLeftClick += (evt, el) => {
                Focused = true;
                Main.clrInput();
            };
        }

        public void SetText(string t) {
            Text = t;
            OnChanged?.Invoke();
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            if (!Focused)
                return;
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            string nt = Main.GetInputText(Text);
            if (nt != Text) {
                Text = nt;
                OnChanged?.Invoke();
            }
            if (Main.mouseLeft && !IsMouseHovering)
                Focused = false;
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Ui.Box(sb, r, new Color(28, 36, 92), Focused ? new Color(250, 236, 150) : new Color(10, 12, 36));
            string shown = Text;
            bool placeholder = string.IsNullOrEmpty(Text) && !Focused;
            if (placeholder)
                shown = "Name or id";
            else if (Focused && (Main.GameUpdateCount / 30) % 2 == 0)
                shown += "|";
            Vector2 size = FontAssets.MouseText.Value.MeasureString(shown);
            float s = 0.85f;
            if (size.X * s > r.Width - 16)
                s = (r.Width - 16) / size.X;
            Utils.DrawBorderString(sb, shown, new Vector2(r.X + 10, r.Center.Y + 1), placeholder ? new Color(150, 165, 215) : Color.White, s, 0f, 0.5f);
            if (IsMouseHovering)
                MenuInfo.Set("Search", "Type a name or an item/NPC/buff ID. Tap ABC for the on-screen keyboard.");
        }
    }

    // Papan ketik di layar (cadangan kalau keyboard HP tidak muncul)
    internal class KeyPad : UIElement
    {
        public KeyPad(SearchField target, Action done) {
            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int i = 0; i < rows.Length; i++) {
                string row = rows[i];
                float off = (10 - row.Length) / 20f;
                for (int k = 0; k < row.Length; k++) {
                    char ch = row[k];
                    var b = new IconButton(() => target.SetText(target.Text + ch), null, ch.ToString());
                    b.TextScale = 0.8f;
                    Ui.At(this, b, 0f, off + k * 0.1f, 8f + i * 38f, 0f, 0.098f, 34f);
                }
            }
            float top = 8f + 4 * 38f;
            Ui.At(this, new IconButton(() => target.SetText(target.Text + " "), null, "Space"), 0f, 0.02f, top, 0f, 0.38f, 34f);
            Ui.At(this, new IconButton(() => { if (target.Text.Length > 0) target.SetText(target.Text.Substring(0, target.Text.Length - 1)); }, null, "Del"), 0f, 0.41f, top, 0f, 0.18f, 34f);
            Ui.At(this, new IconButton(() => target.SetText(""), null, "Clear"), 0f, 0.6f, top, 0f, 0.18f, 34f);
            var ok = new IconButton(done, null, "Done") { Style = 1, Selected = true };
            Ui.At(this, ok, 0f, 0.79f, top, 0f, 0.19f, 34f);
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Ui.Box(sb, GetDimensions().ToRectangle(), new Color(46, 60, 130), new Color(10, 12, 36));
        }
    }

    internal class CatDef
    {
        public Action<SpriteBatch, Rectangle> Icon;
        public string Name;
    }

    // Daftar dengan search, kategori ber-ikon, filter mod, jumlah, dan halaman
    internal class Browser
    {
        public readonly UIElement Root;
        public int Amount => amounts[amountIdx];

        private readonly string crumb;
        private readonly CatDef[] cats;
        private readonly int[] amounts;
        private readonly string[] amountLabels;
        private readonly int rowH;
        private readonly Func<List<int>> source;
        private readonly Func<int, string> nameOf;
        private readonly Func<int, string> modOf;
        private readonly Func<int, int, bool> catMatch;
        private readonly Func<int, UIElement> makeCell;
        private readonly string countWord;

        private UIText crumbText, pageText;
        private UIList list;
        private SearchField search;
        private IconButton modBtn;
        private UIElement keypad;
        private readonly List<IconButton> catBtns = new List<IconButton>();
        private readonly List<IconButton> amountBtns = new List<IconButton>();
        private List<string> mods = new List<string> { "All" };
        private int cat, page, amountIdx, modIdx;

        public Browser(string crumb, CatDef[] cats, int[] amounts, string[] amountLabels, int rowH, string countWord,
            Func<List<int>> source, Func<int, string> nameOf, Func<int, string> modOf, Func<int, int, bool> catMatch, Func<int, UIElement> makeCell) {
            this.crumb = crumb;
            this.cats = cats;
            this.amounts = amounts;
            this.amountLabels = amountLabels;
            this.rowH = rowH;
            this.countWord = countWord;
            this.source = source;
            this.nameOf = nameOf;
            this.modOf = modOf;
            this.catMatch = catMatch;
            this.makeCell = makeCell;
            Root = Build();
        }

        private UIElement Build() {
            var c = new UIElement();
            c.Width.Set(0f, 1f);
            c.Height.Set(0f, 1f);

            // baris 1: judul, search, tombol papan ketik
            crumbText = new UIText(crumb, 0.9f);
            crumbText.Left.Set(2f, 0f);
            crumbText.Top.Set(10f, 0f);
            c.Append(crumbText);

            search = new SearchField();
            search.OnChanged = () => { page = 0; Refresh(); };
            Ui.At(c, search, 128f, 0f, 0f, -(128f + 66f), 1f, 38f);

            var kbd = new IconButton(() => ToggleKeypad(c), null, "ABC", "On-screen keyboard", "Show or hide the on-screen keyboard");
            Ui.At(c, kbd, -62f, 1f, 0f, 62f, 0f, 38f);

            // baris 2: jumlah (hijau saat dipilih) + halaman
            for (int i = 0; i < amounts.Length; i++) {
                int idx = i;
                var b = new IconButton(() => { amountIdx = idx; MarkAmount(); }, null, amountLabels[i], "Amount", "How many to give or spawn per tap") { Style = 1 };
                amountBtns.Add(b);
                Ui.At(c, b, 0f, 0.0f + i * 0.14f, 44f, 0f, 0.13f, 32f);
            }
            MarkAmount();
            Ui.At(c, new IconButton(() => { page--; Refresh(); }, null, "<", "Previous page"), -150f, 1f, 44f, 34f, 0f, 32f);
            pageText = new UIText("1/1", 0.85f);
            pageText.Left.Set(-110f, 1f);
            pageText.Top.Set(52f, 0f);
            c.Append(pageText);
            Ui.At(c, new IconButton(() => { page++; Refresh(); }, null, ">", "Next page"), -38f, 1f, 44f, 34f, 0f, 32f);

            // baris 3: kategori ber-ikon
            for (int i = 0; i < cats.Length; i++) {
                int idx = i;
                var b = new IconButton(() => { cat = idx; page = 0; MarkCat(); Refresh(); }, cats[i].Icon, null, cats[i].Name, "Filter: " + cats[i].Name);
                catBtns.Add(b);
                Ui.At(c, b, i * 50f, 0f, 82f, 46f, 0f, 38f);
            }
            MarkCat();

            // baris 4: pilih mod
            Ui.At(c, new IconButton(() => { modIdx--; page = 0; Refresh(); }, null, "<", "Previous mod"), 0f, 0f, 124f, 38f, 0f, 30f);
            modBtn = new IconButton(() => { modIdx++; page = 0; Refresh(); }, null, "Mod: All", "Mod filter", "Tap to cycle through installed mods");
            Ui.At(c, modBtn, 42f, 0f, 124f, -84f, 1f, 30f);
            Ui.At(c, new IconButton(() => { modIdx++; page = 0; Refresh(); }, null, ">", "Next mod"), -38f, 1f, 124f, 38f, 0f, 30f);

            // daftar
            list = new UIList();
            list.ListPadding = 4f;
            list.ManualSortMethod = items => { };
            list.Left.Set(0f, 0f);
            list.Top.Set(160f, 0f);
            list.Width.Set(-28f, 1f);
            list.Height.Set(-160f, 1f);
            var sb = new UIScrollbar();
            sb.Left.Set(-22f, 1f);
            sb.Top.Set(164f, 0f);
            sb.Height.Set(-170f, 1f);
            sb.SetView(100f, 1000f);
            list.SetScrollbar(sb);
            c.Append(list);
            c.Append(sb);
            return c;
        }

        private void ToggleKeypad(UIElement c) {
            if (keypad != null) {
                c.RemoveChild(keypad);
                keypad = null;
                return;
            }
            search.Focused = false;
            keypad = new KeyPad(search, () => { c.RemoveChild(keypad); keypad = null; });
            Ui.At(c, keypad, 0f, 0f, 82f, 0f, 1f, 8f + 5 * 38f);
            c.Recalculate();
        }

        private void MarkCat() {
            for (int i = 0; i < catBtns.Count; i++) catBtns[i].Selected = i == cat;
        }

        private void MarkAmount() {
            for (int i = 0; i < amountBtns.Count; i++) amountBtns[i].Selected = i == amountIdx;
        }

        private bool NameMatches(int id, out bool starts) {
            starts = false;
            string q = search.Text.Trim();
            if (q.Length == 0)
                return true;
            string n = nameOf(id);
            if (n.StartsWith(q, StringComparison.OrdinalIgnoreCase)) { starts = true; return true; }
            if (n.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return q.All(char.IsDigit) && id.ToString().StartsWith(q);
        }

        public void Refresh() {
            List<int> all = source();

            mods = new List<string> { "All" };
            mods.AddRange(all.Select(modOf).Distinct().OrderBy(m => m == "Vanilla" ? "" : m, StringComparer.OrdinalIgnoreCase));
            modIdx = ((modIdx % mods.Count) + mods.Count) % mods.Count;
            string mod = modIdx == 0 ? null : mods[modIdx];

            var starts = new List<int>();
            var rest = new List<int>();
            foreach (int id in all) {
                if (mod != null && modOf(id) != mod) continue;
                if (!catMatch(cat, id)) continue;
                if (!NameMatches(id, out bool st)) continue;
                (st ? starts : rest).Add(id);
            }
            List<int> res = starts.Concat(rest).ToList();

            // jumlah kolom menyesuaikan lebar layar
            float width = Main.screenWidth / Math.Max(0.5f, Main.UIScale) * 0.96f - 200f;
            int cols = Math.Clamp((int)(width / 70f), 5, 14);
            int pageSize = cols * 8;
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

            crumbText.SetText(crumb + " > " + cats[cat].Name);
            pageText.SetText((page + 1) + "/" + pages);
            modBtn.Label = "Mod: " + (mod ?? "All");
            MenuInfo.Count = res.Count + " " + countWord;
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

    // Panel utama bergaya biru Terraria dengan sidebar kiri/kanan
    internal class MainPanel : UIElement
    {
        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Texture2D px = TextureAssets.MagicPixel.Value;
            Ui.Box(sb, r, Ui.PanelFill, Ui.PanelBorder);
            // garis pemisah sidebar
            sb.Draw(px, new Rectangle(r.X + 78, r.Y + 8, 2, r.Height - 16), Ui.PanelBorder * 0.9f);
            sb.Draw(px, new Rectangle(r.Right - 80, r.Y + 8, 2, r.Height - 16), Ui.PanelBorder * 0.9f);
        }
    }

    // Bar info di bawah: nama + deskripsi item yang disentuh, dan jumlah hasil
    internal class InfoBar : UIElement
    {
        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Ui.Box(sb, r, new Color(34, 44, 106), new Color(10, 12, 36));
            string title = MenuInfo.Title;
            string desc = MenuInfo.Desc;
            if (!string.IsNullOrEmpty(title)) {
                Vector2 ts = Utils.DrawBorderString(sb, title, new Vector2(r.X + 12, r.Center.Y + 1), Color.White, 0.95f, 0f, 0.5f);
                if (!string.IsNullOrEmpty(desc)) {
                    float x = r.X + 24 + ts.X;
                    float s = 0.75f;
                    Vector2 ds = FontAssets.MouseText.Value.MeasureString(desc);
                    float room = r.Right - 150 - x;
                    if (ds.X * s > room && room > 40) s = room / ds.X;
                    Utils.DrawBorderString(sb, desc, new Vector2(x, r.Center.Y + 1), new Color(200, 214, 255), s, 0f, 0.5f);
                }
            }
            if (!string.IsNullOrEmpty(MenuInfo.Count))
                Utils.DrawBorderString(sb, MenuInfo.Count, new Vector2(r.Right - 12, r.Center.Y + 1), new Color(220, 228, 255), 0.85f, 1f, 0.5f);
            MenuInfo.ClearHover();
        }
    }

    internal class ImpalerMenuState : UIState
    {
        private static readonly int[] BossIds = { 50, 4, 13, 266, 222, 35, 668, 113, 657, 125, 134, 127, 262, 245, 370, 636, 439, 398 };
        private static List<int> allItems, allNpcs, allBuffs;

        private MainPanel root;
        private UIElement center;
        private readonly UIElement[] tabs = new UIElement[4];
        private readonly List<IconButton> sideBtns = new List<IconButton>();
        private int currentTab = -1;

        private Browser itemsB, npcsB, buffsB;
        private UIElement playerRoot;
        private readonly UIElement[] playerSubs = new UIElement[4];
        private readonly List<IconButton> subBtns = new List<IconButton>();
        private int currentSub = -1;
        private int statMult = 1;
        private readonly List<Action> refreshers = new List<Action>();
        private int clearArm;

        private static ImpalerPlayer MP() => Main.LocalPlayer.GetModPlayer<ImpalerPlayer>();
        private static ImpalerMenuState Instance() => ModContent.GetInstance<ImpalerMenuSystem>().state;

        internal static void ResetCaches() {
            allItems = null;
            allNpcs = null;
            allBuffs = null;
        }

        // ================= struktur =================
        public override void OnInitialize() {
            root = new MainPanel();
            root.Width.Set(0f, 0.96f);
            root.Height.Set(0f, 0.9f);
            root.HAlign = 0.5f;
            root.VAlign = 0.5f;
            root.SetPadding(8f);
            Append(root);

            // sidebar kiri: Player, Items, NPCs, Buffs
            var sideDefs = new (string name, string desc, Action<SpriteBatch, Rectangle> icon)[] {
                ("Player", "Cheats, stats, world and events", Icons.Item(ItemID.LifeCrystal)),
                ("Items", "Item giver", Icons.Item(ItemID.LesserHealingPotion)),
                ("NPCs", "Spawn monsters and bosses", Icons.Npc(NPCID.BlueSlime)),
                ("Buffs", "Give buffs, pets and mounts", Icons.Buff(BuffID.Regeneration)),
            };
            for (int i = 0; i < sideDefs.Length; i++) {
                int idx = i;
                var b = new IconButton(() => ShowTab(idx), sideDefs[i].icon, null, sideDefs[i].name, sideDefs[i].desc);
                sideBtns.Add(b);
                Ui.At(root, b, 0f, 0f, 4f + i * 62f, 62f, 0f, 56f);
            }

            // sidebar kanan: tutup + aksi cepat
            var close = new IconButton(() => ModContent.GetInstance<ImpalerMenuSystem>().Toggle(), null, "X", "Close", "Close the Impaler Menu") { TextScale = 1.4f, Rim = new Color(90, 14, 20) };
            Ui.At(root, close, -62f, 1f, 4f, 62f, 0f, 56f);
            var quick = new (string name, string desc, Action<SpriteBatch, Rectangle> icon, Action act)[] {
                ("Day / Night", "Toggle between day and night", Icons.Item(ItemID.GoldWatch), ToggleTime),
                ("Rain", "Toggle rain", Icons.Item(ItemID.RainCloud), ToggleRain),
                ("Full heal", "Restore health and mana, clear debuffs", Icons.Item(ItemID.HealingPotion), FullHeal),
                ("Kill all", "Kill every hostile enemy", Icons.Item(ItemID.Skull), KillAll),
                ("Clear drops", "Remove all dropped items", Icons.Item(ItemID.TrashCan), ClearItems),
            };
            for (int i = 0; i < quick.Length; i++) {
                var b = new IconButton(quick[i].act, quick[i].icon, null, quick[i].name, quick[i].desc);
                Ui.At(root, b, -62f, 1f, 70f + i * 62f, 62f, 0f, 56f);
            }

            // area tengah
            center = new UIElement();
            center.Left.Set(88f, 0f);
            center.Top.Set(0f, 0f);
            center.Width.Set(-176f, 1f);
            center.Height.Set(-50f, 1f);
            root.Append(center);

            var info = new InfoBar();
            info.Left.Set(88f, 0f);
            info.Top.Set(-44f, 1f);
            info.Width.Set(-176f, 1f);
            info.Height.Set(44f, 0f);
            root.Append(info);

            // isi tab
            itemsB = new Browser("Items",
                new[] {
                    new CatDef { Icon = Icons.Item(ItemID.DirtBlock), Name = "All items" },
                    new CatDef { Icon = Icons.Item(ItemID.CopperShortsword), Name = "Weapons" },
                    new CatDef { Icon = Icons.Item(ItemID.IronChainmail), Name = "Armor" },
                    new CatDef { Icon = Icons.Item(ItemID.HermesBoots), Name = "Accessories" },
                    new CatDef { Icon = Icons.Item(ItemID.CopperPickaxe), Name = "Tools" },
                    new CatDef { Icon = Icons.Item(ItemID.WoodenArrow), Name = "Ammo" },
                    new CatDef { Icon = Icons.Item(ItemID.LesserHealingPotion), Name = "Potions" },
                    new CatDef { Icon = Icons.Item(ItemID.Wood), Name = "Blocks" },
                },
                new[] { 1, 10, 99, 9999 }, new[] { "x1", "x10", "x99", "x9999" }, 62, "items",
                GetAllItems, id => ContentSamples.ItemsByType[id].Name, ItemMod, ItemCat, MakeItemCell);
            npcsB = new Browser("NPCs",
                new[] {
                    new CatDef { Icon = Icons.Npc(NPCID.BlueSlime), Name = "All" },
                    new CatDef { Icon = Icons.Npc(NPCID.EyeofCthulhu), Name = "Bosses" },
                    new CatDef { Icon = Icons.Npc(NPCID.Zombie), Name = "Monsters" },
                    new CatDef { Icon = Icons.Npc(NPCID.Guide), Name = "Town NPCs" },
                    new CatDef { Icon = Icons.Npc(NPCID.Bunny), Name = "Critters" },
                    new CatDef { Icon = Icons.Npc(NPCID.TargetDummy), Name = "Other" },
                },
                new[] { 1, 5, 10, 50 }, new[] { "x1", "x5", "x10", "x50" }, 62, "NPCs",
                GetAllNpcs, id => Lang.GetNPCNameValue(id), NpcMod, NpcCat, MakeNpcCell);
            buffsB = new Browser("Buffs",
                new[] {
                    new CatDef { Icon = Icons.Buff(BuffID.Regeneration), Name = "All" },
                    new CatDef { Icon = Icons.Buff(BuffID.Ironskin), Name = "Buffs" },
                    new CatDef { Icon = Icons.Buff(BuffID.OnFire), Name = "Debuffs" },
                    new CatDef { Icon = Icons.Buff(BuffID.Shine), Name = "Pets and lights" },
                },
                new[] { 1, 5, 15, 60 }, new[] { "1 min", "5 min", "15 min", "60 min" }, 62, "buffs",
                GetAllBuffs, id => Lang.GetBuffName(id), BuffMod, BuffCat, MakeBuffCell);

            tabs[0] = BuildPlayerTab();
            tabs[1] = itemsB.Root;
            tabs[2] = npcsB.Root;
            tabs[3] = buffsB.Root;
            ShowTab(1);
        }

        private void ShowTab(int i) {
            if (currentTab >= 0)
                center.RemoveChild(tabs[currentTab]);
            currentTab = i;
            center.Append(tabs[i]);
            for (int k = 0; k < sideBtns.Count; k++)
                sideBtns[k].Selected = k == i;
            MenuInfo.Count = "";
            if (i == 0) { ShowSub(currentSub < 0 ? 0 : currentSub); RefreshStats(); }
            else if (i == 1) itemsB.Refresh();
            else if (i == 2) npcsB.Refresh();
            else if (i == 3) buffsB.Refresh();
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
            allItems = list;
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
                case 6: return it.consumable && (it.buffType > 0 || it.healLife > 0 || it.healMana > 0);
                case 7: return it.createTile >= 0;
                default: return true;
            }
        }

        private static string ItemDesc(int id) {
            Item it = ContentSamples.ItemsByType[id];
            var parts = new List<string>();
            string mod = it.ModItem?.Mod.Name;
            if (mod != null) parts.Add("[" + mod + "]");
            if (it.damage > 0) parts.Add("Damage " + it.damage);
            if (it.defense > 0) parts.Add("Defense " + it.defense);
            if (it.pick > 0) parts.Add("Pickaxe " + it.pick + "%");
            if (it.accessory) parts.Add("Accessory");
            parts.Add("ID " + id);
            return string.Join("   ", parts);
        }

        private UIElement MakeItemCell(int id) {
            Item it = ContentSamples.ItemsByType[id];
            var b = new IconButton(() => GiveItem(id), Icons.Item(id), null, Lang.GetItemNameValue(id), null) {
                DescFunc = () => ItemDesc(id),
                Rim = ItemRarity.GetColor(it.rare) * 0.7f,
            };
            return b;
        }

        private static void GiveItem(int type) {
            Player p = Main.LocalPlayer;
            int amount = Instance()?.itemsB?.Amount ?? 1;
            p.QuickSpawnItem(p.GetSource_GiftOrReward(), type, amount);
        }

        // ================= data NPC =================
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
            allNpcs = list;
            return allNpcs;
        }

        private static string NpcMod(int id) => ContentSamples.NpcsByNetId[id].ModNPC?.Mod.Name ?? "Vanilla";

        private static bool IsBoss(int t) => ContentSamples.NpcsByNetId[t].boss || Array.IndexOf(BossIds, t) >= 0;

        private static bool NpcCat(int cat, int id) {
            NPC n = ContentSamples.NpcsByNetId[id];
            bool critter = NPCID.Sets.CountsAsCritter[id];
            switch (cat) {
                case 1: return IsBoss(id);
                case 2: return !n.friendly && !n.townNPC && !IsBoss(id) && !critter;
                case 3: return n.townNPC;
                case 4: return critter;
                case 5: return !IsBoss(id) && !critter && !n.townNPC && n.friendly;
                default: return true;
            }
        }

        private UIElement MakeNpcCell(int id) {
            NPC n = ContentSamples.NpcsByNetId[id];
            string mod = n.ModNPC?.Mod.Name;
            string desc = (mod != null ? "[" + mod + "]   " : "") + "Life " + n.lifeMax + "   Damage " + n.damage + "   Defense " + n.defense + "   ID " + id;
            return new IconButton(() => SpawnMob(id), Icons.Npc(id), null, Lang.GetNPCNameValue(id), desc);
        }

        private static void SpawnMob(int type) {
            Player p = Main.LocalPlayer;
            if (type == 113) { // Wall of Flesh
                if (p.Center.Y / 16f < Main.UnderworldLayer) {
                    Ui.Say("Wall of Flesh can only be summoned in the Underworld.");
                    return;
                }
                if (Main.netMode == NetmodeID.SinglePlayer)
                    NPC.SpawnWOF(p.Center);
                else
                    Ui.Say("Wall of Flesh: singleplayer only.");
                return;
            }

            bool boss = IsBoss(type);
            int count = boss ? 1 : (Instance()?.npcsB?.Amount ?? 1);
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

        // ================= data buff =================
        private static List<int> GetAllBuffs() {
            if (allBuffs != null)
                return allBuffs;
            var list = new List<int>();
            for (int t = 1; t < BuffLoader.BuffCount; t++) {
                string n = Lang.GetBuffName(t);
                if (string.IsNullOrWhiteSpace(n) || n.StartsWith("Unloaded"))
                    continue;
                list.Add(t);
            }
            allBuffs = list;
            return allBuffs;
        }

        private static string BuffMod(int id) => BuffLoader.GetBuff(id)?.Mod.Name ?? "Vanilla";

        private static bool BuffCat(int cat, int id) {
            bool pet = Main.vanityPet[id] || Main.lightPet[id];
            switch (cat) {
                case 1: return !Main.debuff[id] && !pet;
                case 2: return Main.debuff[id];
                case 3: return pet;
                default: return true;
            }
        }

        private UIElement MakeBuffCell(int id) {
            string desc = Lang.GetBuffDescription(id);
            return new IconButton(() => GiveBuff(id), Icons.Buff(id), null, Lang.GetBuffName(id), desc);
        }

        private static void GiveBuff(int id) {
            int minutes = Instance()?.buffsB?.Amount ?? 5;
            Main.LocalPlayer.AddBuff(id, minutes * 3600);
        }

        // ================= tab Player =================
        private UIElement BuildPlayerTab() {
            playerRoot = new UIElement();
            playerRoot.Width.Set(0f, 1f);
            playerRoot.Height.Set(0f, 1f);

            var subDefs = new (string name, Action<SpriteBatch, Rectangle> icon)[] {
                ("Player", Icons.Item(ItemID.LifeCrystal)),
                ("Stats", Icons.Item(ItemID.ManaCrystal)),
                ("World", Icons.Item(ItemID.GoldWatch)),
                ("Events", Icons.Item(ItemID.BloodMoonStarter)),
            };
            for (int i = 0; i < subDefs.Length; i++) {
                int idx = i;
                var b = new IconButton(() => ShowSub(idx), subDefs[i].icon, subDefs[i].name, subDefs[i].name, null) { Horizontal = true };
                subBtns.Add(b);
                Ui.At(playerRoot, b, 0f, i * 0.2f, 0f, 0f, 0.19f, 42f);
            }

            playerSubs[0] = BuildCheats();
            playerSubs[1] = BuildStats();
            playerSubs[2] = BuildWorld();
            playerSubs[3] = BuildEvents();
            return playerRoot;
        }

        private void ShowSub(int i) {
            if (currentSub >= 0)
                playerRoot.RemoveChild(playerSubs[currentSub]);
            currentSub = i;
            playerRoot.Append(playerSubs[i]);
            for (int k = 0; k < subBtns.Count; k++)
                subBtns[k].Selected = k == i;
            Recalculate();
        }

        private static UIElement NewSub() {
            var c = new UIElement();
            c.Top.Set(50f, 0f);
            c.Width.Set(0f, 1f);
            c.Height.Set(-50f, 1f);
            return c;
        }

        private void Grid(UIElement parent, int index, int cols, float itemH, IconButton b) {
            Ui.At(parent, b, 0f, (index % cols) / (float)cols, (index / cols) * (itemH + 6f), -4f, 1f / cols, itemH);
        }

        private IconButton Toggle(string name, int icon, string desc, Func<bool> get, Action set) {
            return new IconButton(set, Icons.Item(icon), name, name, desc) { IsOn = get, Style = 2 };
        }

        private UIElement BuildCheats() {
            UIElement c = NewSub();
            var items = new List<IconButton> {
                Toggle("Invincible", ItemID.LifeCrystal, "Nothing can hurt you", () => MP().godMode, () => MP().godMode = !MP().godMode),
                Toggle("Quick respawn", ItemID.Heart, "Respawn almost instantly after dying", () => MP().quickRespawn, () => MP().quickRespawn = !MP().quickRespawn),
                Toggle("Extra damage", ItemID.WarriorEmblem, "+100% damage with everything", () => MP().extraDamage, () => MP().extraDamage = !MP().extraDamage),
                Toggle("Super speed", ItemID.HermesBoots, "Run much faster", () => MP().superSpeed, () => MP().superSpeed = !MP().superSpeed),
                Toggle("Super jump", ItemID.CloudinaBottle, "Jump much higher", () => MP().superJump, () => MP().superJump = !MP().superJump),
                Toggle("No fall damage", ItemID.LuckyHorseshoe, "Fall from any height unharmed", () => MP().noFall, () => MP().noFall = !MP().noFall),
                Toggle("Fly", ItemID.AngelWings, "Fly freely: hold Jump to rise, Down to descend", () => MP().flyCheat, () => MP().flyCheat = !MP().flyCheat),
                Toggle("Infinite mana", ItemID.ManaCrystal, "Mana never runs out", () => MP().infMana, () => MP().infMana = !MP().infMana),
                Toggle("Infinite ammo", ItemID.EndlessQuiver, "Ammo is never consumed", () => MP().infAmmo, () => MP().infAmmo = !MP().infAmmo),
                Toggle("Infinite minions", ItemID.SlimeStaff, "99 minion and sentry slots", () => MP().infMinions, () => MP().infMinions = !MP().infMinions),
                Toggle("Turbo mining", ItemID.MoltenPickaxe, "Mine blocks 8x faster", () => MP().turboMining, () => MP().turboMining = !MP().turboMining),
                Toggle("Full vision", ItemID.NightOwlPotion, "See in the dark and detect enemies and danger", () => MP().fullVision, () => MP().fullVision = !MP().fullVision),
                Toggle("X-ray", ItemID.SpelunkerPotion, "Highlights ores and treasure", () => MP().xray, () => MP().xray = !MP().xray),
            };
            var tp = new IconButton(() => {
                MP().teleportDelay = 10;
                ModContent.GetInstance<ImpalerMenuSystem>().Toggle();
                Ui.Say("Tap anywhere in the world to teleport there.");
            }, Icons.Item(ItemID.MagicMirror), "Map teleport", "Map teleport", "Closes the menu; then tap anywhere in the world to teleport") { Style = 2 };
            items.Add(tp);
            var clear = new IconButton(() => {
                if (clearArm > 0) {
                    for (int i = 0; i < 50; i++) Main.LocalPlayer.inventory[i].TurnToAir();
                    clearArm = 0;
                    Ui.Say("Inventory cleared.");
                }
                else {
                    clearArm = 1;
                    Ui.Say("Tap Clear inventory again to confirm.");
                }
            }, Icons.Item(ItemID.TrashCan), "Clear inventory", "Clear inventory", "Deletes everything in your inventory (tap twice)") { Style = 2 };
            items.Add(clear);
            for (int i = 0; i < items.Count; i++)
                Grid(c, i, 4, 70f, items[i]);
            return c;
        }

        private UIElement BuildStats() {
            UIElement c = NewSub();

            var stepBtns = new List<IconButton>();
            int[] mults = { 1, 10, 100 };
            for (int i = 0; i < 3; i++) {
                int idx = i;
                var b = new IconButton(() => { statMult = mults[idx]; for (int k = 0; k < stepBtns.Count; k++) stepBtns[k].Selected = k == idx; }, null, "x" + mults[i], "Step", "How much each tap changes a value") { Style = 1 };
                stepBtns.Add(b);
                Ui.At(c, b, 0f, i * 0.15f, 0f, 0f, 0.14f, 30f);
            }
            stepBtns[0].Selected = true;
            Ui.At(c, new IconButton(() => {
                ImpalerPlayer mp = MP();
                mp.lifeBonus = mp.manaBonus = mp.damageBonus = mp.critBonus = 0;
                mp.reductionBonus = mp.speedBonus = mp.minionBonus = mp.miningBonus = 0;
                RefreshStats();
            }, null, "Reset stats", "Reset stats", "Set every value back to 0"), 0f, 0.5f, 0f, 0f, 0.25f, 30f);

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

            float top = 40f;
            foreach (StatDef def in defs) {
                StatDef d = def;
                var label = new UIText(d.Name, 0.85f);
                label.Left.Set(4f, 0f);
                label.Top.Set(top + 6f, 0f);
                c.Append(label);
                var val = new UIText("0", 0.85f);
                val.Left.Set(0f, 0.66f);
                val.Top.Set(top + 6f, 0f);
                c.Append(val);
                refreshers.Add(() => val.SetText(d.Get(MP()).ToString()));
                Ui.At(c, new IconButton(() => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Max(0, d.Get(mp) - d.Step * statMult)); RefreshStats(); }, null, "-"), 0f, 0.5f, top, 0f, 0.1f, 30f);
                Ui.At(c, new IconButton(() => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Min(d.Max, d.Get(mp) + d.Step * statMult)); RefreshStats(); }, null, "+"), 0f, 0.82f, top, 0f, 0.1f, 30f);
                top += 34f;
            }
            top += 6f;
            Ui.At(c, new IconButton(FullHeal, Icons.Item(ItemID.HealingPotion), "Full heal", "Full heal", "Restore health and mana, clear debuffs") { Horizontal = true }, 0f, 0f, top, 0f, 0.32f, 38f);
            return c;
        }

        private void RefreshStats() {
            foreach (Action a in refreshers)
                a();
        }

        private UIElement BuildWorld() {
            UIElement c = NewSub();
            var acts = new List<(string name, int icon, string desc, Action act)> {
                ("Day", ItemID.GoldWatch, "Set the time to dawn", () => SetTime(true, 0)),
                ("Noon", ItemID.Sundial, "Set the time to noon", () => SetTime(true, 27000)),
                ("Dusk", ItemID.MoonCharm, "Set the time to dusk", () => SetTime(false, 0)),
                ("Midnight", ItemID.FallenStar, "Set the time to midnight", () => SetTime(false, 16200)),
                ("Start rain", ItemID.RainCloud, "Start raining", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StartRain(); else Ui.Say("Singleplayer only."); }),
                ("Stop rain", ItemID.Umbrella, "Stop the rain", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StopRain(); else Ui.Say("Singleplayer only."); }),
                ("Kill all", ItemID.Skull, "Kill every hostile enemy", KillAll),
                ("Clear drops", ItemID.TrashCan, "Remove all dropped items", ClearItems),
            };
            for (int i = 0; i < acts.Count; i++)
                Grid(c, i, 4, 70f, new IconButton(acts[i].act, Icons.Item(acts[i].icon), acts[i].name, acts[i].name, acts[i].desc) { Style = 2 });
            return c;
        }

        private UIElement BuildEvents() {
            UIElement c = NewSub();
            var acts = new List<(string name, int icon, string desc, Action act)> {
                ("Blood Moon", ItemID.BloodMoonStarter, "Start a Blood Moon", () => { if (Main.netMode == NetmodeID.SinglePlayer) { Main.dayTime = false; Main.time = 1; Main.bloodMoon = true; } else Ui.Say("Singleplayer only."); }),
                ("Solar Eclipse", ItemID.SolarTablet, "Start a Solar Eclipse", () => { if (Main.netMode == NetmodeID.SinglePlayer) { Main.dayTime = true; Main.time = 1; Main.eclipse = true; } else Ui.Say("Singleplayer only."); }),
                ("Goblin Army", ItemID.GoblinBattleStandard, "Start the Goblin Army invasion", () => StartInvasion(1)),
                ("Frost Legion", ItemID.SnowGlobe, "Start the Frost Legion invasion", () => StartInvasion(2)),
                ("Pirates", ItemID.PirateMap, "Start the Pirate invasion", () => StartInvasion(3)),
                ("Stop events", ItemID.Bomb, "Stop the current invasion and moon events", () => { Main.invasionType = 0; Main.bloodMoon = false; Main.eclipse = false; }),
            };
            for (int i = 0; i < acts.Count; i++)
                Grid(c, i, 4, 70f, new IconButton(acts[i].act, Icons.Item(acts[i].icon), acts[i].name, acts[i].name, acts[i].desc) { Style = 2 });
            return c;
        }

        // ================= aksi dunia =================
        private static void StartInvasion(int type) {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            Main.StartInvasion(type);
        }

        private static void SetTime(bool day, double time) {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            Main.dayTime = day;
            Main.time = time;
        }

        private static void ToggleTime() => SetTime(!Main.dayTime, 0);

        private static void ToggleRain() {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            if (Main.raining) Main.StopRain(); else Main.StartRain();
        }

        private static void FullHeal() {
            Player p = Main.LocalPlayer;
            p.statLife = p.statLifeMax2;
            p.statMana = p.statManaMax2;
            for (int i = p.buffType.Length - 1; i >= 0; i--)
                if (p.buffType[i] > 0 && Main.debuff[p.buffType[i]])
                    p.DelBuff(i);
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
