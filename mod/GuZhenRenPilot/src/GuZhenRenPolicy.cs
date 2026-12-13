using System.Collections;
using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Rewards;

namespace GuZhenRenPilot;

internal static class GuZhenRenPolicy
{
    private static readonly string[] HighValueCards =
    [
        "ZhiHuiGu", "ZhuanYun", "YunSuan", "WeiLaiShen", "YinGuoShenShu",
        "YiXinErYongGu", "WanWuDaTongBian", "WuJinXuanGuangQi", "NiePanHuo",
        "GuangYinFeiRen", "XingXiuQiPan", "ZhuMoBang", "AnTuZhongShanBao"
    ];

    private static readonly string[] DefensiveCards =
    [
        "Dun", "Fang", "HuShen", "JianDun", "LongLin", "RenRu", "ZhiXue",
        "NiLiu", "MuJia", "BaiGuZhanChe"
    ];

    private static readonly string[] AttackCards =
    [
        "Jian", "Huo", "Sha", "Zhan", "Xue", "Fei", "Qiang", "ZhuiMing",
        "RongYan", "Lei", "HeiMang", "AngryBird"
    ];

    public static decimal ScoreCombatCard(CardModel card, Player player, ICombatState combat)
    {
        var name = card.GetType().Name;
        decimal score = 10;
        score += HighValueCards.Any(name.Contains) ? 35 : 0;
        score += AttackCards.Any(name.Contains) ? 18 : 0;
        score += DefensiveCards.Any(name.Contains) ? 16 : 0;

        var hpRatio = HpRatio(player);
        if (hpRatio < 0.45m && DefensiveCards.Any(name.Contains)) score += 28;
        if (hpRatio > 0.75m && AttackCards.Any(name.Contains)) score += 8;

        var lowestEnemyHp = combat.HittableEnemies.Where(enemy => enemy.IsAlive)
            .Select(enemy => enemy.CurrentHp)
            .DefaultIfEmpty(9999)
            .Min();
        if (lowestEnemyHp <= 12 && AttackCards.Any(name.Contains)) score += 24;

        if (name.Contains("Option", StringComparison.Ordinal)) score += 30;
        if (name.Contains("XuYing", StringComparison.Ordinal)) score += 12;
        if (name.Contains("BenMing", StringComparison.Ordinal)) score += 22;

        var cost = ReadNumber(card, "EnergyCost", "CostForTurn", "Cost");
        if (cost is not null) score -= Math.Max(0, cost.Value - 1) * 2;
        return score;
    }

    public static decimal ScoreDeckCard(CardModel card, Player player)
    {
        var name = card.GetType().Name;
        decimal score = 12;
        score += HighValueCards.Any(name.Contains) ? 42 : 0;
        score += AttackCards.Any(name.Contains) ? 12 : 0;
        score += DefensiveCards.Any(name.Contains) ? 14 : 0;
        score += card.IsUpgraded ? 8 : 0;

        var copies = player.Deck.Cards.Count(existing => existing.GetType() == card.GetType());
        score -= copies * 7;
        if (player.Deck.Cards.Count > 24) score -= 8;
        if (name.Contains("Curse", StringComparison.OrdinalIgnoreCase)) score -= 100;
        if (name.Contains("Status", StringComparison.OrdinalIgnoreCase)) score -= 100;
        return score;
    }

    public static Creature? SelectTarget(CardModel card, ICombatState combat)
    {
        return card.TargetType switch
        {
            TargetType.AnyEnemy => combat.HittableEnemies
                .Where(enemy => enemy.IsAlive)
                .OrderBy(enemy => enemy.CurrentHp)
                .ThenByDescending(enemy => enemy.MaxHp)
                .FirstOrDefault(),
            TargetType.AnyAlly or TargetType.AnyPlayer or TargetType.Self => combat.PlayerCreatures
                .Where(creature => creature.IsAlive)
                .OrderBy(creature => creature.CurrentHp)
                .FirstOrDefault(),
            _ => null
        };
    }

    public static decimal ScoreEventOption(NEventOptionButton button, Player player)
    {
        if (button.Option.IsProceed) return 8;
        var eventName = button.Event.GetType().Name;
        var title = button.Option.Title.GetFormattedText().ToLowerInvariant();
        decimal score = 20;

        score += ContainsAny(title, "relic", "遗物", "max hp", "最大生命", "remove", "移除") ? 28 : 0;
        score += ContainsAny(title, "upgrade", "升级", "gold", "金币", "heal", "回复") ? 16 : 0;
        score -= ContainsAny(title, "curse", "诅咒", "lose max", "失去最大", "injury", "受伤") ? 34 : 0;
        score -= ContainsAny(title, "leave", "离开", "逃离") ? 8 : 0;

        if (eventName == "NiLiuHeEvent")
        {
            var healthy = HpRatio(player) >= 0.48m && player.Creature.CurrentHp >= 26;
            if (ContainsAny(title, "leave", "离开")) score += healthy ? -25 : 80;
            else score += healthy ? 45 : -30;
        }

        if (eventName == "DuShiChang" && player.Gold < 120) score -= 18;
        return score;
    }

    public static decimal ScoreRestOption(RestSiteOption option, Player player)
    {
        var name = option.GetType().Name;
        var hpRatio = HpRatio(player);
        if (name.Contains("Heal", StringComparison.Ordinal)) return hpRatio < 0.55m ? 100 : 25;
        if (name.Contains("AssembleShaZhao", StringComparison.Ordinal)) return hpRatio < 0.35m ? 35 : 92;
        if (name.Contains("Smith", StringComparison.Ordinal)) return hpRatio < 0.45m ? 38 : 78;
        if (name.Contains("Remove", StringComparison.Ordinal) || name.Contains("Cook", StringComparison.Ordinal)) return 70;
        if (name.Contains("Dig", StringComparison.Ordinal)) return 65;
        return 45;
    }

    public static decimal ScoreReward(Reward? reward)
    {
        if (reward is null) return -100;
        var name = reward.GetType().Name;
        if (name.Contains("Relic", StringComparison.Ordinal)) return 100;
        if (name.Contains("Gold", StringComparison.Ordinal)) return 92;
        if (name.Contains("Card", StringComparison.Ordinal)) return 78;
        if (name.Contains("Potion", StringComparison.Ordinal)) return 55;
        return 60;
    }

    public static decimal ScoreShopSlot(NMerchantSlot slot, Player player)
    {
        var typeName = slot.GetType().Name;
        decimal value = typeName switch
        {
            var name when name.Contains("Relic", StringComparison.Ordinal) => 105,
            var name when name.Contains("Removal", StringComparison.Ordinal) => 88,
            var name when name.Contains("Card", StringComparison.Ordinal) => 70,
            var name when name.Contains("Potion", StringComparison.Ordinal) => 42,
            _ => 35
        };

        var reserve = HpRatio(player) < 0.45m ? 95 : 65;
        if (player.Gold - slot.Entry.Cost < reserve) value -= 35;
        value -= slot.Entry.Cost / 12m;

        var model = ReadObject(slot.Entry, "Model", "Card", "CreationResult");
        if (model is CardModel card) value += ScoreDeckCard(card, player) / 2;
        return value;
    }

    public static decimal ScoreMapPoint(NMapPoint point, Player player)
    {
        var type = DescribeMapPoint(point).ToLowerInvariant();
        var hpRatio = HpRatio(player);
        decimal score = 20;
        if (type.Contains("rest")) score += hpRatio < 0.55m ? 70 : 25;
        if (type.Contains("elite")) score += hpRatio > 0.72m ? 55 : -35;
        if (type.Contains("shop")) score += player.Gold >= 150 ? 50 : 5;
        if (type.Contains("treasure")) score += 58;
        if (type.Contains("event")) score += 32;
        if (type.Contains("monster")) score += hpRatio > 0.55m ? 20 : -10;
        return score;
    }

    public static string DescribeMapPoint(NMapPoint point)
    {
        var value = ReadObject(point.Point, "RoomType", "roomType", "PointType", "pointType", "type");
        return value?.ToString() ?? point.Point.GetType().Name;
    }

    private static decimal HpRatio(Player player)
    {
        return player.Creature.MaxHp <= 0
            ? 0
            : (decimal)player.Creature.CurrentHp / player.Creature.MaxHp;
    }

    private static bool ContainsAny(string text, params string[] terms)
    {
        return terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static decimal? ReadNumber(object source, params string[] names)
    {
        var value = ReadObject(source, names);
        if (value is null) return null;
        try
        {
            return Convert.ToDecimal(value);
        }
        catch
        {
            return null;
        }
    }

    private static object? ReadObject(object source, params string[] names)
    {
        var type = source.GetType();
        foreach (var name in names)
        {
            var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (property is not null) return property.GetValue(source);
            var field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field is not null) return field.GetValue(source);
        }
        return null;
    }
}
