// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Core
{
    public enum PriceSource
    {
        // TCGplayer market price (from tcgcsv.com); Cardmarket price guide for cards TCGplayer has no price for.
        TCGplayer,

        // Cardmarket price guide only.
        Cardmarket
    }
}
