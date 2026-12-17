using System;
using System.Collections.Generic;
using System.Text;

namespace Simulation.Settlements
{
    /// <summary>
    /// PLACEHOLDER peoples until culture.md / language.md are built: a map colour, a house style and a throw-away
    /// sound set so neighbouring names feel related. Daughter villages keep their mother's people.
    /// </summary>
    public sealed class PeopleStub
    {
        public int Id;
        public float Hue, Sat, Val;
        public Silhouette Sil;
        public int SoundSet;
        public float HomeX, HomeZ;
    }

    public static class PlaceNames
    {
        static readonly string[][] Onsets = { new[] { "b", "d", "g", "k", "l", "m", "n", "r", "s", "t", "v" }, new[] { "h", "k", "q", "s", "z", "t", "m", "n", "y" },
                                              new[] { "th", "f", "l", "r", "s", "w", "g", "b", "d" }, new[] { "ch", "k", "l", "m", "n", "p", "t", "y", "s" },
                                              new[] { "br", "d", "gr", "k", "l", "m", "r", "st", "v", "h" }, new[] { "s", "t", "n", "m", "r", "j", "k", "p" } };
        static readonly string[][] Vowels = { new[] { "a", "e", "i", "o", "u" }, new[] { "a", "ai", "e", "i", "u" }, new[] { "a", "e", "o", "ea", "y" },
                                              new[] { "a", "i", "o", "u", "ae" }, new[] { "a", "e", "i", "o", "au" }, new[] { "a", "i", "u", "e", "ia" } };
        static readonly string[][] Codas = { new[] { "", "", "n", "r", "l", "s" }, new[] { "", "", "", "m", "n", "r" }, new[] { "", "n", "rd", "th", "l", "s" },
                                             new[] { "", "", "k", "n", "ng", "l" }, new[] { "", "n", "rn", "st", "l", "m" }, new[] { "", "", "n", "sh", "r" } };
        public const int Sets = 6;

        public static string Make(int soundSet, ref Rng rng)
        {
            var on = Onsets[soundSet % Sets]; var vo = Vowels[soundSet % Sets]; var co = Codas[soundSet % Sets];
            int syl = rng.Float() < 0.55f ? 2 : (rng.Float() < 0.7f ? 3 : 1);
            var s = new StringBuilder();
            for (int k = 0; k < syl; k++)
            {
                s.Append(on[rng.Int(on.Length)]);
                s.Append(vo[rng.Int(vo.Length)]);
                if (k == syl - 1 || rng.Float() < 0.25f) s.Append(co[rng.Int(co.Length)]);
            }
            string n = s.ToString();
            if (n.Length < 3) n += vo[rng.Int(vo.Length)] + "n";
            return char.ToUpperInvariant(n[0]) + n.Substring(1);
        }

        public static PeopleStub NewPeople(List<PeopleStub> list, float x, float z, Weather.CropRegime regime, Biome biome, ref Rng rng)
        {
            var p = new PeopleStub { Id = list.Count, HomeX = x, HomeZ = z };
            p.Hue = (0.13f + list.Count * 0.61803f) % 1f;
            p.Sat = 0.45f + 0.15f * rng.Float();
            p.Val = 0.62f + 0.12f * rng.Float();
            p.SoundSet = rng.Int(Sets);
            float r = rng.Float();
            switch (biome)
            {
                case Biome.Mediterranean: case Biome.Desert: case Biome.Savanna: case Biome.SubtropicalForest:
                    p.Sil = r < 0.5f ? Silhouette.Flat : Silhouette.Dome; break;
                case Biome.Steppe: p.Sil = r < 0.7f ? Silhouette.Round : Silhouette.Pitched; break;
                default: p.Sil = r < 0.8f ? Silhouette.Pitched : Silhouette.Round; break;
            }
            list.Add(p);
            return p;
        }
    }
}
