using System;
using System.Collections.Generic;
using System.Linq;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Core
{
    public enum CardCondition
    {
        NM,
        LP,
        MP,
        HP,
        DMG
    }

    public static class CardConditions
    {
        public static Dictionary<CardCondition, decimal> DefaultPercentages() => new()
        {
            [CardCondition.NM] = 100m,
            [CardCondition.LP] = 80m,
            [CardCondition.MP] = 62m,
            [CardCondition.HP] = 45m,
            [CardCondition.DMG] = 30m,
        };

        public static CardCondition? Parse(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            string s = new string(text.Trim().ToLowerInvariant().Where(char.IsLetter).ToArray());

            return s switch
            {
                "m" or "mt" or "mint" or "nm" or "nearmint" or "nmm" or "nmmint" => CardCondition.NM,
                "lp" or "lightlyplayed" or "ex" or "excellent" or "sp" or "slightlyplayed" => CardCondition.LP,
                "mp" or "moderatelyplayed" or "gd" or "good" or "lightplayed" or "vg" or "verygood" => CardCondition.MP,
                "hp" or "heavilyplayed" or "pl" or "played" => CardCondition.HP,
                "dmg" or "damaged" or "po" or "poor" or "d" => CardCondition.DMG,
                _ => null
            };
        }

        public static bool IsGraded(string? edition)
        {
            string e = (edition ?? string.Empty).Trim();
            return e.StartsWith("PSA", StringComparison.OrdinalIgnoreCase)
                || e.StartsWith("BGS", StringComparison.OrdinalIgnoreCase)
                || e.StartsWith("CGC", StringComparison.OrdinalIgnoreCase)
                || e.StartsWith("SGC", StringComparison.OrdinalIgnoreCase);
        }

        public static decimal Multiplier(CardCondition? condition, IReadOnlyDictionary<CardCondition, decimal>? percentages)
        {
            if (condition is not { } c || c == CardCondition.NM)
                return 1m;

            decimal pct = percentages != null && percentages.TryGetValue(c, out var p)
                ? p
                : DefaultPercentages()[c];

            return Math.Clamp(pct, 0m, 100m) / 100m;
        }
    }
}
