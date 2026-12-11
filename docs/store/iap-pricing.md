# CosmicRumble — Gem pack pricing

**Decided 2026-12-23 (owner):** the prices below are approved for the closed test, and only the
three smaller packs go on sale. `gem_pack_2500` ($19.99) and `gem_pack_6000` ($39.99) stay off
sale until there is more to buy with gems. The chest odds do not change until the closed test has
produced data.

In code, a pack is on or off sale through `onSale` in `IAPManager.GemPacks`: a pack that is off
sale is neither shown in the shop nor requested from the store. To bring one back, create the
product in the Play Console first, then remove `onSale: false`.

The five SKUs already exist in code (`IAPManager.cs`) and the shop UI already flags
`gem_pack_1200` as "Popular" and `gem_pack_6000` as "Best value" (the second badge is not visible
while that pack is off sale).

## What gems actually buy today

| Sink | Cost |
|---|---|
| Epic chest | 25 gems |
| Elite costume c2_3 | 50 gems |
| Elite costume c4_3 | 80 gems |

Total gem-priced content in the game right now: 130 gems of costumes plus a repeatable
25-gem chest. The entry pack therefore has to cover a meaningful purchase on its own, and the
large packs have to feel like stocking up rather than like buying an unspendable pile.

## Price ladder

Standard charm-priced tiers, with gems-per-dollar rising monotonically so that every step up is
visibly better value — the ladder is the offer, not the individual price.

| SKU | Gems | USD | Gems per $ | Extra vs. the entry pack | On sale |
|---|---|---|---|---|---|
| `gem_pack_100` | 100 | $0.99 | 101 | — | Yes |
| `gem_pack_550` | 550 | $4.99 | 110 | +9% | Yes |
| `gem_pack_1200` | 1200 | $9.99 | 120 | +19% ("Popular") | Yes |
| `gem_pack_2500` | 2500 | $19.99 | 125 | +24% | No |
| `gem_pack_6000` | 6000 | $39.99 | 150 | +49% ("Best value") | No |

Note the top pack is **$39.99, not $49.99**. At $49.99 it would give 120 gems/$, i.e. worse value
than the $19.99 pack, which breaks the ladder and makes the "Best value" badge a lie.

Rationale for the shape: 3-5 tiers spanning casual through whale is the standard recommendation,
and prices ending in .99 are the standard charm-pricing convention for impulse purchases. No tier
above $39.99 is proposed for launch — a $99.99 whale tier is worth adding only once there is
enough gem-priced content to justify it (today 6000 gems is already ~46 epic chests).

## Other markets

Set USD as the base price and let Play's automatic conversion fill the rest, then review Turkey
and any other market where the converted price lands on an odd number, since local charm prices
(e.g. ₺X,99) matter as much there as they do in USD. Play recalculates automatically converted
prices as exchange rates move, so this stays approximately right without maintenance.

## When entering these in the Console

- Create only the three packs on sale: `gem_pack_100`, `gem_pack_550`, `gem_pack_1200`. The product
  IDs must match `IAPManager.cs` **exactly**. A typo here is not fixable later — Play does
  not allow reusing or renaming a product ID.
- All of them are **consumable** managed products (gems are spent), not subscriptions.
- Titles/descriptions come from the same definitions ("Small/Medium/Large/Mega/Ultimate Gem Pack").
- Real purchases can only be tested from the closed track with a licensed test account
  (STORE-02 in `docs/TEST_PLAN.md`).
