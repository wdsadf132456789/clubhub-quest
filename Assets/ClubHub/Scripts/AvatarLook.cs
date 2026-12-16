using System.Globalization;
using UnityEngine;

namespace ClubHub
{
    // Keep both the field order and the indexes within a field stable for saved outfits.
    public enum Wear { Shirt, Style, Accent, Hat, Glasses, Badge, Pack, Skin, Hair, Tint, Eyes, Mouth, Detail, Neck }

    public readonly struct AvatarLook
    {
        static readonly string[][] Options =
        {
            new[] { "Mint", "Ocean", "Coral", "Midnight", "Lilac", "Sunflower", "Cloud", "Berry", "Lagoon", "Ink", "Lime", "Tangerine", "Glacier", "Cherry", "Jungle", "Grape" },
            new[] { "Classic", "Hoodie", "Varsity", "Rugby", "Flight suit", "Sailor", "Racer", "Diver" },
            new[] { "Auto", "Aqua", "Honey", "Rose", "Snow", "Onyx", "Orchid", "Ocean", "Lime", "Fire" },
            new[] { "None", "Cap", "Beanie", "Bucket", "Crown", "Cat ears", "Headset", "Halo", "Bunny", "Captain", "Antennae" },
            new[] { "None", "Dark shades", "Gold shades", "Round", "Visor", "Stars", "Goggles", "Retro" },
            new[] { "None", "Bolt", "Heart", "Orbit", "Star", "Flower" },
            new[] { "None", "Daypack", "Jetpack", "Wings", "Scuba tank" },
            new[] { "Peach", "Porcelain", "Sand", "Honey", "Bronze", "Chestnut", "Umber", "Espresso", "Sky", "Mint", "Lavender" },
            new[] { "None", "Sweep", "Curls", "Bob", "Spikes", "Buns" },
            new[] { "Onyx", "Chestnut", "Copper", "Blond", "Silver", "Candy", "Ice", "Violet", "Seafoam" },
            new[] { "Bright", "Wink", "Joy", "Stars", "Sleepy", "Focused" },
            new[] { "Smile", "Grin", "Chill", "Surprise", "Cat", "Serious" },
            new[] { "None", "Freckles", "Blush", "Sparkles", "Stripes", "Bandage" },
            new[] { "None", "Bow tie", "Scarf", "Medallion", "Tie" }
        };

        // Four bits per selection. Hex strings survive both PlayerPrefs and browser JSON exactly.
        public readonly ulong Bits;
        AvatarLook(ulong bits) => Bits = bits;
        public int this[Wear item] => (int)((Bits >> ((int)item * 4)) & 15);
        public string Name(Wear item) => Options[(int)item][this[item]];
        public static int Count(Wear item) => Options[(int)item].Length;
        public string Code => Bits.ToString("x14", CultureInfo.InvariantCulture);

        public AvatarLook With(Wear item, int value)
        {
            int shift = (int)item * 4;
            int index = value >= 0 && value < Count(item) ? value : 0;
            return new AvatarLook((Bits & ~(15UL << shift)) | ((ulong)index << shift));
        }

        public AvatarLook Step(Wear item, int delta) =>
            With(item, (this[item] + Count(item) + delta) % Count(item));

        public static bool TryParse(string code, out AvatarLook look)
        {
            look = default;
            if (code == null || code.Length != 14 ||
                !ulong.TryParse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var bits))
                return false;
            var parsed = new AvatarLook(bits);
            for (int i = 0; i < Options.Length; ++i)
                if (parsed[(Wear)i] >= Options[i].Length) return false;
            look = parsed;
            return true;
        }

        static string Key(Wear item) => "ClubHub.Avatar." + item;

        internal static AvatarLook Read()
        {
            AvatarLook look = default;
            for (int i = 0; i < Options.Length; ++i)
                look = look.With((Wear)i, PlayerPrefs.GetInt(Key((Wear)i)));
            return look;
        }

        internal void Save()
        {
            for (int i = 0; i < Options.Length; ++i)
                PlayerPrefs.SetInt(Key((Wear)i), this[(Wear)i]);
            PlayerPrefs.Save();
        }

        public AvatarLook ShuffleOutfit()
        {
            var look = this;
            for (var item = Wear.Shirt; item <= Wear.Pack; ++item)
                look = look.With(item, Random.Range(0, Count(item)));
            return look.With(Wear.Neck, Random.Range(0, Count(Wear.Neck)));
        }

        internal static readonly string[] Collections = { "Ocean club", "Rocket", "Cat cafe", "All-star", "Cloud nine", "Deep dive", "Pit crew", "Moon bunny", "Signal" };
        // Apply clothes only. Keep the wearer's complexion, hair and expression.
        public AvatarLook Collection(int index)
        {
            return index switch
            {
                1 => Outfit(3, 4, 1, 6, 4, 1, 2, 0),
                2 => Outfit(4, 1, 3, 5, 0, 2, 1, 1),
                3 => Outfit(7, 2, 2, 4, 5, 4, 0, 3),
                4 => Outfit(6, 5, 7, 7, 3, 3, 3, 0),
                5 => Outfit(8,7,1,0,6,3,4,0),
                6 => Outfit(13,6,4,1,1,1,0,0),
                7 => Outfit(12,1,3,8,7,2,3,1),
                8 => Outfit(15,4,8,10,4,4,2,0),
                _ => Outfit(1, 0, 0, 1, 1, 0, 0, 0)
            };
        }

        AvatarLook Outfit(int shirt, int style, int accent, int hat, int glasses, int badge, int pack, int neck) =>
            With(Wear.Shirt, shirt).With(Wear.Style, style).With(Wear.Accent, accent)
                .With(Wear.Hat, hat).With(Wear.Glasses, glasses).With(Wear.Badge, badge)
                .With(Wear.Pack, pack).With(Wear.Neck, neck);
    }
}
