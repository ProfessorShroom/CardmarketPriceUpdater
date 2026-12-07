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
        // Percentage of the Near Mint price for each condition. Based on Cardex's medians across
        // ~16,800 English Pokémon printings (LP 66 / MP 46 / HP 33 / DMG 26 for pre-2017 cards,
        // 77 / 61 / 44 / 38 for 2017-19) and the usual guide/buylist ranges (LP 80-90, MP 60-75,
        // HP 40-55, DMG 20-35). Editable in config.json.
        public static Dictionary<CardCondition, decimal> DefaultPercentages() => new()
        {
            [CardCondition.NM] = 100m,
            [CardCondition.LP] = 80m,
            [CardCondition.MP] = 62m,
            [CardCondition.HP] = 45m,
            [CardCondition.DMG] = 30m,
        };

        // Accepts TCGplayer's scale (NM / LP / MP / HP / DMG) and Cardmarket's (MT / NM / EX / GD / LP / PL / PO).
        // A bare "LP" is read as TCGplayer's Lightly Played; Cardmarket's "Light Played" (written out) is a grade
        // lower, so it's read as Moderately Played.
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

        // Graded slabs (PSA / BGS / CGC / SGC) are priced as raw Near Mint - a condition discount doesn't apply.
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
