using UnityEngine;

namespace ClubHub
{
    public sealed class ClubHubWardrobe : MonoBehaviour
    {
        static readonly string[] Fields = { "Shirt", "Style", "Accent", "Hat", "Glasses", "Badge", "Pack",
            "Skin", "Hair", "Hair dye", "Eyes", "Mouth", "Details", "Neck" };
        static readonly string[] Actions = { "Collection", "Shuffle", "Slot", "Save", "Wear", "Undo", "Back" };
        static readonly string[] Tabs = { "OUTFIT", "FACE", "LOOKS" };
        static readonly Color Mint = new(.42f,1f,.86f), Sky = new(.6f,.87f,1f), Muted = new(.68f,.78f,.9f);
        const int Rows = 7;

        readonly TextMesh[] tabs = new TextMesh[3], fields = new TextMesh[Rows], values = new TextMesh[Rows];
        TextMesh status;
        ClubHubLocalAvatar preview, wearer;
        AvatarLook original;
        int page, row, slot, collection;
        bool stickLatched, nextHeld, backHeld, overwrite;
        float angle;
        string feedback;
        string SlotKey => "ClubHub.Avatar.Slot." + slot;
        Wear Selection => (Wear)(page * Rows + row);

        public void Open(ClubHubLocalAvatar player)
        {
            if (!preview) Build();
            wearer = player;
            original = player.Look;
            stickLatched = nextHeld = backHeld = true;
            page = row = 0;
            angle = 180;
            ClearFeedback();
            Redraw();
        }

        TextMesh Label(string name, float x, float y, Color color, bool alignLeft = false)
        {
            var label = ClubHubWorldUI.Caption(transform, name, y, .01f, color);
            label.transform.localPosition = new Vector3(x,y,0);
            if (alignLeft)
            {
                label.anchor = TextAnchor.MiddleLeft;
                label.alignment = TextAlignment.Left;
            }
            return label;
        }

        void Build()
        {
            for (int i = 0; i < tabs.Length; ++i)
            {
                tabs[i] = Label(Tabs[i], (i - 1) * .28f,.302f,Sky);
                tabs[i].fontStyle = FontStyle.Bold;
            }
            for (int i = 0; i < Rows; i++)
            {
                float y = .208f - i * .064f;
                fields[i] = Label("Field " + i,-.45f,y,Muted,true);
                values[i] = Label("Value " + i,-.071f,y,Color.white);
            }
            var help = Label("Navigation",0,-.319f,Sky);
            ClubHubSign.SetFittedText(help,"X  Next tab     B  Back     Right stick  Rotate",.0083f,.9f,.048f);
            status = Label("Action",0,-.262f,Muted);
            preview = new GameObject("Outfit preview").AddComponent<ClubHubLocalAvatar>();
            preview.transform.SetParent(transform,false);
            preview.transform.localPosition = new Vector3(.244f,.094f,-.144f);
            preview.transform.localScale = Vector3.one * .373f;
            preview.Initialize(default);
        }

        // Movement preferences never swap the two sticks while editing a look.
        public bool Navigate(Vector2 stick, float rotate, bool triggerPressed, bool next, bool back)
        {
            bool tab = next && !nextHeld;
            bool close = back && !backHeld;
            nextHeld = next;
            backHeld = back;
            if (close) return false;
            if (Mathf.Abs(rotate) > .24f)
            {
                angle -= rotate * 130f * Time.unscaledDeltaTime;
                preview.transform.localRotation = Quaternion.Euler(0, angle, 0);
            }

            if (stick.sqrMagnitude < .1f) stickLatched = false;
            bool move = !stickLatched && Mathf.Max(Mathf.Abs(stick.x),Mathf.Abs(stick.y)) > .65f;
            if (!tab && !move && !triggerPressed) return true;
            if (move) stickLatched = true;
            if (tab || (move && Mathf.Abs(stick.y) >= Mathf.Abs(stick.x)))
            {
                if (tab)
                {
                    page = (page + 1) % 3;
                    row = 0;
                }
                else row = (row + (stick.y < 0 ? 1 : Rows - 1)) % Rows;
                angle = page == 0 && Selection == Wear.Pack ? 0 : 180;
                ClearFeedback();
            }
            else
            {
                int step = move && stick.x < 0 ? -1 : 1;
                if (page != 2) Equip(wearer.Look.Step(Selection,step));
                else if (row == 6 && triggerPressed) return false;
                else if (triggerPressed || row == 0 || row == 2) Action(step);
            }
            Redraw();
            return true;
        }

        void Equip(AvatarLook look)
        {
            ClearFeedback();
            wearer.Equip(look);
            if (Application.isPlaying) look.Save();
        }

        void ClearFeedback()
        {
            feedback = null;
            overwrite = false;
        }

        bool Saved(out AvatarLook look) => AvatarLook.TryParse(PlayerPrefs.GetString(SlotKey), out look);

        void Action(int step)
        {
            switch (row)
            {
                case 0:
                    int count = AvatarLook.Collections.Length;
                    collection = (collection + step + count) % count;
                    Equip(wearer.Look.Collection(collection));
                    break;
                case 1:
                    Equip(wearer.Look.ShuffleOutfit());
                    feedback = "New outfit   /   Face and hair kept";
                    break;
                case 2:
                    ClearFeedback();
                    slot = (slot + step + 8) % 8;
                    break;
                case 3:
                    if (Saved(out _) && !overwrite)
                    {
                        overwrite = true;
                        feedback = "Press trigger again to replace slot " + (slot + 1);
                        break;
                    }
                    overwrite = false;
                    PlayerPrefs.SetString(SlotKey,wearer.Look.Code);
                    PlayerPrefs.Save();
                    feedback = "Saved to slot " + (slot + 1);
                    break;
                case 4:
                    if (Saved(out var saved))
                    {
                        Equip(saved);
                        feedback = "Wearing slot " + (slot + 1);
                    }
                    else feedback = "Save a look in this slot first";
                    break;
                case 5:
                    Equip(original);
                    feedback = "Restored your look from when you opened the editor";
                    break;
            }
        }

        void Redraw()
        {
            for (int i = 0; i < tabs.Length; ++i)
            {
                tabs[i].color = page == i ? Mint : Muted;
                ClubHubSign.SetFittedText(tabs[i],page == i ? "[ " + Tabs[i] + " ]" : Tabs[i],.011f,.25f,.06f);
            }
            var look = wearer.Look;
            for (int i = 0; i < Rows; ++i)
            {
                int index = page * Rows + i;
                string field = page == 2 ? Actions[i] : Fields[index];
                string value = page == 2 ? ActionLabel(i) : look.Name((Wear)index);
                fields[i].color = i == row ? Mint : Muted;
                values[i].color = i == row ? Mint : Color.white;
                ClubHubSign.SetFittedText(fields[i],field,.0093f,.197f,.053f);
                bool slider = page != 2 || i == 0 || i == 2;
                if (i == row) value = slider ? "<  " + value + "  >" : ">  " + value;
                ClubHubSign.SetFittedText(values[i],value,.0095f,.296f,.054f);
            }
            string prompt = page == 2 ? "Left stick  Select     Trigger  Choose" :
                "Left stick  Select / change     Trigger  Next";
            // Reveal hidden features in the fitting view without unequipping anything.
            if (page == 1 && Selection == Wear.Eyes && look[Wear.Glasses] != 0)
            {
                prompt = "Glasses hidden in preview while choosing eyes";
                look = look.With(Wear.Glasses,0);
            }
            if (page == 1 && Selection is Wear.Hair or Wear.Tint && look[Wear.Hat] != 0)
            {
                prompt = "Hat hidden in preview while choosing hair";
                look = look.With(Wear.Hat,0);
            }
            if (page == 1 && Selection == Wear.Tint && look[Wear.Hair] == 0)
            {
                prompt = "Hair dye sample   /   Select Hair to wear it";
                look = look.With(Wear.Hair,1);
            }
            status.color = feedback == null ? Muted : Mint;
            ClubHubSign.SetFittedText(status,feedback ?? prompt,.008f,.9f,.046f);
            preview.Equip(look);
            preview.transform.localRotation = Quaternion.Euler(0,angle,0);
        }

        string ActionLabel(int i) => i switch
        {
            0 => AvatarLook.Collections[collection],
            1 => "Clothes",
            2 => (slot + 1) + "   " + (Saved(out var saved) ? saved.Name(Wear.Shirt) : "Empty"),
            3 => overwrite ? "Confirm" : "To slot " + (slot + 1),
            4 => "Slot " + (slot + 1),
            5 => "All edits",
            _ => "Settings"
        };
    }
}
