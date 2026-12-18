using System;
using System.Collections.Generic;
using System.Text;
using Simulation.Settlements;

namespace Simulation.Cultures
{
    /// <summary>A remembered event of a people (culture.md §1.5): a name in their tongue and its meaning.</summary>
    public sealed class Legend { public int Year; public MemoryKind Kind; public string Name, Gloss; public float X, Z; }

    /// <summary>Behaviour multipliers cached per culture (culture.md §4.1, the first build's subset).</summary>
    public struct CultureEffects
    {
        public float FoundingEager, LeapMult, FissionMult, KinAidShare, SellMult, RaidMult, MigrationMult, ReserveMonths, ClearingMult, Sanitation;
        public bool PalisadeFirst;
        public static CultureEffects Neutral => new CultureEffects { FoundingEager = 1f, LeapMult = 1f, FissionMult = 1f, KinAidShare = 0.2f, SellMult = 1f, RaidMult = 1f, MigrationMult = 1f, ClearingMult = 1f };
    }

    /// <summary>A people's shared way of life (culture.md §1): values, themes, customs, look, memory and its tongue and faith.</summary>
    public sealed class Culture
    {
        public int Id, FamilyId, GroupId, ParentId = -1; public CultureOrigin Origin; public int BirthYear, DeathYear; public bool Hidden, Dead;
        public float HearthX, HearthZ; public Lifestyle Life;
        public readonly float[] Axes = new float[16];
        public readonly float[] Env = new float[(int)Cultures.Env.Count];
        public Theme Primary, Secondary;
        public readonly int[] Core = new int[CustomTable.CoreSlots];
        public readonly Reason[] CoreWhy = new Reason[CustomTable.CoreSlots];
        public readonly List<int> Flavour = new List<int>();
        public string TabooAnimal = "pigs";
        public readonly float[] Memory = new float[12];
        public readonly List<Legend> Legends = new List<Legend>();
        public int LanguageId = -1, FaithId = -1;
        public byte[] NamePh; public string Name, Gloss; public int PeopleOf = -1;   // a branch names the people it belongs to
        public float Hue, Sat, Val; public Silhouette Sil; public string Banner;
        public int Population, Settlements, Centre = -1; public float UrbanPop, CentreX, CentreZ;
        public CultureEffects E = CultureEffects.Neutral;
        public int LastSplitYear = -9999, LastChangeYear = -9999;

        public float A(Axis a) => Axes[(int)a];
        public bool Has(string key)
        {
            if (!CustomTable.TryId(key, out int id)) return false;
            foreach (var c in Core) if (c == id) return true;
            return Flavour.Contains(id);
        }
        public IEnumerable<int> AllCustoms() { foreach (var c in Core) if (c >= 0) yield return c; foreach (var f in Flavour) yield return f; }
        public string CustomText(int id) => string.Format(CustomTable.Get(id).Text, TabooAnimal);
    }

    /// <summary>The birth pipeline (culture.md §2.3–§2.5) and the descriptions of a culture.</summary>
    public static class CultureGen
    {
        // ------------------------------------------------------------------ environment pulls (§2.2)

        public static void EnvPull(float[] env, float[] into)
        {
            Array.Clear(into, 0, 16);
            float E(Env e) => env[(int)e];
            void P(Axis a, float v) => into[(int)a] += v;
            bool nomad = E(Env.Nomad) >= 0.5f;
            float plough = E(Env.Plough);
            P(Axis.Gender, 0.20f * plough); P(Axis.Property, 0.10f * plough);
            float mon = E(Env.Monsoon); P(Axis.Collective, 0.20f * mon); P(Axis.Tightness, 0.10f * mon); P(Axis.Hierarchy, 0.05f * mon);
            float oa = E(Env.Oasis); P(Axis.Collective, 0.20f * oa); P(Axis.Hierarchy, 0.10f * oa); P(Axis.Tightness, 0.10f * oa); P(Axis.Display, -0.10f * oa);
            float pa = Math.Max(E(Env.Pastoral) * (nomad ? 1f : 0.6f), nomad ? 1f : 0f);
            P(Axis.Honour, 0.25f * pa); P(Axis.Martial, 0.15f * pa); P(Axis.Kinship, 0.15f * pa); P(Axis.Gender, 0.10f * pa); P(Axis.Mobility, (nomad ? 0.35f : 0.10f) * pa);
            float fo = E(Env.Forager); P(Axis.Hierarchy, -0.20f * fo); P(Axis.Collective, 0.15f * fo); P(Axis.Wildness, 0.25f * fo); P(Axis.Mobility, 0.25f * fo);
            float fr = Math.Max(0f, (E(Env.Forest) - 0.6f) / 0.4f); P(Axis.Wildness, 0.15f * fr); P(Axis.Hierarchy, -0.05f * fr);
            float co = E(Env.Coast); P(Axis.Commerce, 0.15f * co); P(Axis.Openness, 0.15f * co); P(Axis.Mobility, 0.05f * co);
            float ri = E(Env.River); P(Axis.Commerce, 0.10f * ri); P(Axis.Openness, 0.10f * ri);
            float mo = E(Env.Mountain); P(Axis.Tradition, 0.15f * mo); P(Axis.Openness, -0.15f * mo); P(Axis.Honour, 0.10f * mo); P(Axis.Kinship, 0.10f * mo);
            float cd = E(Env.Cold); P(Axis.Collective, 0.10f * cd); P(Axis.Display, 0.05f * cd); P(Axis.Tightness, 0.05f * cd);
            float ww = E(Env.WarmWet); P(Axis.Tightness, 0.10f * ww); P(Axis.Openness, -0.10f * ww); P(Axis.Collective, 0.10f * ww);
            float cr = E(Env.CropRisk); P(Axis.Tightness, 0.15f * cr); P(Axis.Collective, 0.10f * cr); P(Axis.Piety, 0.05f * cr); P(Axis.Display, -0.10f * cr);
            float rich = E(Env.Richness); P(Axis.Display, 0.15f * rich); P(Axis.Hierarchy, 0.05f * rich); P(Axis.Openness, 0.05f * rich);
            float iso = E(Env.Isolation); P(Axis.Tradition, 0.15f * iso); P(Axis.Openness, -0.10f * iso);
            float fn = E(Env.Frontier); P(Axis.Martial, 0.15f * fn); P(Axis.Tightness, 0.10f * fn); P(Axis.Collective, 0.05f * fn);
            for (int a = 0; a < 16; a++) into[a] = Math.Max(-0.35f, Math.Min(0.35f, into[a]));
        }

        /// <summary>The strongest kind of land (language.md EnvClass): desert, steppe, forest, coast, mountain, monsoon, cold, river plain.</summary>
        public static int EnvClass(float[] env)
        {
            var s = new[] { env[(int)Env.Arid], 0.5f * (env[(int)Env.Open] + env[(int)Env.Pastoral]), env[(int)Env.Forest], env[(int)Env.Coast],
                            env[(int)Env.Mountain], 0.5f * (env[(int)Env.WarmWet] + env[(int)Env.Monsoon]), env[(int)Env.Cold], Math.Max(env[(int)Env.River], env[(int)Env.Floodplain]) };
            int best = 0; for (int i = 1; i < s.Length; i++) if (s[i] > s[best]) best = i;
            return best;
        }
        public static readonly string[] EnvClassWord = { "desert", "steppe", "forest", "coast", "mountain", "monsoon", "cold", "river" };
        public static readonly string[] EnvClassConcept = { "sand", "field", "wood", "shore", "mountain", "rain", "ice", "river" };

        // ------------------------------------------------------------------ correlated noise (§2.3 step 1)

        static readonly float[,] Chol = BuildCholesky();
        static float[,] BuildCholesky()
        {
            var c = new double[16, 16];
            for (int i = 0; i < 16; i++) c[i, i] = 1.0;
            void R(Axis a, Axis b, double r) { c[(int)a, (int)b] = r; c[(int)b, (int)a] = r; }
            R(Axis.Tradition, Axis.Tightness, 0.4); R(Axis.Openness, Axis.Commerce, 0.4); R(Axis.Honour, Axis.Martial, 0.4); R(Axis.Collective, Axis.Property, -0.5);
            R(Axis.Openness, Axis.Tightness, -0.3); R(Axis.Honour, Axis.Kinship, 0.3); R(Axis.Hierarchy, Axis.Display, 0.3); R(Axis.Mobility, Axis.Property, -0.3);
            R(Axis.Kinship, Axis.Openness, -0.2); R(Axis.Learning, Axis.Tradition, -0.2); R(Axis.Piety, Axis.Tightness, 0.2); R(Axis.Hierarchy, Axis.Gender, 0.15);
            // ridge until positive definite
            for (double ridge = 0; ridge < 1.0; ridge += 0.05)
            {
                var L = new double[16, 16]; bool ok = true;
                for (int i = 0; i < 16 && ok; i++)
                    for (int j = 0; j <= i; j++)
                    {
                        double sum = c[i, j] + (i == j ? ridge : 0);
                        for (int k = 0; k < j; k++) sum -= L[i, k] * L[j, k];
                        if (i == j) { if (sum <= 1e-9) { ok = false; break; } L[i, i] = Math.Sqrt(sum); }
                        else L[i, j] = sum / L[j, j];
                    }
                if (!ok) continue;
                var f = new float[16, 16];
                for (int i = 0; i < 16; i++) { double norm = 0; for (int k = 0; k <= i; k++) norm += L[i, k] * L[i, k]; norm = Math.Sqrt(norm); for (int k = 0; k <= i; k++) f[i, k] = (float)(L[i, k] / norm); }
                return f;
            }
            var id = new float[16, 16]; for (int i = 0; i < 16; i++) id[i, i] = 1f; return id;
        }

        static void Noise(float sigma, float[] into, ref Rng rng)
        {
            var z = new float[16];
            for (int i = 0; i < 16; i++) z[i] = rng.Normal();
            for (int i = 0; i < 16; i++) { float s = 0f; for (int k = 0; k <= i; k++) s += Chol[i, k] * z[k]; into[i] += sigma * s; }
        }

        // ------------------------------------------------------------------ distance (§2.5)

        public static float Distance(Culture a, Culture b)
        {
            float rms = 0f; for (int i = 0; i < 16; i++) { float d = a.Axes[i] - b.Axes[i]; rms += d * d; }
            rms = (float)Math.Sqrt(rms / 16f);
            int diff = 0; for (int i = 0; i < CustomTable.CoreSlots; i++) if (a.Core[i] != b.Core[i]) diff++;
            return rms + diff / 14f + (a.Primary != b.Primary ? 0.3f : 0f) + (a.Secondary != b.Secondary ? 0.15f : 0f);
        }
        public static float Similarity(Culture a, Culture b) => Math.Max(0f, Math.Min(1f, 1f - Distance(a, b) / 2f));

        // ------------------------------------------------------------------ birth

        public sealed class BirthArgs
        {
            public int Id, Year; public CultureOrigin Origin; public Culture Parent; public float[] Env; public Lifestyle Life;
            public float Sigma; public float[] Memory; public float X, Z; public bool Branch, Sibling; public ulong Seed;
            public List<Culture> Living; public int FamilyId, GroupId;
        }

        public static Culture Birth(BirthArgs b)
        {
            var rng = new Rng(b.Seed, Stream.Culture, b.Id, b.Year);
            var c = new Culture { Id = b.Id, Origin = b.Origin, BirthYear = b.Year, HearthX = b.X, HearthZ = b.Z, Life = b.Life, ParentId = b.Parent?.Id ?? -1, FamilyId = b.FamilyId, GroupId = b.GroupId };
            Array.Copy(b.Env, c.Env, c.Env.Length);
            if (b.Memory != null) Array.Copy(b.Memory, c.Memory, 12);
            // 1. axes: parent + land pull − parent's land pull + history + correlated noise
            var pull = new float[16]; EnvPull(c.Env, pull);
            var ppull = new float[16]; if (b.Parent != null) EnvPull(b.Parent.Env, ppull);
            for (int a = 0; a < 16; a++) c.Axes[a] = (b.Parent?.Axes[a] ?? 0f) + pull[a] - ppull[a];
            if (b.Parent == null) HistoryPull(c.Memory, c.Axes);        // a parent's values already carry its history
            Noise(b.Sigma, c.Axes, ref rng);
            for (int a = 0; a < 16; a++) c.Axes[a] = Math.Max(-0.95f, Math.Min(0.95f, c.Axes[a]));
            var ctx = Ctx(c);
            // 2. themes
            if (b.Branch && b.Parent != null) { c.Primary = b.Parent.Primary; c.Secondary = rng.Chance(0.85f) ? b.Parent.Secondary : PickTheme(c, ctx, b.Living, c.Primary, ref rng); }
            else if (b.Origin == CultureOrigin.Split && b.Parent != null)
            {
                c.Primary = rng.Chance(0.7f) && ThemeFeasible(b.Parent.Primary, ctx) ? b.Parent.Primary : PickTheme(c, ctx, b.Living, (Theme)255, ref rng);
                c.Secondary = rng.Chance(0.5f) && b.Parent.Secondary != c.Primary ? b.Parent.Secondary : PickTheme(c, ctx, b.Living, c.Primary, ref rng);
            }
            else { c.Primary = PickTheme(c, ctx, b.Living, (Theme)255, ref rng); c.Secondary = PickTheme(c, ctx, b.Living, c.Primary, ref rng); }
            // 3–4. customs
            float keepCore = b.Branch ? 0.95f : b.Origin == CultureOrigin.Split ? 0.7f : 0f;
            RollCore(c, ctx, b.Parent, keepCore, b.Living, ref rng);
            RollFlavour(c, ctx, b.Parent, b.Branch ? 0.9f : b.Origin == CultureOrigin.Split ? 0.7f : 0f, b.Living, ref rng);
            c.TabooAnimal = CustomTable.TabooAnimal(c.Primary, rng.Int(10));
            // 5. distinctiveness (§2.5)
            Distinct(c, ctx, b, ref rng);
            return c;
        }

        static void HistoryPull(float[] mem, float[] axes)
        {
            void P(Axis a, float v) => axes[(int)a] += v;
            float f = mem[(int)MemoryKind.Famine], e = mem[(int)MemoryKind.Epidemic], r = mem[(int)MemoryKind.Raided], d = mem[(int)MemoryKind.Drought], w = mem[(int)MemoryKind.RaidWon];
            P(Axis.Collective, 0.12f * f + 0.09f * d); P(Axis.Tightness, 0.09f * f + 0.12f * e + 0.06f * r); P(Axis.Display, -0.09f * f);
            P(Axis.Piety, 0.06f * f + 0.09f * e + 0.06f * d); P(Axis.Openness, -0.12f * e - 0.12f * r); P(Axis.Martial, 0.12f * r + 0.09f * w); P(Axis.Honour, 0.06f * w);
        }

        public static GateCtx Ctx(Culture c)
        {
            var g = new GateCtx();
            Array.Copy(c.Env, g.EnvF, g.EnvF.Length);
            Array.Copy(c.Axes, g.Axes, 16);
            foreach (var id in c.AllCustoms()) g.Chosen.Add(id);
            return g;
        }

        static bool ThemeFeasible(Theme t, GateCtx g) { var d = Themes.All[(int)t]; return d.Gate == null || d.Gate(g); }

        static Theme PickTheme(Culture c, GateCtx g, List<Culture> living, Theme not, ref Rng rng)
        {
            var w = new float[Themes.Count];
            for (int t = 0; t < Themes.Count; t++)
            {
                if ((Theme)t == not) continue;
                var d = Themes.All[t];
                if (d.Gate != null && !d.Gate(g)) continue;
                float x = d.Base;
                foreach (var (e, m) in d.EnvW) x *= 1f + (m - 1f) * g.EnvF[(int)e];
                float dot = 0f; for (int a = 0; a < 16; a++) dot += d.Aff[a] * c.Axes[a];
                x *= (float)Math.Exp(dot);
                if (d.Memory.HasValue) x *= 1f + 2f * c.Memory[(int)d.Memory.Value];
                // a way of life favours its own focus: herders the horse and herd, farmers the grain and clay
                bool herdTheme = (Theme)t == Theme.Horse || (Theme)t == Theme.Herd || (Theme)t == Theme.Hunt;
                bool farmTheme = (Theme)t == Theme.Grain || (Theme)t == Theme.Clay;
                if (g.Sedentary && herdTheme) x *= 0.35f;
                if (!g.Sedentary && farmTheme) x *= 0.2f;
                // anti-sameness: share of living cultures within 1,000 km with it as primary
                int near = 0, same = 0;
                if (living != null)
                    foreach (var o in living)
                    {
                        if (o.Hidden || o.Dead) continue;
                        float dx = o.HearthX - c.HearthX, dz = o.HearthZ - c.HearthZ;
                        if (dx * dx + dz * dz > 1000f * 1000f) continue;
                        near++; if (o.Primary == (Theme)t) same++;
                    }
                float f = near > 0 ? (float)same / near : 0f;
                w[t] = x * (1f - 0.6f * f);
            }
            return (Theme)PickW(w, ref rng);
        }

        static int PickW(float[] w, ref Rng rng)
        {
            float sum = 0f; foreach (var x in w) sum += Math.Max(0f, x);
            if (sum <= 0f) return 0;
            float r = rng.Float() * sum;
            for (int i = 0; i < w.Length; i++) { r -= Math.Max(0f, w[i]); if (r <= 0f) return i; }
            return w.Length - 1;
        }

        static readonly Slot[] CoreOrder = { Slot.Descent, Slot.Residence, Slot.Household, Slot.MarriageForm, Slot.MarriagePayment, Slot.MarriageRule,
                                             Slot.Inheritance, Slot.Tenure, Slot.Leadership, Slot.Law, Slot.War, Slot.Hospitality, Slot.Burial, Slot.ComingOfAge };

        /// <summary>Weight of a custom for a culture (§2.3 step 3); 0 when a hard rule fails.</summary>
        public static float Weight(CustomDef d, Culture c, GateCtx g, Culture parent, List<Culture> living)
        {
            if (d.Gate != null && !d.Gate(g)) return 0f;
            foreach (var r in d.Requires) if (!g.Has(r)) return 0f;
            foreach (var x in d.Excludes) if (g.Has(x)) return 0f;
            foreach (var id in g.Chosen) foreach (var x in CustomTable.Get(id).Excludes) if (x == d.Key) return 0f;
            float dot = 0f, mag = 0f;
            for (int a = 0; a < 16; a++) { dot += d.Aff[a] * c.Axes[a]; mag += Math.Abs(d.Aff[a]); }
            if (mag > 0f && dot < -0.5f * Math.Max(1f, mag * 0.6f)) return 0f;            // points strongly against the culture
            float w = d.Base * (float)Math.Exp(dot);
            foreach (var (e, m) in d.EnvW) w *= 1f + (m - 1f) * g.EnvF[(int)e];
            foreach (var t in d.Themes) if (t == c.Primary || t == c.Secondary) { w *= 3f; break; }
            foreach (var (k, m) in d.Syn) if (g.Has(k)) w *= m;
            if (parent != null && parent.Has(d.Key)) w *= 4f;
            if (d.Memory.HasValue) w *= 1f + 3f * c.Memory[(int)d.Memory.Value];
            // rarity: share of living cultures in the same kind of land that hold it
            if (living != null)
            {
                int cls = EnvClass(c.Env), n = 0, hold = 0;
                foreach (var o in living) { if (o.Hidden || o.Dead || EnvClass(o.Env) != cls) continue; n++; if (o.Has(d.Key)) hold++; }
                if (n >= 3) w *= Math.Max(0.3f, 1f - 1.5f * hold / n);
            }
            return w;
        }

        static void RollCore(Culture c, GateCtx g, Culture parent, float keep, List<Culture> living, ref Rng rng)
        {
            for (int i = 0; i < c.Core.Length; i++) c.Core[i] = -1;
            foreach (var slot in CoreOrder)
            {
                int si = (int)slot;
                if (parent != null && keep > 0f && rng.Chance(keep) && Weight(CustomTable.Get(parent.Core[si]), c, g, null, null) > 0f)
                {
                    c.Core[si] = parent.Core[si]; c.CoreWhy[si] = Reason.Parent; g.Chosen.Add(c.Core[si]); continue;
                }
                RollSlot(c, g, slot, parent, living, ref rng);
            }
        }

        static void RollSlot(Culture c, GateCtx g, Slot slot, Culture parent, List<Culture> living, ref Rng rng)
        {
            int si = (int)slot;
            if (c.Core[si] >= 0) g.Chosen.Remove(c.Core[si]);
            var ids = CustomTable.BySlot[si];
            var w = new float[ids.Count];
            for (int i = 0; i < ids.Count; i++) w[i] = Weight(CustomTable.Get(ids[i]), c, g, parent, living);
            int pick = PickW(w, ref rng);
            if (w[pick] <= 0f) pick = 0;
            c.Core[si] = ids[pick];
            float max = 0f; foreach (var x in w) max = Math.Max(max, x);
            c.CoreWhy[si] = parent != null && parent.Core[si] == ids[pick] ? Reason.Parent : w[pick] < 0.25f * max ? Reason.Quirk : Reason.Founder;
            g.Chosen.Add(c.Core[si]);
        }

        static void RollFlavour(Culture c, GateCtx g, Culture parent, float keep, List<Culture> living, ref Rng rng)
        {
            foreach (var f in c.Flavour) g.Chosen.Remove(f);
            c.Flavour.Clear();
            int n = Math.Max(4, Math.Min(8, 4 + (int)Math.Round(2f * c.A(Axis.Display) + rng.Range(-1f, 1f))));
            var perPool = new int[21];
            if (parent != null && keep > 0f)
                foreach (var f in parent.Flavour)
                {
                    var d = CustomTable.Get(f);
                    if (c.Flavour.Count < n && rng.Chance(keep) && perPool[(int)d.Slot] < 2 && Weight(d, c, g, null, null) > 0f) { c.Flavour.Add(f); g.Chosen.Add(f); perPool[(int)d.Slot]++; }
                }
            for (int t = 0; t < 40 && c.Flavour.Count < n; t++)
            {
                var cand = new List<int>(); var w = new List<float>();
                for (int s = (int)Slot.Festival; s <= (int)Slot.Social; s++)
                {
                    if (perPool[s] >= 2) continue;
                    foreach (var id in CustomTable.BySlot[s])
                    {
                        if (c.Flavour.Contains(id)) continue;
                        float x = Weight(CustomTable.Get(id), c, g, parent, living);
                        if (x > 0f) { cand.Add(id); w.Add(x); }
                    }
                }
                if (cand.Count == 0) break;
                int k = PickW(w.ToArray(), ref rng);
                c.Flavour.Add(cand[k]); g.Chosen.Add(cand[k]); perPool[(int)CustomTable.Get(cand[k]).Slot]++;
            }
        }

        static void Distinct(Culture c, GateCtx g, BirthArgs b, ref Rng rng)
        {
            for (int step = 0; step < 6; step++)
            {
                bool ok = true;
                if (b.Branch && b.Parent != null)
                {
                    // branch: same primary theme, D in [0.20, 0.55), ≥ 1 core slot or ≥ 2 flavours differ — from the people's other branches
                    foreach (var o in b.Living)
                    {
                        if (o.Hidden || o.Dead || o.GroupId != c.GroupId || o.Id == c.Id) continue;
                        int coreDiff = 0; for (int i = 0; i < 14; i++) if (o.Core[i] != c.Core[i]) coreDiff++;
                        int flDiff = 0; foreach (var f in c.Flavour) if (!o.Flavour.Contains(f)) flDiff++;
                        if (Distance(c, o) < 0.2f || (coreDiff < 1 && flDiff < 2)) { ok = false; break; }
                    }
                    if (ok) return;
                    // re-roll a light slot or a flavour
                    var light = new[] { Slot.Law, Slot.ComingOfAge, Slot.Hospitality, Slot.MarriageRule };
                    RollSlot(c, g, light[rng.Int(light.Length)], null, b.Living, ref rng);
                    RollFlavour(c, g, c, 0.6f, b.Living, ref rng);
                    continue;
                }
                // unrelated: D ≥ 1.0; sibling (same family, a daughter people): D ≥ 0.55 and (≥ 3 core slots or the primary theme differ)
                var near = new List<(float d, Culture o)>();
                foreach (var o in b.Living)
                {
                    if (o.Hidden || o.Dead || o.Id == c.Id) continue;
                    float dx = o.HearthX - c.HearthX, dz = o.HearthZ - c.HearthZ;
                    near.Add((dx * dx + dz * dz, o));
                }
                near.Sort((x, y) => x.d.CompareTo(y.d));
                int checkN = Math.Min(8, near.Count);
                int failSlots = 0;
                for (int i = 0; i < checkN && ok; i++)
                {
                    var o = near[i].o;
                    float D = Distance(c, o);
                    bool related = o.FamilyId == c.FamilyId;
                    if (related && o.GroupId == c.GroupId && c.GroupId >= 0) continue;      // own branches are checked by the branch rule
                    if (related)
                    {
                        int coreDiff = 0; for (int k = 0; k < 14; k++) if (o.Core[k] != c.Core[k]) coreDiff++;
                        if (D < 0.55f || (coreDiff < 3 && o.Primary == c.Primary)) { ok = false; failSlots = 3 - coreDiff; }
                    }
                    else if (D < 1.0f) { ok = false; failSlots = 2; }
                }
                if (ok) return;
                switch (step)
                {
                    case 0: c.Secondary = PickTheme(c, g, b.Living, c.Primary, ref rng); break;
                    case 1: case 2:
                    {
                        // the two most weakly-constrained core slots
                        var slots = new[] { Slot.Hospitality, Slot.ComingOfAge, Slot.Law, Slot.MarriageRule, Slot.Burial, Slot.Tenure, Slot.Leadership, Slot.War };
                        for (int k = 0; k < Math.Max(2, failSlots); k++) RollSlot(c, g, slots[rng.Int(slots.Length)], null, b.Living, ref rng);
                        break;
                    }
                    case 3: if (!b.Sibling) c.Primary = PickTheme(c, g, b.Living, c.Secondary, ref rng); break;
                    default: RollFlavour(c, g, null, 0f, b.Living, ref rng); break;
                }
            }
        }

        // ------------------------------------------------------------------ look (§5)

        public static void Style(Culture c, float familyHue, float spread, ref Rng rng)
        {
            c.Hue = ((familyHue + rng.Range(-spread, spread)) % 1f + 1f) % 1f;
            c.Sat = Math.Max(0.35f, Math.Min(0.8f, 0.5f + 0.2f * c.A(Axis.Display) + rng.Range(-0.08f, 0.08f)));
            c.Val = 0.62f + 0.14f * rng.Float();
            float arid = c.Env[(int)Env.Arid], cold = c.Env[(int)Env.Cold], forest = c.Env[(int)Env.Forest];
            if (c.Life != Lifestyle.Sedentary) c.Sil = Silhouette.Tent;
            else if (arid > 0.4f || c.Env[(int)Env.Vine] > 0.4f) c.Sil = c.A(Axis.Display) > 0.3f ? Silhouette.Dome : Silhouette.Flat;
            else if (cold > 0.4f || forest > 0.5f) c.Sil = c.A(Axis.Collective) > 0.4f && rng.Chance(0.5f) ? Silhouette.Round : Silhouette.Pitched;
            else c.Sil = c.A(Axis.Mobility) > 0.3f || rng.Chance(0.15f) ? Silhouette.Round : Silhouette.Pitched;
            // banner: shape by lifestyle, division by Display, a border by Tightness, the charge from the primary theme
            string shape = c.Life != Lifestyle.Sedentary ? (rng.Chance(0.5f) ? "pennant" : "streamer pole") : rng.Chance(0.3f) ? "swallow-tailed banner" : rng.Chance(0.2f) ? "tall standard" : "banner";
            string[] light = { "white", "yellow", "silver-grey", "ochre" }, dark = { "black", "red", "blue", "green", "purple", "brown" };
            string div = c.A(Axis.Display) > 0.3f ? new[] { "quartered", "per bend", "chequy" }[rng.Int(3)] : c.A(Axis.Display) > -0.2f ? new[] { "plain", "per pale", "per fess", "with a chevron" }[rng.Int(4)] : "plain";
            string charge = Themes.All[(int)c.Primary].Charge;
            string field = dark[rng.Int(dark.Length)], tinct = light[rng.Int(light.Length)];
            c.Banner = $"{("aeiou".IndexOf(tinct[0]) >= 0 ? "an" : "a")} {tinct} {charge} on {field}" + (div != "plain" ? $", {div}" : "") + (c.A(Axis.Tightness) > 0.35f ? ", bordered" : "") + $" ({shape})";
        }

        // ------------------------------------------------------------------ effects (§4.1, first-build subset)

        public static void Effects(Culture c)
        {
            float mob = c.A(Axis.Mobility), prop = c.A(Axis.Property), trad = c.A(Axis.Tradition), hon = c.A(Axis.Honour), kin = c.A(Axis.Kinship),
                  col = c.A(Axis.Collective), com = c.A(Axis.Commerce), open = c.A(Axis.Openness), mar = c.A(Axis.Martial), hier = c.A(Axis.Hierarchy),
                  disp = c.A(Axis.Display), wild = c.A(Axis.Wildness);
            float Cl(float v, float lo, float hi) => Math.Max(lo, Math.Min(hi, v));
            var e = new CultureEffects();
            e.FoundingEager = Cl(1f + 0.25f * mob + 0.15f * prop - 0.10f * trad + (c.Has("eldest") ? 0.25f : 0f) + (c.Has("youngest") ? 0.15f : 0f)
                                 - (c.Has("equalSons") || c.Has("equalAll") ? 0.15f : 0f) + (c.Has("wandering") ? 0.10f : 0f), 0.6f, 1.6f);
            e.LeapMult = Cl((1f + 0.4f * mob + 0.3f * com * c.Env[(int)Env.Coast] + (c.Has("shipRaids") ? 0.3f : 0f)) * (1f - 0.3f * trad), 0.5f, 2f);
            e.FissionMult = Cl(1f + 0.3f * hon + 0.2f * kin - 0.3f * col + (c.Has("feud") ? 0.4f : 0f) - (c.Has("assembly") ? 0.2f : 0f), 0.5f, 2f);
            e.KinAidShare = Cl(0.2f * (1f + 0.5f * col + 0.25f * kin), 0.1f, 0.35f);
            e.SellMult = Cl(1f + 0.2f * com + 0.1f * open, 0.7f, 1.3f);
            e.RaidMult = Cl((float)Math.Exp(0.6f * mar + 0.4f * hon + 0.2f * hier - 0.3f * com) * (c.Has("raiding") ? 1.5f : 1f) * (c.Has("captives") ? 1.2f : 1f) * (c.Has("guestRight") ? 0.9f : 1f), 0.3f, 3f);
            e.MigrationMult = Cl(1f + 0.3f * mob + 0.15f * open - 0.15f * kin + (c.Has("wandering") ? 0.15f : 0f), 0.6f, 1.6f);
            e.ReserveMonths = Cl((c.Has("fullStore") ? 2f : 0f) + Math.Max(0f, -disp) - (c.Has("competeFeast") ? 1f : 0f), -1f, 2f);
            e.ClearingMult = Cl(1f - 0.25f * Math.Max(0f, wild) + 0.1f * Math.Max(0f, -wild), 0.6f, 1.2f);
            e.Sanitation = c.Has("pureWater") ? 0.1f : 0f;
            e.PalisadeFirst = mar > 0.3f || c.Has("refuges");
            c.E = e;
        }

        // ------------------------------------------------------------------ in a few words (§7 culture card)

        public static string Summary(Culture c, Language L)
        {
            var sb = new StringBuilder();
            // the 2–3 strongest values
            var idx = new List<int>(); for (int a = 0; a < 16; a++) idx.Add(a);
            idx.Sort((x, y) => Math.Abs(c.Axes[y]).CompareTo(Math.Abs(c.Axes[x])));
            var words = new List<string>();
            foreach (int a in idx) { if (words.Count >= 3 || Math.Abs(c.Axes[a]) < 0.2f) break; words.Add(c.Axes[a] > 0 ? AxisWords.Pos[a] : AxisWords.Neg[a]); }
            string life = c.Life == Lifestyle.PastoralNomad ? "herders" : c.Life == Lifestyle.ForagerBand ? "hunters" : "people";
            string adj = words.Count == 0 ? "" : words.Count == 1 ? words[0] + " " : string.Join(", ", words.GetRange(0, words.Count - 1)) + " and " + words[words.Count - 1] + " ";
            sb.Append(Art(adj.Length > 0 ? adj : life)).Append(' ').Append(adj).Append(life).Append(" of ").Append(Themes.All[(int)c.Primary].Phrase);
            sb.Append(" and ").Append(Themes.All[(int)c.Secondary].Phrase).Append('.');
            // two signature customs: the rarest of the core, one telling flavour
            var sig = new List<int>();
            int[] prefer = { (int)Slot.Descent, (int)Slot.Tenure, (int)Slot.Leadership, (int)Slot.Law, (int)Slot.Burial, (int)Slot.War, (int)Slot.Hospitality, (int)Slot.MarriageForm };
            foreach (var s in prefer) { var k = CustomTable.Get(c.Core[s]).Key; if (k != "earthGraves" && k != "bloodPrice" && k != "monogamy" && k != "outVillage" && sig.Count < 2 && (c.CoreWhy[s] == Reason.Quirk || sig.Count < 2)) sig.Add(c.Core[s]); }
            if (sig.Count > 0) sb.Append(" They ").Append(c.CustomText(sig[0])).Append(sig.Count > 1 ? " and " + c.CustomText(sig[1]) : "").Append('.');
            if (c.Flavour.Count > 0) sb.Append(" They ").Append(c.CustomText(c.Flavour[0])).Append(c.Flavour.Count > 1 ? " and " + c.CustomText(c.Flavour[1]) : "").Append('.');
            return Cap(sb.ToString());
        }

        static string Art(string next) => next.Length > 0 && "aeiouAEIOU".IndexOf(next[0]) >= 0 ? "An" : "A";
        static string Cap(string s) => s.Length > 0 ? char.ToUpperInvariant(s[0]) + s.Substring(1) : s;
    }
}
