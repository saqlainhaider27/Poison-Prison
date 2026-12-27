using System;
using System.Collections.Generic;
using UnityEngine;

// Every weapon hit goes through here, so cure power, miracles and chain cures work the same for all of them.
public static class Cures {
    private const float BODY_RADIUS = 0.35f;

    private static readonly Color HitColor = new Color(0.75f, 1f, 0.6f);
    private static readonly Color MiracleColor = new Color(1f, 0.92f, 0.4f);

    public static bool Hit(Infected target, float cure, bool fromChain = false) {
        if (target == null || target.IsCured || target.IsPatientZero) return false;
        PlayerStats stats = PlayerStats.Instance;
        RunProgress run = RunProgress.Instance;
        float amount = cure * stats.Get(StatType.CurePower) * CharacterPassives.CureMultiplier(target);
        if (target.Variant == InfectedVariant.Brute) amount *= 1f + ItemCatalog.Amount(Relic.SecondOpinion) / 100f * run.RelicCount(Relic.SecondOpinion);
        if (run.Has(Relic.HeartOfTheVillage)) {
            int groups = Uninfected.AllHealthy.Count / Mathf.Max(1, Mathf.RoundToInt(ItemCatalog.Extra(Relic.HeartOfTheVillage)));
            amount *= 1f + ItemCatalog.Amount(Relic.HeartOfTheVillage) / 100f * groups;
        }
        Vector3 position = target.transform.position;
        bool miracle = false;
        if (!fromChain && (UnityEngine.Random.value < stats.Get(StatType.MiracleChance) || CharacterPassives.TakeGuaranteedMiracle())) {
            miracle = true;
            amount *= GameData.Combat.MiracleMultiplier;
            FloatingText.Spawn("Miracle!", position + Vector3.up * 2.4f, MiracleColor, 0.8f, 22);
        }
        Vector3 beside = UnityEngine.Random.insideUnitSphere * 0.5f;
        FloatingText.Spawn($"{Mathf.Max(1f, amount):0}", position + beside + Vector3.up * 1.9f, miracle ? MiracleColor : HitColor, 0.55f, miracle ? 24 : 17);
        bool cured = target.TakeCure(amount, fromChain);
        if (miracle && run.BuffStacks(Blessing.Overdose) > 0) {
            float radius = ItemCatalog.Amount(Blessing.Overdose);
            SplashEffect.Spawn(position, radius, new Color(1f, 0.92f, 0.4f, 0.35f));
            Area(position, radius, cure, true);
        }
        if (!cured) return false;

        if (!fromChain && run.Has(Relic.TheFirstCure)) {
            Infected next = Nearest(position, ItemCatalog.Extra(Relic.TheFirstCure));
            if (next != null) {
                SparkArc.Spawn(position + Vector3.up, next.transform.position + Vector3.up, MiracleColor);
                next.TakeCure(next.MaxResistance * ItemCatalog.Amount(Relic.TheFirstCure) / 100f, true);
            }
        }
        float chain = stats.Get(StatType.ChainCureRadius);
        if (!fromChain && chain > 0f) {
            SplashEffect.Spawn(position, chain, new Color(1f, 0.75f, 0.3f, 0.35f));
            Area(position, chain, GameData.Combat.ChainCure, true);
        }
        return true;
    }

    public static int Area(Vector3 center, float radius, float cure, bool fromChain = false, Action<Infected> onHit = null) {
        int cured = 0;
        foreach (Infected inf in Within(center, radius)) {
            if (inf == null || inf.IsCured) continue;
            onHit?.Invoke(inf);
            if (Hit(inf, cure, fromChain)) cured++;
        }
        if (!fromChain && cured >= 2) GameEvents.RaiseMultiCure(cured, center);
        return cured;
    }

    // Patient zeros cannot be cured, so nothing ever aims at or hits them.
    public static List<Infected> Within(Vector3 center, float radius) {
        var found = new List<Infected>();
        float reach = radius + BODY_RADIUS;
        foreach (Infected inf in Infected.AllInfected) {
            if (!inf.IsCured && !inf.IsPatientZero && FlatSqrDistance(inf.transform.position, center) <= reach * reach) found.Add(inf);
        }
        return found;
    }

    public static Infected Nearest(Vector3 from, float range, bool needsClearLine = false, ICollection<Infected> skip = null) {
        Infected best = null;
        float bestDistance = float.MaxValue;
        foreach (Infected inf in Within(from, range)) {
            if (skip != null && skip.Contains(inf)) continue;
            float d = FlatSqrDistance(inf.transform.position, from);
            if (d >= bestDistance) continue;
            if (needsClearLine && !Villager.ClearLine(from, inf.transform.position)) continue;
            bestDistance = d;
            best = inf;
        }
        return best;
    }

    public static Infected ThickestGroup(Vector3 from, float range, float radius) {
        Infected best = null;
        float bestScore = float.MinValue;
        foreach (Infected inf in Within(from, range)) {
            float score = 0f;
            foreach (Infected other in Infected.AllInfected) {
                if (!other.IsPatientZero && !other.IsCured && FlatSqrDistance(other.transform.position, inf.transform.position) <= radius * radius * 0.8f) score += 3f;
            }
            score -= Mathf.Sqrt(FlatSqrDistance(inf.transform.position, from)) * 0.15f;
            if (inf.IsChasingPlayer) score += 1f;
            if (score <= bestScore) continue;
            bestScore = score;
            best = inf;
        }
        return best;
    }

    public static float FlatSqrDistance(Vector3 a, Vector3 b) {
        float x = a.x - b.x, z = a.z - b.z;
        return x * x + z * z;
    }
}
