using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using GTA.Native;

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

        private int selected;
        private bool menuOpen;

        public ClothSwitchScript()
        {
            Tick += OnTick;
            KeyDown += OnKeyDown;
            Interval = 0;
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F6) { menuOpen = !menuOpen; return; }
            if (!menuOpen) return;
            if (e.KeyCode == Keys.Escape) { menuOpen = false; return; }
            if (e.KeyCode == Keys.Up) selected = (selected + items.Count - 1) % items.Count;
            if (e.KeyCode == Keys.Down) selected = (selected + 1) % items.Count;
            if (e.KeyCode == Keys.Enter) Toggle(items[selected]);
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (menuOpen) DrawOverlay();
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
                    item.SavedDrawable = current;
                    item.SavedTexture = texture;
                    Function.Call(Hash.CLEAR_PED_PROP, ped.Handle, item.Id);
                    item.Hidden = true;
                }
                else
                {
                    if (item.SavedDrawable >= 0)
                        Function.Call(Hash.SET_PED_PROP_INDEX, ped.Handle, item.Id, item.SavedDrawable, item.SavedTexture, true);
                    item.Hidden = false;
                }
                return;
            }

            int drawable = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped.Handle, item.Id);
            int textureIndex = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped.Handle, item.Id);
            if (!item.Hidden)
            {
                item.SavedDrawable = drawable;
                item.SavedTexture = textureIndex;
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

        private void DrawOverlay()
        {
            int start = Math.Max(0, Math.Min(selected - 5, items.Count - 10));
            Function.Call(Hash.DRAW_RECT, 0.88f, 0.48f, 0.205f, 0.43f, 12, 16, 24, 215);
            DrawText("CLOTH SWITCH", 0.795f, 0.275f, 0.34f, 230, 240, 255, 255);
            for (int row = 0; row < 10 && start + row < items.Count; row++)
            {
                int idx = start + row;
                float y = 0.315f + row * 0.035f;
                bool active = idx == selected;
                if (active) Function.Call(Hash.DRAW_RECT, 0.88f, y + 0.012f, 0.19f, 0.03f, 50, 125, 210, 220);
                string state = items[idx].Hidden ? "OFF" : "ON";
                DrawText(items[idx].Name + "   " + state, 0.798f, y, 0.27f,
                    active ? 255 : 205, active ? 255 : 215, 255, 255);
            }
            DrawText("UP/DOWN  ENTER: TOGGLE  ESC: CLOSE", 0.795f, 0.69f, 0.19f, 175, 190, 210, 255);
        }

        private void DrawText(string value, float x, float y, float scale, int r, int g, int b, int a)
        {
            Function.Call(Hash.SET_TEXT_FONT, 0);
            Function.Call(Hash.SET_TEXT_SCALE, 0.0f, scale);
            Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, a);
            Function.Call(Hash.SET_TEXT_OUTLINE);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y);
        }
    }
}