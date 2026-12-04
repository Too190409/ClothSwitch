using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using GTA.UI;

namespace ClothSwitch
{
    public sealed class ClothSwitchScript : Script
    {
        private sealed class Item
        {
            public string Name;
            public bool Prop;
            public int Id;
            public int SavedDrawable = -1;
            public int SavedTexture;
            public bool Hidden;
            public Item(string name, bool prop, int id) { Name = name; Prop = prop; Id = id; }
        }

        private readonly List<Item> items = new List<Item>
        {
            new Item("Hair", false, 2), new Item("Bag", false, 5),
            new Item("Glasses", true, 1), new Item("Ear", true, 2),
            new Item("Necklace", false, 7), new Item("Bracelet", true, 7),
            new Item("Watch", true, 6), new Item("Vest", false, 9),
            new Item("Mask", false, 1), new Item("Shoes", false, 6),
            new Item("Hat", true, 0), new Item("Gloves", false, 3),
            new Item("Pants", false, 4), new Item("Shirt", false, 11),
            new Item("Visor", true, 0), new Item("Jacket", false, 11),
            new Item("Bag O/C", false, 5)
        };

        private readonly Dictionary<string, CustomSprite> icons = new Dictionary<string, CustomSprite>(StringComparer.OrdinalIgnoreCase);
        private string textureFolder;
        private readonly Dictionary<string, string> config = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Keys toggleKey = Keys.F6;
        private Keys closeKey = Keys.Escape;
        private float centerX = 0.5f, centerY = 0.5f, radius = 0.235f;
        private float itemWidth = 0.105f, itemHeight = 0.046f;
        private bool showStatus = true;
        private bool menuOpen;
        private int selected = -1;
        private bool mouseWasDown;

        public ClothSwitchScript()
        {
            LoadConfig();
            LoadTextures();
            Tick += OnTick;
            KeyDown += OnKeyDown;
            Interval = 0;
        }

        private void LoadConfig()
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts");
            string path = Path.Combine(folder, "ClothSwitch.ini");
            try
            {
                if (!File.Exists(path)) return;
                string section = "";
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]")) { section = line.Substring(1, line.Length - 2).Trim(); continue; }
                    int split = line.IndexOf('=');
                    if (split < 1) continue;
                    config[section + "." + line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                }
                toggleKey = ReadKey("Controls.ToggleMenu", toggleKey);
                closeKey = ReadKey("Controls.CloseMenu", closeKey);
                centerX = ReadFloat("Radial.CenterX", centerX);
                centerY = ReadFloat("Radial.CenterY", centerY);
                radius = ReadFloat("Radial.Radius", radius);
                itemWidth = ReadFloat("Radial.ItemWidth", itemWidth);
                itemHeight = ReadFloat("Radial.ItemHeight", itemHeight);
                showStatus = ReadBool("Radial.ShowStatus", showStatus);
                string configuredFolder;
                textureFolder = config.TryGetValue("Textures.Folder", out configuredFolder)
                    ? configuredFolder
                    : "ClothSwitch/Textures";
            }
            catch (Exception ex) { GTA.UI.Screen.ShowSubtitle("ClothSwitch config error: " + ex.Message, 5000); }
        }

        private Keys ReadKey(string key, Keys fallback)
        {
            string value;
            Keys parsed;
            return config.TryGetValue(key, out value) && Enum.TryParse<Keys>(value, true, out parsed) ? parsed : fallback;
        }
        private float ReadFloat(string key, float fallback)
        {
            string value; float parsed;
            return config.TryGetValue(key, out value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) ? Math.Max(0.05f, Math.Min(0.95f, parsed)) : fallback;
        }
        private bool ReadBool(string key, bool fallback)
        {
            string value; bool parsed;
            return config.TryGetValue(key, out value) && bool.TryParse(value, out parsed) ? parsed : fallback;
        }

        private void LoadTextures()
        {
            if (string.IsNullOrWhiteSpace(textureFolder))
                textureFolder = "ClothSwitch/Textures";

            string scriptsFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts");
            string fullTextureFolder = Path.GetFullPath(Path.Combine(scriptsFolder, textureFolder));
            string[] names = { "hair", "bag", "glasses", "ear", "necklace", "bracelet", "watch", "vest",
                "mask", "shoes", "hat", "gloves", "pants", "shirt", "visor", "jacket", "bag-open-close" };

            foreach (string name in names)
            {
                string path = Path.Combine(fullTextureFolder, name + ".png");
                if (!File.Exists(path))
                    continue;

                try
                {
                    icons[name] = new CustomSprite(path, new SizeF(34f, 34f), new PointF(0f, 0f), Color.White, 0f, true);
                }
                catch (Exception ex)
                {
                    GTA.UI.Screen.ShowSubtitle("ClothSwitch texture error (" + name + "): " + ex.Message, 5000);
                }
            }
        }

        private string GetTextureName(Item item)
        {
            if (item.Name == "Bag O/C") return "bag-open-close";
            return item.Name.ToLowerInvariant();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == toggleKey) { menuOpen = !menuOpen; mouseWasDown = false; return; }
            if (menuOpen && e.KeyCode == closeKey) menuOpen = false;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!menuOpen) return;
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 24, true);
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 25, true);
            Function.Call((Hash)0xAAE7CE1D63167423);
            UpdateRadialSelection();
            DrawRadial();
            bool down = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 24);
            if (down && !mouseWasDown && selected >= 0 && selected < items.Count)
            {
                Toggle(items[selected]);
                menuOpen = false;
            }
            mouseWasDown = down;
        }

        private void UpdateRadialSelection()
        {
            float mx = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239);
            float my = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240);
            float dx = mx - centerX, dy = my - centerY;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            if (distance < 0.035f || distance > radius + 0.12f) { selected = -1; return; }
            double angle = Math.Atan2(dy, dx) + Math.PI / 2.0;
            if (angle < 0) angle += Math.PI * 2.0;
            selected = ((int)Math.Floor(angle / (Math.PI * 2.0 / items.Count))) % items.Count;
        }

        private void Toggle(Item item)
        {
            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists()) return;
            if (item.Prop)
            {
                int current = Function.Call<int>(Hash.GET_PED_PROP_INDEX, ped.Handle, item.Id);
                int texture = current < 0 ? 0 : Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, ped.Handle, item.Id);
                if (!item.Hidden)
                {
                    item.SavedDrawable = current; item.SavedTexture = texture;
                    Function.Call(Hash.CLEAR_PED_PROP, ped.Handle, item.Id); item.Hidden = true;
                }
                else
                {
                    if (item.SavedDrawable >= 0) Function.Call(Hash.SET_PED_PROP_INDEX, ped.Handle, item.Id, item.SavedDrawable, item.SavedTexture, true);
                    item.Hidden = false;
                }
                return;
            }
            int drawable = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped.Handle, item.Id);
            int textureIndex = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped.Handle, item.Id);
            if (!item.Hidden)
            {
                item.SavedDrawable = drawable; item.SavedTexture = textureIndex;
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, item.Id, 0, 0, 0);
                if (item.Name == "Shirt") Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, 8, 0, 0, 0);
                item.Hidden = true;
            }
            else
            {
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, item.Id, item.SavedDrawable, item.SavedTexture, 0);
                item.Hidden = false;
            }
        }

        private void DrawRadial()
        {
            Function.Call(Hash.DRAW_RECT, centerX, centerY, radius * 2.25f, radius * 2.25f, 8, 13, 22, 155);
            Function.Call(Hash.DRAW_RECT, centerX, centerY, radius * 1.18f, radius * 1.18f, 20, 30, 45, 235);
            for (int i = 0; i < items.Count; i++)
            {
                double angle = (Math.PI * 2.0 * i / items.Count) - Math.PI / 2.0 + Math.PI / items.Count;
                float x = centerX + (float)Math.Cos(angle) * radius * 0.72f;
                float y = centerY + (float)Math.Sin(angle) * radius * 0.72f;
                bool active = i == selected;
                Function.Call(Hash.DRAW_RECT, x, y, itemWidth, itemHeight,
                    active ? 40 : 25, active ? 145 : 42, active ? 225 : 58, active ? 245 : 225);
                string textureName = GetTextureName(items[i]);
                CustomSprite icon;
                if (icons.TryGetValue(textureName, out icon))
                {
                    Size resolution = new Size((int)GTA.UI.Screen.Width, (int)GTA.UI.Screen.Height);
                    icon.Position = new PointF(x * resolution.Width, (y - 0.010f) * resolution.Height);
                    icon.Size = new SizeF(34f, 34f);
                    icon.Color = active ? Color.White : Color.Gainsboro;
                    icon.Draw();
                }

                string label = items[i].Name;
                if (showStatus) label += items[i].Hidden ? " -" : " +";
                DrawText(label, x - itemWidth * 0.44f, y + 0.013f, 0.18f,
                    active ? 255 : 220, active ? 255 : 230, active ? 255 : 240, 255);
            }
            DrawText("CLOTH SWITCH", centerX - 0.055f, centerY - 0.012f, 0.30f, 245, 250, 255, 255);
            DrawText("CLICK: TOGGLE   " + closeKey.ToString().ToUpperInvariant() + ": CLOSE",
                centerX - 0.105f, centerY + radius + 0.055f, 0.20f, 190, 205, 220, 255);
        }

        private void DrawText(string value, float x, float y, float scale, int r, int g, int b, int a)
        {
            Function.Call(Hash.SET_TEXT_FONT, 0);
            Function.Call(Hash.SET_TEXT_SCALE, 0.0f, scale);
            Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, a);
            Function.Call(Hash.SET_TEXT_CENTRE, false);
            Function.Call(Hash.SET_TEXT_OUTLINE);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y);
        }
    }
}