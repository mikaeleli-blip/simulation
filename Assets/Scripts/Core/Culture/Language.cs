using System;
using System.Collections.Generic;
using System.Text;

namespace Simulation.Cultures
{
    public enum PClass : byte { Stop, Affricate, Fricative, Nasal, Liquid, Glide, Vowel, Diphthong }

    /// <summary>The global phoneme table (language.md §2.1): ~40 sounds, each with a class and one spelling.</summary>
    public static class Phon
    {
        public const byte P = 0, T = 1, K = 2, B = 3, D = 4, G = 5, Q = 6, F = 7, V = 8, S = 9, Z = 10, SH = 11, ZH = 12, TH = 13, H = 14, KH = 15,
                          CH = 16, J = 17, TS = 18, M = 19, N = 20, NG = 21, NY = 22, L = 23, R = 24, Y = 25, W = 26,
                          A = 27, E = 28, I = 29, O = 30, U = 31, AE = 32, OE = 33, AI = 34, AU = 35, EI = 36, OI = 37, OU = 38, Count = 39;
        public static readonly string[] Spell = { "p", "t", "k", "b", "d", "g", "q", "f", "v", "s", "z", "sh", "zh", "th", "h", "kh", "ch", "j", "ts",
                                                  "m", "n", "ng", "ny", "l", "r", "y", "w", "a", "e", "i", "o", "u", "ae", "oe", "ai", "au", "ei", "oi", "ou" };
        public static readonly PClass[] Cls;
        static Phon()
        {
            Cls = new PClass[Count];
            for (byte p = 0; p < Count; p++)
                Cls[p] = p <= Q ? PClass.Stop : p <= KH ? PClass.Fricative : p <= TS ? PClass.Affricate : p <= NY ? PClass.Nasal
                       : p <= R ? PClass.Liquid : p <= W ? PClass.Glide : p <= OE ? PClass.Vowel : PClass.Diphthong;
        }
        public static bool IsV(byte p) => p >= A;
        public static bool IsC(byte p) => p < A;
        public static bool Obstruent(byte p) => p <= TS;
        public static int Son(byte p) => Cls[p] switch { PClass.Stop => 1, PClass.Affricate => 2, PClass.Fricative => 3, PClass.Nasal => 4, PClass.Liquid => 5, PClass.Glide => 6, _ => 7 };
        public static bool Front(byte v) => v == E || v == I || v == AE || v == EI;
        public static bool Back(byte v) => v == O || v == U || v == OU || v == AU || v == OE;
        public static byte Voice(byte p) => p switch { P => B, T => D, K => G, F => V, S => Z, SH => ZH, CH => J, _ => p };
    }

    /// <summary>A sound change (language.md §5.2), applied to every word of a language and to the names it keeps.</summary>
    public struct SoundChange
    {
        public byte Kind, A, B;
        public const byte Voicing = 0, Lenition = 1, FinalVowelLoss = 2, VowelShift = 3, Palatal = 4, ClusterSimp = 5, FinalNasalLoss = 6,
                          InitialSToH = 7, PToF = 8, Monophthong = 9, Epenthesis = 10, HLoss = 11, LiquidMerge = 12, Kinds = 13;
        public string Describe() => Kind switch
        {
            Voicing => "p t k voiced between vowels", Lenition => "b d g softened between vowels", FinalVowelLoss => "final vowels dropped",
            VowelShift => $"{Phon.Spell[A]} became {Phon.Spell[B]}", Palatal => "k became ch before i and e", ClusterSimp => "clusters simplified",
            FinalNasalLoss => "final n and m dropped", InitialSToH => "s became h at the start of words", PToF => "p became f",
            Monophthong => $"{Phon.Spell[A]} became {Phon.Spell[B]}", Epenthesis => "a vowel broke up word-initial clusters",
            HLoss => "h was lost", LiquidMerge => $"{Phon.Spell[A]} became {Phon.Spell[B]}", _ => "?"
        };

        public byte[] Apply(byte[] w)
        {
            var o = new List<byte>(w.Length + 1);
            int n = w.Length;
            for (int i = 0; i < n; i++)
            {
                byte p = w[i];
                bool vBefore = i > 0 && Phon.IsV(w[i - 1]), vAfter = i + 1 < n && Phon.IsV(w[i + 1]);
                switch (Kind)
                {
                    case Voicing: if (vBefore && vAfter && (p == Phon.P || p == Phon.T || p == Phon.K)) p = Phon.Voice(p); break;
                    case Lenition: if (vBefore && vAfter) p = p == Phon.B ? Phon.V : p == Phon.D ? Phon.Z : p == Phon.G ? Phon.H : p; break;
                    case FinalVowelLoss: if (i == n - 1 && Phon.IsV(p) && Syllables(w) >= 2 && i > 0 && Phon.IsC(w[i - 1]) && (i < 2 || Phon.IsV(w[i - 2]))) continue; break;
                    case VowelShift: case Monophthong: case LiquidMerge: if (p == A) p = B; break;
                    case Palatal: if (p == Phon.K && i + 1 < n && (w[i + 1] == Phon.I || w[i + 1] == Phon.E)) p = Phon.CH; break;
                    case ClusterSimp: if (i > 0 && i + 1 < n && Phon.IsC(p) && Phon.IsC(w[i + 1]) && Phon.IsV(w[i - 1]) && Phon.Obstruent(p)) continue; break;
                    case FinalNasalLoss: if (i == n - 1 && (p == Phon.N || p == Phon.M) && n > 2) continue; break;
                    case InitialSToH: if (i == 0 && p == Phon.S && vAfter) p = Phon.H; break;
                    case PToF: if (p == Phon.P) p = Phon.F; break;
                    case Epenthesis: if (i == 1 && Phon.IsC(w[0]) && Phon.IsC(p)) o.Add(B); break;
                    case HLoss: if (p == Phon.H && i > 0) continue; break;
                }
                o.Add(p);
            }
            return Language.Clean(o.ToArray());
        }

        static int Syllables(byte[] w) { int s = 0; foreach (var p in w) if (Phon.IsV(p)) s++; return s; }
    }

    /// <summary>
    /// A generated language (language.md §2): sounds, syllable rules, spelling, a lexicon of ~140 concepts and the
    /// pieces needed for names. Sound depends only on the seed and family history, never on climate or temperament.
    /// </summary>
    public sealed class Language
    {
        public int Id, FamilyId, ParentId = -1; public bool Proto, Dialect;
        public float HearthX, HearthZ;
        public byte[] Cons, Vows; public float[] ConsW, VowW;
        public int Flavours;                       // bit set of LanguageGen.Flavour
        public bool OnsetCC; public float CCRate, CodaChance, FinalCoda, Geminate;
        public byte[] CodaSet;
        public int MinSyl, MaxSyl; public bool Harmony, NasalStop, CSpelling;
        public bool HeadFinal; public int LinkVowel = -1;
        public byte[][] Masc, Fem;                 // gender endings (null: names not gender-marked)
        public byte[] Collective;                  // "people of" suffix (null: compound with the word "people")
        public readonly Dictionary<string, byte[]> Lex = new Dictionary<string, byte[]>();
        public readonly List<SoundChange> Changes = new List<SoundChange>();   // applied since the parent (cognates)
        public string Name;                        // e.g. "Linelre speech"
        public int Speakers;                       // cultures using it

        public byte[] Word(string concept) => Lex.TryGetValue(concept, out var w) ? w : Lex["people"];

        /// <summary>Carry a word of the parent language into this one (cognates of names and gods).</summary>
        public byte[] Evolve(byte[] w) { foreach (var c in Changes) w = c.Apply(w); return w; }

        // ------------------------------------------------------------------ spelling and repair

        public string Spell(byte[] w, bool capital = true)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < w.Length; i++)
            {
                byte p = w[i];
                if (p == Phon.K && CSpelling && i + 1 < w.Length && (w[i + 1] == Phon.A || w[i + 1] == Phon.O || w[i + 1] == Phon.U)) sb.Append('c');
                else sb.Append(Phon.Spell[p]);
            }
            if (capital && sb.Length > 0) sb[0] = char.ToUpperInvariant(sb[0]);
            return sb.ToString();
        }

        /// <summary>Repair what sound changes and joins leave behind: vowel hiatus, spelling ambiguities, banned sequences, long clusters.</summary>
        public static byte[] Clean(byte[] w)
        {
            var o = new List<byte>(w);
            bool changed = true;
            for (int pass = 0; changed && pass < 6; pass++)
            {
                changed = false;
                for (int i = 0; i + 1 < o.Count; i++)
                {
                    byte a = o[i], b = o[i + 1];
                    // vowel + vowel → drop the first
                    if (Phon.IsV(a) && Phon.IsV(b)) { o.RemoveAt(i); changed = true; break; }
                    // a pair that would spell like a digraph (t+h, s+h, k+h, z+h, n+g, n+y, t+s, c+h)
                    if ((b == Phon.H && (a == Phon.T || a == Phon.S || a == Phon.K || a == Phon.Z || a == Phon.P)) || (a == Phon.N && (b == Phon.G || b == Phon.Y)) || (a == Phon.T && b == Phon.S))
                    { o.RemoveAt(i + 1); changed = true; break; }
                    // banned: ji wu yi, identical consonant pairs of glides
                    if ((a == Phon.J && b == Phon.I) || (a == Phon.W && b == Phon.U) || (a == Phon.Y && b == Phon.I)) { o.RemoveAt(i); changed = true; break; }
                    if (a == b && (a == Phon.Y || a == Phon.W || a == Phon.H)) { o.RemoveAt(i); changed = true; break; }
                }
                // ≤ 2 consonants at either end, ≤ 3 inside
                int run = 0;
                for (int i = 0; i < o.Count && !changed; i++)
                {
                    run = Phon.IsC(o[i]) ? run + 1 : 0;
                    int limit = i - run + 1 == 0 || i == o.Count - 1 ? 2 : 3;
                    if (run > limit) { o.RemoveAt(i - 1); changed = true; }
                }
            }
            if (o.Count > 0 && o[0] == Phon.NG) o[0] = Phon.N;
            if (o.Count > 0 && o[0] == Phon.NY && o.Count > 1 && Phon.IsC(o[1])) o.RemoveAt(0);
            return o.ToArray();
        }

        // ------------------------------------------------------------------ compounds and names (language.md §2.5)

        /// <summary>A compound of a modifier and a head in this language's order, with joint repair.</summary>
        public byte[] Compound(byte[] modifier, byte[] head, int maxLen = 12)
        {
            byte[] a = HeadFinal ? modifier : head, b = HeadFinal ? head : modifier;
            var o = new List<byte>(a);
            if (o.Count > 0 && b.Length > 0 && Phon.IsC(o[o.Count - 1]) && Phon.IsC(b[0]))
            {
                if (LinkVowel >= 0) o.Add((byte)LinkVowel);
                else if (o[o.Count - 1] == Phon.N && (b[0] == Phon.P || b[0] == Phon.B)) o[o.Count - 1] = Phon.M;
            }
            o.AddRange(b);
            var w = Clean(o.ToArray());
            if (Spell(w).Length > maxLen && a.Length > 3)
            {
                // clip the first element to its first syllable
                var cut = new List<byte>(); bool v = false;
                foreach (var p in a) { if (v && Phon.IsC(p)) { cut.Add(p); break; } cut.Add(p); if (Phon.IsV(p)) v = true; }
                var o2 = new List<byte>(cut); o2.AddRange(b);
                w = Clean(o2.ToArray());
            }
            return w;
        }

        public byte[] Suffix(byte[] stem, byte[] suffix)
        {
            var o = new List<byte>(stem);
            if (o.Count > 0 && suffix.Length > 0 && Phon.IsV(o[o.Count - 1]) && Phon.IsV(suffix[0])) o.RemoveAt(o.Count - 1);
            else if (o.Count > 0 && suffix.Length > 0 && Phon.IsC(o[o.Count - 1]) && Phon.IsC(suffix[0]) && LinkVowel >= 0) o.Add((byte)LinkVowel);
            o.AddRange(suffix);
            return Clean(o.ToArray());
        }

        /// <summary>"People of X": the collective suffix, or a compound with the word "people".</summary>
        public byte[] PeopleOf(byte[] x) => Collective != null ? Suffix(x, Collective) : Compound(x, Word("people"));
    }

    /// <summary>Concepts of the lexicon seed (language.md §2.4) and English glosses.</summary>
    public static class Lexicon
    {
        // frequency class: F frequent (1 syllable), P place-type (1 syllable, used as suffixes), N normal (1–2)
        public static readonly (string c, char f)[] Concepts =
        {
            ("water",'F'),("river",'P'),("spring",'P'),("well",'P'),("lake",'N'),("sea",'F'),("hill",'P'),("mountain",'N'),("valley",'P'),("wood",'P'),
            ("field",'P'),("island",'P'),("sand",'P'),("ford",'P'),("pass",'P'),("marsh",'P'),("shore",'P'),("home",'P'),("wall",'P'),("market",'N'),
            ("harbour",'P'),("camp",'P'),("shrine",'N'),("road",'N'),("old",'F'),("new",'F'),("big",'F'),("little",'F'),("high",'N'),("low",'N'),
            ("upper",'N'),("lower",'N'),("white",'N'),("red",'N'),("black",'N'),("green",'N'),("gold",'N'),("dry",'N'),("sweet",'N'),("holy",'N'),
            ("true",'N'),("first",'N'),("free",'N'),("cold",'N'),("warm",'N'),("long",'N'),("deep",'N'),("bright",'N'),("sun",'F'),("moon",'N'),
            ("star",'N'),("sky",'F'),("wind",'N'),("storm",'N'),("rain",'N'),("fire",'F'),("stone",'F'),("iron",'N'),("salt",'N'),("tree",'N'),
            ("reed",'N'),("grain",'N'),("ice",'N'),("cloth",'N'),("clay",'N'),("horse",'F'),("cattle",'N'),("sheep",'N'),("goat",'N'),("pig",'N'),
            ("camel",'N'),("deer",'N'),("wolf",'N'),("bear",'N'),("eagle",'N'),("fish",'N'),("serpent",'N'),("people",'N'),("mother",'N'),("father",'N'),
            ("son",'F'),("daughter",'N'),("ancestor",'N'),("friend",'N'),("stranger",'N'),("chief",'N'),("lord",'N'),("priest",'N'),("elder",'N'),("smith",'N'),
            ("god",'F'),("spirit",'N'),("soul",'N'),("dream",'N'),("oath",'N'),("law",'N'),("path",'N'),("truth",'N'),("death",'N'),("bone",'N'),
            ("mask",'N'),("song",'N'),("word",'N'),("feast",'N'),("blade",'N'),("gift",'N'),("peace",'N'),("war",'N'),("strong",'N'),("wise",'N'),
            ("brave",'N'),("guard",'N'),("dawn",'N'),("fate",'N'),("shield",'N'),("hunger",'N'),("flood",'N'),("year",'N'),("battle",'N'),("hand",'N'),
            ("night",'N'),("earth",'N'),("winter",'N'),("hunt",'N'),("healing",'N'),("birth",'N'),("dark",'N'),("light",'N'),("way",'N'),("land",'N'),
        };
        public static readonly string[] Qualities = { "old", "new", "big", "little", "high", "low", "white", "red", "black", "green", "dry", "sweet", "cold", "warm", "long", "deep", "bright", "stone", "salt" };
        public static readonly string[] Animals = { "horse", "cattle", "sheep", "goat", "pig", "deer", "wolf", "bear", "eagle", "fish", "serpent", "reed", "tree" };
        public static readonly string[] NameElements = { "gift", "peace", "war", "strong", "wise", "brave", "guard", "song", "dawn", "fate", "shield", "bright", "true", "free", "star", "fire", "stone", "iron", "wolf", "bear", "eagle", "horse", "sun", "moon", "oath", "friend", "gold", "light" };
        public static string Gloss(string c) => c switch { "cattle" => "cattle", "people" => "people", "sheep" => "sheep", _ => c };
    }

    /// <summary>Makes languages and names (language.md §2–§5).</summary>
    public static class LanguageGen
    {
        public enum Flavour { Open, Heavy, Liquid, Nasal, Sibilant, Fricative, Voiced, Back, Front, Harmony, Geminate, Diphthong, Long, Clipped, Glide, Count }
        static readonly (Flavour, Flavour)[] Incompatible = { (Flavour.Open, Flavour.Heavy), (Flavour.Long, Flavour.Clipped), (Flavour.Front, Flavour.Back), (Flavour.Open, Flavour.Geminate) };

        static readonly byte[] CoreCons = { Phon.M, Phon.N, Phon.T, Phon.K, Phon.L, Phon.S };
        static readonly byte[] ExtraCons = { Phon.B, Phon.D, Phon.G, Phon.Q, Phon.F, Phon.V, Phon.Z, Phon.SH, Phon.ZH, Phon.TH, Phon.H, Phon.KH, Phon.CH, Phon.J, Phon.TS, Phon.NG, Phon.NY, Phon.Y, Phon.W };

        static bool Has(int fl, Flavour f) => (fl & (1 << (int)f)) != 0;

        /// <summary>A new proto-language (family root, lone pocket, emergent clan).</summary>
        public static Language Proto(int id, int family, ulong seed, float x, float z, List<Language> existing)
        {
            Language best = null; int bestScore = -1;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var rng = new Rng(seed, Stream.Language, id, 1000 + attempt);
                var L = Build(id, family, ref rng);
                L.HearthX = x; L.HearthZ = z; L.Proto = true;
                // distinct from unrelated neighbours within 2,000 km: they must not share both sound flavours
                int clash = 0;
                foreach (var o in existing)
                {
                    if (o.FamilyId == family) continue;
                    float dx = o.HearthX - x, dz = o.HearthZ - z;
                    if (dx * dx + dz * dz > 2000f * 2000f) continue;
                    int shared = BitCount(o.Flavours & L.Flavours);
                    if (shared >= 2) clash += 2; else if (shared == 1 && Jaccard(o.Cons, L.Cons) > 0.75f) clash++;
                }
                int score = 100 - clash;
                if (score > bestScore) { best = L; bestScore = score; }
                if (clash == 0) break;
            }
            return best;
        }

        static int BitCount(int v) { int c = 0; while (v != 0) { c += v & 1; v >>= 1; } return c; }
        static float Jaccard(byte[] a, byte[] b)
        {
            var sa = new HashSet<byte>(a); int inter = 0;
            foreach (var x in b) if (sa.Contains(x)) inter++;
            int uni = sa.Count + b.Length - inter;
            return uni > 0 ? (float)inter / uni : 0f;
        }

        static Language Build(int id, int family, ref Rng rng)
        {
            var L = new Language { Id = id, FamilyId = family };
            // flavours: 2 (3 with 20 %), no incompatible pairs
            int fl = 0, want = rng.Chance(0.2f) ? 3 : 2;
            for (int t = 0; t < 40 && BitCount(fl) < want; t++)
            {
                var f = (Flavour)rng.Int((int)Flavour.Count);
                bool bad = false;
                foreach (var (a, b) in Incompatible) if ((f == a && Has(fl, b)) || (f == b && Has(fl, a))) bad = true;
                if (!bad) fl |= 1 << (int)f;
            }
            L.Flavours = fl;
            // consonants: the near-universal core + p 85 %, r 70 % + 5–11 extra, completing series
            var cons = new List<byte>(CoreCons);
            if (rng.Chance(0.85f)) cons.Add(Phon.P);
            if (rng.Chance(0.7f) || Has(fl, Flavour.Liquid)) cons.Add(Phon.R);
            int extra = 5 + rng.Int(7);
            var pool = new List<byte>(ExtraCons);
            for (int t = 0; t < 60 && extra > 0 && pool.Count > 0; t++)
            {
                byte c = pool[rng.Int(pool.Count)];
                float w = 1f;
                if (c == Phon.Q || c == Phon.KH || c == Phon.ZH) w = 0.25f;
                if (Has(fl, Flavour.Voiced) && (c == Phon.B || c == Phon.D || c == Phon.G || c == Phon.Z || c == Phon.V)) w *= 3f;
                if (Has(fl, Flavour.Sibilant) && (c == Phon.SH || c == Phon.Z || c == Phon.TS)) w *= 3f;
                if (Has(fl, Flavour.Fricative) && (c == Phon.F || c == Phon.V || c == Phon.TH || c == Phon.H)) w *= 3f;
                if (Has(fl, Flavour.Back) && (c == Phon.Q || c == Phon.W || c == Phon.H || c == Phon.KH || c == Phon.G)) w *= 3f;
                if (Has(fl, Flavour.Front) && (c == Phon.NY || c == Phon.Y || c == Phon.CH || c == Phon.SH)) w *= 3f;
                if (Has(fl, Flavour.Nasal) && (c == Phon.NG || c == Phon.NY)) w *= 3f;
                if (Has(fl, Flavour.Glide) && (c == Phon.Y || c == Phon.W)) w *= 4f;
                if (!rng.Chance(Math.Min(1f, 0.35f * w))) continue;
                pool.Remove(c); cons.Add(c); extra--;
                // series: b brings d (70 %), d brings b, g brings b or d
                if (c == Phon.B && pool.Contains(Phon.D) && rng.Chance(0.7f)) { pool.Remove(Phon.D); cons.Add(Phon.D); extra--; }
                if (c == Phon.D && pool.Contains(Phon.B) && rng.Chance(0.6f)) { pool.Remove(Phon.B); cons.Add(Phon.B); extra--; }
            }
            L.Cons = cons.ToArray();
            L.ConsW = new float[L.Cons.Length];
            // frequency weights by shuffled rank ∝ 1/rank^0.6, boosted by flavours
            var order = new int[L.Cons.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--) { int j = rng.Int(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            for (int r = 0; r < order.Length; r++)
            {
                byte c = L.Cons[order[r]];
                float w = 1f / (float)Math.Pow(r + 1, 0.6);
                if (Has(fl, Flavour.Liquid) && (c == Phon.L || c == Phon.R)) w *= 4f;
                if (Has(fl, Flavour.Nasal) && (c == Phon.M || c == Phon.N || c == Phon.NG)) w *= 3f;
                if (Has(fl, Flavour.Sibilant) && (c == Phon.S || c == Phon.SH || c == Phon.Z)) w *= 3.5f;
                if (Has(fl, Flavour.Fricative) && (c == Phon.F || c == Phon.V || c == Phon.TH || c == Phon.H)) w *= 2.5f;
                if (Has(fl, Flavour.Voiced) && Phon.Voice(c) == c && c <= Phon.ZH && c != Phon.H) w *= 2.5f;
                if (Has(fl, Flavour.Back) && (c == Phon.K || c == Phon.Q || c == Phon.W || c == Phon.H || c == Phon.G)) w *= 2.5f;
                if (Has(fl, Flavour.Front) && (c == Phon.NY || c == Phon.Y || c == Phon.CH || c == Phon.SH)) w *= 2.5f;
                L.ConsW[order[r]] = w;
            }
            // vowels: a i u + one or two of e/o, 25 % an extra; flavours add diphthongs
            var vows = new List<byte> { Phon.A, Phon.I, Phon.U };
            if (rng.Chance(0.8f)) vows.Add(Phon.E);
            if (rng.Chance(0.8f) || !vows.Contains(Phon.E)) vows.Add(Phon.O);
            if (rng.Chance(0.25f)) vows.Add(rng.Chance(0.5f) ? Phon.AE : Phon.OE);
            if (Has(fl, Flavour.Diphthong)) { var d = new[] { Phon.AI, Phon.AU, Phon.EI, Phon.OI, Phon.OU }; vows.Add(d[rng.Int(5)]); vows.Add(d[rng.Int(5)]); }
            else if (rng.Chance(0.3f)) vows.Add(rng.Chance(0.5f) ? Phon.AI : Phon.AU);
            L.Vows = new HashSet<byte>(vows).ToArrayList();
            L.VowW = new float[L.Vows.Length];
            for (int i = 0; i < L.Vows.Length; i++)
            {
                byte v = L.Vows[i];
                float w = v == Phon.A ? 1.6f : v == Phon.I || v == Phon.U ? 1.1f : Phon.Cls[v] == PClass.Diphthong ? (Has(fl, Flavour.Diphthong) ? 0.6f : 0.25f) : 0.9f;
                if (Has(fl, Flavour.Back) && Phon.Back(v)) w *= 1.8f;
                if (Has(fl, Flavour.Front) && Phon.Front(v)) w *= 1.8f;
                L.VowW[i] = w * rng.Range(0.7f, 1.3f);
            }
            // syllables and codas
            bool open = Has(fl, Flavour.Open), heavy = Has(fl, Flavour.Heavy);
            L.OnsetCC = !open && (Has(fl, Flavour.Liquid) || rng.Chance(0.4f));
            L.CCRate = L.OnsetCC ? rng.Range(0.15f, 0.3f) : 0f;
            var codaSets = new[] { new[] { Phon.N }, new[] { Phon.N, Phon.S }, new[] { Phon.N, Phon.L, Phon.R }, new[] { Phon.M, Phon.N, Phon.L, Phon.R, Phon.S } };
            if (open) { L.CodaSet = Array.Empty<byte>(); L.CodaChance = 0f; L.FinalCoda = 0f; }
            else
            {
                if (heavy) { var any = new List<byte>(); foreach (var c in L.Cons) if (c != Phon.Y && c != Phon.W && c != Phon.H) any.Add(c); L.CodaSet = any.ToArray(); }
                else L.CodaSet = codaSets[rng.Int(codaSets.Length)];
                var cs = new List<byte>(); foreach (var c in L.CodaSet) if (Array.IndexOf(L.Cons, c) >= 0) cs.Add(c);
                if (cs.Count == 0) cs.Add(Phon.N);
                L.CodaSet = cs.ToArray();
                L.CodaChance = heavy ? rng.Range(0.4f, 0.55f) : rng.Range(0.15f, 0.35f);
                L.FinalCoda = Math.Min(0.7f, L.CodaChance + rng.Range(0.05f, 0.25f));
            }
            L.MinSyl = Has(fl, Flavour.Long) ? 2 : 1;
            L.MaxSyl = Has(fl, Flavour.Clipped) ? 2 : Has(fl, Flavour.Long) ? 3 : 2;
            L.Harmony = Has(fl, Flavour.Harmony);
            L.Geminate = Has(fl, Flavour.Geminate) ? 0.25f : 0f;
            L.NasalStop = Has(fl, Flavour.Nasal) || rng.Chance(0.2f);
            L.CSpelling = rng.Chance(0.3f);
            L.HeadFinal = rng.Chance(0.6f);
            L.LinkVowel = rng.Chance(0.4f) ? L.Vows[rng.Int(Math.Min(3, L.Vows.Length))] : -1;
            // lexicon
            var used = new HashSet<string>();
            foreach (var (c, f) in Lexicon.Concepts)
            {
                int syl = f == 'F' || f == 'P' ? 1 : (L.MinSyl + rng.Int(L.MaxSyl - L.MinSyl + 1));
                if (f == 'N' && L.MinSyl == 1 && rng.Chance(0.35f)) syl = 1;
                byte[] w = null;
                for (int t = 0; t < 30; t++)
                {
                    w = Root(L, syl, ref rng);
                    string sp = L.Spell(w, false);
                    if (sp.Length >= 2 && !used.Contains(sp)) { used.Add(sp); break; }
                }
                L.Lex[c] = w;
            }
            // endings and affixes
            if (rng.Chance(0.75f))
            {
                L.Masc = new byte[3][]; L.Fem = new byte[3][];
                for (int i = 0; i < 3; i++) { L.Masc[i] = Ending(L, ref rng); L.Fem[i] = Ending(L, ref rng); }
            }
            L.Collective = rng.Chance(0.5f) ? Ending(L, ref rng) : null;
            return L;
        }

        static byte[] Ending(Language L, ref Rng rng)
        {
            byte v = Pick(L.Vows, L.VowW, ref rng);
            if (Phon.Cls[v] == PClass.Diphthong) v = Phon.A;
            if (L.CodaSet.Length > 0 && rng.Chance(0.5f)) return new[] { v, L.CodaSet[rng.Int(L.CodaSet.Length)] };
            if (rng.Chance(0.4f)) { byte c = Pick(L.Cons, L.ConsW, ref rng); return new[] { c, v }; }
            return new[] { v };
        }

        static byte Pick(byte[] items, float[] w, ref Rng rng)
        {
            float sum = 0f; foreach (var x in w) sum += x;
            float r = rng.Float() * sum;
            for (int i = 0; i < items.Length; i++) { r -= w[i]; if (r <= 0f) return items[i]; }
            return items[items.Length - 1];
        }

        /// <summary>A root of n syllables under the language's phonotactics.</summary>
        public static byte[] Root(Language L, int syl, ref Rng rng)
        {
            var o = new List<byte>();
            int harm = L.Harmony ? (rng.Chance(0.5f) ? 1 : 2) : 0;
            for (int s = 0; s < syl; s++)
            {
                // onset
                if (!(s == 0 && rng.Chance(0.15f)))
                {
                    byte c = Pick(L.Cons, L.ConsW, ref rng);
                    if (s == 0 && c == Phon.NG) c = Phon.N;
                    if (o.Count > 0 && Phon.IsC(o[o.Count - 1]))
                    {
                        // a coda meets an onset: nasal assimilation, no identical pair unless geminate
                        byte prev = o[o.Count - 1];
                        if (prev == c && !(L.Geminate > 0f)) c = Pick(L.Cons, L.ConsW, ref rng);
                        if ((prev == Phon.N || prev == Phon.M) && (c == Phon.P || c == Phon.B)) o[o.Count - 1] = Phon.M;
                    }
                    else if (s > 0 && L.Geminate > 0f && rng.Chance(L.Geminate) && Phon.Obstruent(c) || (s > 0 && L.Geminate > 0f && (c == Phon.L || c == Phon.N) && rng.Chance(L.Geminate))) o.Add(c);
                    else if (s > 0 && L.NasalStop && rng.Chance(0.15f) && (c == Phon.B || c == Phon.D || c == Phon.G))
                        o.Add(c == Phon.B ? Phon.M : Phon.N);
                    o.Add(c);
                    if (L.OnsetCC && rng.Chance(L.CCRate) && Phon.Obstruent(c) && c != Phon.H)
                    {
                        byte liq = Array.IndexOf(L.Cons, Phon.R) >= 0 && rng.Chance(0.6f) ? Phon.R : Phon.L;
                        o.Add(liq);
                    }
                }
                // nucleus (with vowel harmony)
                byte v = Pick(L.Vows, L.VowW, ref rng);
                for (int t = 0; t < 6 && harm != 0 && ((harm == 1 && Phon.Back(v)) || (harm == 2 && Phon.Front(v))); t++) v = Pick(L.Vows, L.VowW, ref rng);
                o.Add(v);
                // coda
                bool last = s == syl - 1;
                if (L.CodaSet.Length > 0 && rng.Chance(last ? L.FinalCoda : L.CodaChance)) o.Add(L.CodaSet[rng.Int(L.CodaSet.Length)]);
            }
            return Language.Clean(o.ToArray());
        }

        /// <summary>A daughter language (sister at Year 1, split, dialect): n sound changes and a share of words replaced.</summary>
        public static Language Daughter(Language parent, int id, int changes, float replace, ulong seed, bool dialect)
        {
            var rng = new Rng(seed, Stream.Language, id, 7);
            var L = new Language
            {
                Id = id, FamilyId = parent.FamilyId, ParentId = parent.Id, Dialect = dialect, HearthX = parent.HearthX, HearthZ = parent.HearthZ,
                Cons = (byte[])parent.Cons.Clone(), ConsW = (float[])parent.ConsW.Clone(), Vows = (byte[])parent.Vows.Clone(), VowW = (float[])parent.VowW.Clone(),
                Flavours = parent.Flavours, OnsetCC = parent.OnsetCC, CCRate = parent.CCRate, CodaSet = parent.CodaSet, CodaChance = parent.CodaChance,
                FinalCoda = parent.FinalCoda, Geminate = parent.Geminate, MinSyl = parent.MinSyl, MaxSyl = parent.MaxSyl, Harmony = parent.Harmony,
                NasalStop = parent.NasalStop, CSpelling = parent.CSpelling, HeadFinal = parent.HeadFinal, LinkVowel = parent.LinkVowel,
                Masc = parent.Masc, Fem = parent.Fem, Collective = parent.Collective
            };
            foreach (var kv in parent.Lex) L.Lex[kv.Key] = kv.Value;
            for (int i = 0; i < changes; i++)
            {
                var ch = RandomChange(L, ref rng);
                L.Changes.Add(ch);
                var keys = new List<string>(L.Lex.Keys);
                foreach (var k in keys) { var w = ch.Apply(L.Lex[k]); if (w.Length >= 2) L.Lex[k] = w; }
                if (L.Masc != null) { L.Masc = Map(L.Masc, ch); L.Fem = Map(L.Fem, ch); }
                if (L.Collective != null) { var c2 = ch.Apply(L.Collective); if (c2.Length > 0) L.Collective = c2; }
                if (L.LinkVowel >= 0) { var lv = ch.Apply(new[] { (byte)L.LinkVowel }); L.LinkVowel = lv.Length == 1 ? lv[0] : L.LinkVowel; }
            }
            RebuildInventory(L);
            // word replacement: new roots for a share of the lexicon
            foreach (var (c, f) in Lexicon.Concepts)
                if (rng.Chance(replace)) L.Lex[c] = Root(L, f == 'F' || f == 'P' ? 1 : L.MinSyl + rng.Int(L.MaxSyl - L.MinSyl + 1), ref rng);
            return L;
        }

        static byte[][] Map(byte[][] e, SoundChange ch) { var o = new byte[e.Length][]; for (int i = 0; i < e.Length; i++) { var w = ch.Apply(e[i]); o[i] = w.Length > 0 ? w : e[i]; } return o; }

        /// <summary>After sound changes the sounds actually used are what the language has now.</summary>
        static void RebuildInventory(Language L)
        {
            var cnt = new Dictionary<byte, int>();
            foreach (var w in L.Lex.Values) foreach (var p in w) cnt[p] = cnt.TryGetValue(p, out int k) ? k + 1 : 1;
            var cons = new List<byte>(); var cw = new List<float>(); var vows = new List<byte>(); var vw = new List<float>();
            foreach (var kv in cnt)
            {
                if (Phon.IsC(kv.Key)) { cons.Add(kv.Key); cw.Add(kv.Value); }
                else { vows.Add(kv.Key); vw.Add(kv.Value); }
            }
            if (cons.Count >= 6) { L.Cons = cons.ToArray(); L.ConsW = cw.ToArray(); }
            if (vows.Count >= 3) { L.Vows = vows.ToArray(); L.VowW = vw.ToArray(); }
            var cs = new List<byte>(); foreach (var c in L.CodaSet) if (cnt.ContainsKey(c)) cs.Add(c);
            if (L.CodaSet.Length > 0 && cs.Count == 0) cs.Add(L.Cons[0]);
            L.CodaSet = cs.ToArray();
        }

        static SoundChange RandomChange(Language L, ref Rng rng)
        {
            for (int t = 0; t < 20; t++)
            {
                byte k = (byte)rng.Int(SoundChange.Kinds);
                var ch = new SoundChange { Kind = k };
                switch (k)
                {
                    case SoundChange.VowelShift:
                    {
                        byte a = L.Vows[rng.Int(L.Vows.Length)];
                        if (Phon.Cls[a] == PClass.Diphthong) continue;
                        byte[] targets = a == Phon.A ? new[] { Phon.E, Phon.O, Phon.AE } : a == Phon.E ? new[] { Phon.I, Phon.AE } : a == Phon.O ? new[] { Phon.U, Phon.OE } : a == Phon.U ? new[] { Phon.O, Phon.OU } : a == Phon.I ? new[] { Phon.E, Phon.EI } : new[] { Phon.E, Phon.O };
                        ch.A = a; ch.B = targets[rng.Int(targets.Length)]; break;
                    }
                    case SoundChange.Monophthong:
                    {
                        byte d = 0; foreach (var v in L.Vows) if (Phon.Cls[v] == PClass.Diphthong) d = v;
                        if (d == 0) continue;
                        ch.A = d; ch.B = d == Phon.AI || d == Phon.EI ? Phon.E : Phon.O; break;
                    }
                    case SoundChange.LiquidMerge:
                        if (Array.IndexOf(L.Cons, Phon.R) < 0) continue;
                        if (rng.Chance(0.5f)) { ch.A = Phon.R; ch.B = Phon.L; } else { ch.A = Phon.L; ch.B = Phon.R; }
                        break;
                    case SoundChange.Epenthesis:
                        if (!L.OnsetCC) continue;
                        ch.B = L.Vows[0]; break;
                    case SoundChange.Palatal:
                        if (Array.IndexOf(L.Cons, Phon.K) < 0) continue;
                        break;
                    case SoundChange.PToF:
                        if (Array.IndexOf(L.Cons, Phon.P) < 0 || Array.IndexOf(L.Cons, Phon.F) >= 0) continue;
                        break;
                    case SoundChange.HLoss:
                        if (Array.IndexOf(L.Cons, Phon.H) < 0) continue;
                        break;
                    case SoundChange.FinalVowelLoss:
                        if ((L.Flavours & (1 << (int)Flavour.Open)) != 0) continue;
                        break;
                }
                return ch;
            }
            return new SoundChange { Kind = SoundChange.Voicing };
        }

        // ------------------------------------------------------------------ name filters (language.md §3.2–3.3)

        static readonly string[] BadEnds = { "grad", "gorod", "burg", "berg", "borg", "heim", "dorf", "ville", "polis", "stan", "abad", "pur", "pura", "nagar", "shima", "yama",
                                             "sson", "son", "vich", "vic", "escu", "oglu", "shvili", "ova", "ovo", "sky", "ski", "ton", "ham", "chester", "wick", "ingen", "ingham", "land", "shire", "ford" };
        static readonly string[] BadStarts = { "mac", "mc", "van", "von", "ibn", "abu" };
        static readonly HashSet<string> Banned = new HashSet<string>(new[]
        {
            // real places and peoples
            "rome","roma","paris","london","berlin","moscow","cairo","delhi","tokyo","kyoto","osaka","china","india","japan","korea","egypt","israel","iran","iraq",
            "syria","peru","chile","cuba","mali","chad","oman","yemen","nepal","laos","benin","ghana","kenya","libya","niger","sudan","spain","italy","malta","wales",
            "texas","utah","ohio","iowa","maine","sparta","athens","troy","babylon","sumer","akkad","persia","carthage","tunis","rabat","lima","quito","oslo","riga",
            "kiev","kyiv","minsk","sofia","milan","turin","genoa","napoli","nice","lyon","bonn","basel","bern","zurich","dublin","cork","york","bath","leeds",
            "maya","inca","aztec","zulu","maori","inuit","sami","celt","gaul","saxon","viking","mongol","tatar","hun","goth","tamil","thai","lao","kurd","turk","arab","jew",
            // gods, figures and titles
            "zeus","hera","odin","thor","loki","freya","frigg","baldur","isis","osiris","horus","anubis","shiva","vishnu","brahma","kali","rama","krishna","buddha",
            "allah","yahweh","jesus","christ","mary","moses","abraham","jacob","isaac","satan","lucifer","apollo","athena","ares","hades","kronos","gaia","mars","venus",
            "jupiter","juno","diana","pan","amun","aten","ptah","enki","enlil","ishtar","marduk","baal","odin","tyr","khan","sultan","pharaoh","tsar","czar","shah","emir",
            "rajah","kaiser","caesar","pope","lama","guru","imam","rabbi",
            // famous fiction
            "gondor","mordor","rohan","shire","narnia","hogwarts","tatooine","vulcan","klingon","sauron","gandalf","frodo","arwen","aragorn","sith","jedi","dune",
            "arrakis","westeros","elric","conan","tolkien",
            // offensive and comic
            "shit","fuck","cunt","cock","dick","piss","crap","slut","whore","bitch","bastard","nigger","nigga","faggot","fag","rape","anus","penis","porn","sex","tits",
            "fat","bum","poo","pee","butt","fart","poop","puke","nob","wee","willy","booby","boob","dung","snot",
            // common short English words that read wrong as names
            "man","men","son","sun","kin","tan","ban","pan","can","fan","ran","van","den","hen","pen","ten","bin","din","fin","gin","pin","sin","tin","win","bone",
            "tone","lone","dune","rune","tune","line","mine","pine","wine","dine","fine","mane","tale","bale","sale","pale","male","kale","rose","nose","hose","dose",
            "home","dome","tome","some","come","rome","lame","name","game","same","tame","fame","bake","cake","lake","make","rake","take","wake","sake","bike","like",
            "hike","pike","mike","nike","joke","poke","woke","duke","nuke","cute","mute","lute","rude","nude","dude","made","fade","jade","wade","ride","side","tide",
            "wide","hide","bide","code","mode","node","rode","lode","note","vote","dote","tote","mole","hole","pole","role","sole","bole","dole","tile","mile","pile",
            "file","vile","bile","rile","kilo","halo","solo","polo","silo","milo","dodo","lima","coma","soma","tuba","sofa","diva","lava","java","nova","tina","dana",
            "anna","lisa","sara","nina","emma","ella","ava","mia","zoe","eva","ana","ian","sam","tom","tim","bob","ben","dan","jim","jon","ted","ken","ron","don","lee",
            "kim","kate","jane","june","rosa","rita","mona","nora","dora","vera","lena","lola","nana","papa","mama","baba","dada","yoyo","tutu","lulu","kiki","coco",
        });

        public static bool Acceptable(string s)
        {
            string l = s.ToLowerInvariant();
            if (l.Length < 3 || l.Length > 13) return false;
            if (Banned.Contains(l)) return false;
            foreach (var e in BadEnds) if (l.Length > e.Length + 1 && l.EndsWith(e, StringComparison.Ordinal)) return false;
            foreach (var b in BadStarts) if (l.StartsWith(b, StringComparison.Ordinal)) return false;
            if (l.StartsWith("al", StringComparison.Ordinal) && l.Length > 2 && "aeiouy".IndexOf(l[2]) < 0) return false;
            // no letter three times in a row; no run of three vowel letters
            for (int i = 2; i < l.Length; i++)
            {
                if (l[i] == l[i - 1] && l[i] == l[i - 2]) return false;
                if (IsVowelLetter(l[i]) && IsVowelLetter(l[i - 1]) && IsVowelLetter(l[i - 2])) return false;
            }
            // edit distance ≤ 1 from a famous name
            foreach (var f in Famous) if (Math.Abs(f.Length - l.Length) <= 1 && Edit1(f, l)) return false;
            return true;
        }

        static readonly string[] Famous = { "zeus", "odin", "thor", "loki", "allah", "jesus", "christ", "buddha", "shiva", "vishnu", "krishna", "moses", "athens", "sparta",
                                            "babylon", "egypt", "persia", "gondor", "mordor", "sauron", "london", "paris", "berlin", "moscow", "tokyo", "india", "china" };
        static bool IsVowelLetter(char c) => c == 'a' || c == 'e' || c == 'i' || c == 'o' || c == 'u';
        static bool Edit1(string a, string b)
        {
            if (a == b) return true;
            if (a.Length == b.Length) { int d = 0; for (int i = 0; i < a.Length; i++) if (a[i] != b[i] && ++d > 1) return false; return true; }
            if (a.Length > b.Length) (a, b) = (b, a);
            int x = 0, y = 0; bool skip = false;
            while (x < a.Length && y < b.Length) { if (a[x] == b[y]) { x++; y++; } else { if (skip) return false; skip = true; y++; } }
            return true;
        }

        public static int EditDistance(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }

        // ------------------------------------------------------------------ names (language.md §4)

        /// <summary>A given name: one or two name elements and a gender ending.</summary>
        public static (byte[] ph, string name, string gloss) GivenName(Language L, bool female, float display, ref Rng rng)
        {
            for (int t = 0; t < 16; t++)
            {
                string e1 = Lexicon.NameElements[rng.Int(Lexicon.NameElements.Length)];
                byte[] w = L.Word(e1); string gloss = e1;
                if (rng.Chance(0.25f + 0.3f * Math.Max(0f, display)))
                {
                    string e2 = Lexicon.NameElements[rng.Int(Lexicon.NameElements.Length)];
                    if (e2 != e1) { w = L.Compound(L.Word(e1), L.Word(e2), 9); gloss = e1 + "-" + e2; }
                }
                var ends = female ? L.Fem : L.Masc;
                if (ends != null) w = L.Suffix(w, ends[rng.Int(ends.Length)]);
                string s = L.Spell(w);
                if (s.Length >= 3 && s.Length <= 9 && Acceptable(s)) return (w, s, gloss);
            }
            var r = Root(L, 2, ref rng);
            return (r, L.Spell(r), "a name");
        }

        public static string PlaceWord(string site) => site;

        /// <summary>A culture's autonym (language.md §4.3).</summary>
        public static (byte[] ph, string name, string gloss) Autonym(Language L, string themeConcept, string feature, byte[] founder, string founderName, ref Rng rng)
        {
            for (int t = 0; t < 16; t++)
            {
                float r = rng.Float(); byte[] w; string gloss;
                if (r < 0.4f) { string c = rng.Chance(0.6f) ? themeConcept : feature; w = L.PeopleOf(L.Word(c)); gloss = $"{c}-people"; }
                else if (r < 0.65f) { w = L.Collective != null ? L.Suffix(L.Word("people"), L.Collective) : L.Word("people"); gloss = "the people"; }
                else if (r < 0.85f && founder != null) { w = L.PeopleOf(founder); gloss = $"{founderName}'s people"; }
                else { string q = new[] { "true", "first", "free" }[rng.Int(3)]; w = L.Compound(L.Word(q), L.Word("people"), 11); gloss = $"the {q} people"; }
                string s = L.Spell(w);
                if (s.Length >= 4 && s.Length <= 11 && Acceptable(s)) return (w, s, gloss);
            }
            var x = L.Compound(L.Word(themeConcept), L.Word("people"), 11);
            return (x, L.Spell(x), $"{themeConcept}-people");
        }

        /// <summary>A settlement name: [qualifier] + specific + place-type word, with its meaning (language.md §4.2).</summary>
        public static (byte[] ph, string name, string gloss) PlaceName(Language L, in PlaceCtx p, ref Rng rng)
        {
            for (int t = 0; t < 12; t++)
            {
                float r = rng.Float(); byte[] w; string gloss;
                string site = p.SiteWords[rng.Int(p.SiteWords.Length)];
                float founderW = 0.20f * (1f + 0.5f * p.Hierarchy) * (1f + 0.3f * p.Kinship), motherW = p.Mother != null ? 0.15f : 0f, sacredW = 0.05f * (1f + 0.6f * p.Piety);
                float themeW = 0.10f, natureW = 0.10f, siteW = 0.35f, fnW = p.Function != null ? 0.15f : 0f;
                float total = founderW + motherW + sacredW + themeW + natureW + siteW + fnW;
                r *= total;
                if ((r -= fnW) < 0f) { w = L.Compound(L.Word(p.Function), L.Word(site)); gloss = $"{p.Function} {site}"; }
                else if ((r -= motherW) < 0f)
                {
                    string q = p.SameRiver && rng.Chance(0.4f) ? (rng.Chance(0.5f) ? "upper" : "lower") : (rng.Chance(0.7f) ? "new" : "little");
                    w = L.Compound(L.Word(q), p.Mother, 13); gloss = $"{q} {p.MotherName}";
                }
                else if ((r -= founderW) < 0f && p.Founder != null) { w = L.Compound(p.Founder, L.Word(site)); gloss = $"{p.FounderName}'s {site}"; }
                else if ((r -= sacredW) < 0f) { string h = rng.Chance(0.5f) ? "holy" : "god"; w = L.Compound(L.Word(h), L.Word(site)); gloss = h == "holy" ? $"holy {site}" : $"god's {site}"; }
                else if ((r -= themeW) < 0f) { w = L.Compound(L.Word(p.ThemeConcept), L.Word(site)); gloss = $"{p.ThemeConcept} {site}"; }
                else if ((r -= natureW) < 0f) { string a = p.Animals[rng.Int(p.Animals.Length)]; w = L.Compound(L.Word(a), L.Word(site)); gloss = $"{a} {site}"; }
                else { string q = p.Qualities[rng.Int(p.Qualities.Length)]; w = L.Compound(L.Word(q), L.Word(site)); gloss = $"{q} {site}"; }
                string s = L.Spell(w);
                if (s.Length >= 4 && s.Length <= 13 && Acceptable(s) && (p.Taken == null || p.Taken(s))) return (w, s, gloss);
            }
            // fallback: founder or quality + home, with a little suffix
            var f = L.Compound(L.Word(p.Qualities[rng.Int(p.Qualities.Length)]), L.Word("home"));
            f = L.Suffix(f, Root(L, 1, ref rng));
            return (f, L.Spell(f), "home");
        }

        public struct PlaceCtx
        {
            public string[] SiteWords, Qualities, Animals; public string ThemeConcept, Function;
            public byte[] Founder, Mother; public string FounderName, MotherName; public bool SameRiver;
            public float Hierarchy, Kinship, Piety;
            public Func<string, bool> Taken;      // true if the name is free here
        }

        /// <summary>A god's name from a domain word, with a title (mother, father, lord) for the chief gods.</summary>
        public static (byte[] ph, string name) DeityName(Language L, string concept, int gender, int rank, ref Rng rng)
        {
            for (int t = 0; t < 12; t++)
            {
                byte[] w = L.Word(concept);
                if (rank == 0 && rng.Chance(0.5f)) w = L.Compound(w, L.Word(gender == 1 ? "mother" : gender == 0 ? "father" : "lord"), 11);
                else if (rng.Chance(0.6f)) w = L.Suffix(w, Root(L, 1, ref rng));
                else w = L.Compound(w, L.Word("god"), 11);
                string s = L.Spell(w);
                if (s.Length >= 4 && s.Length <= 11 && Acceptable(s)) return (w, s);
            }
            var r = Root(L, 3, ref rng); return (r, L.Spell(r));
        }
    }

    static class ArrayExt
    {
        public static byte[] ToArrayList(this HashSet<byte> s) { var a = new byte[s.Count]; s.CopyTo(a); Array.Sort(a); return a; }
    }
}
