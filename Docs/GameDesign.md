# Poison Prison: game design

Design proposal. Nothing here is built yet. All numbers are starting points to tune in playtests.

## At a glance

| | |
|---|---|
| Goal | Survive 20 waves. Clearing wave 20 wins the run |
| Characters | 21, each with its own model, stats, passive and starting weapon |
| Weapons | 30 across 6 families, all of them cure |
| Relics | 30 permanent upgrades bought in the shop |
| Blessings | 24 free picks, choose 1 of 3 after each wave |
| Field powerups | 8, used the moment you touch them |
| Infected types | 16, plus 6 elite traits, 5 patient zero strains and 4 boss fights |
| Weapon slots | 5 |
| Synergies | 6 family sets and 19 weapon pairs |
| Rarities | Common, Rare, Epic, Legendary, Mythic |

Weapons and relics together make **60 items**.

## Core loop

1. Pick a character. You start with that character's weapon.
2. Move. Weapons aim and fire by themselves; positioning is the skill.
3. Survive the wave timer while keeping at least half the village healthy.
4. Choose 1 of 3 blessings.
5. On the same screen, 3 random weapons turn up. Buy the ones you want and combine identical ones.
6. Visit the relic shop.
7. Repeat until wave 20. Beating it unlocks the next character.

You lose if you run out of hearts or more than half the village is infected, as now.

## Curing instead of killing

- Every infected has **resistance**, which works like a health bar. Hits lower it, each hit shows its number, and a bar shows what is left. At zero they turn back into a healthy villager. A Common weapon needs about 3 or 4 hits to cure a Shambler on wave 1.
- Resistance grows 9% of its base value per wave.
- Infected spread the infection 4.5% faster per wave.

The enemy types and their resistance are listed under Infected types.

- **Miracle cure:** a critical hit for double cure. Base chance 5%.

## How weapons work

- **Automatic:** each weapon has its own timer and fires when a target is in range. No clicking or aiming.
- **Targeting:** nearest infected by default. Splash weapons aim for the thickest group. Patient zero is never targeted or hit; shots pass by.
- **Range** is how far a weapon can reach. **Contact** is the radius it cures when it lands, shown on the ground like the current splash circle.
- **No ammo.** Potions no longer run out; cooldown is the only limit.
- **Five slots.** You can carry the same weapon twice.
- **Merging:** two copies of the same weapon at the same rarity combine into one of the next rarity. Each step gives x1.35 cure and 5% shorter cooldown.
- Only the six weapons already in the game use the current balance. The rest get rebalanced when they are built, because resistance is now three times higher.
- The table shows each weapon at its lowest rarity. Any weapon can reach Mythic by merging.

## Full item list: weapons

### Brew

Flasks and splashes, best against crowds.

| Weapon | Rarity | Cure | Cooldown | Range | Contact | Cure/s per target | What it does |
|---|---|---|---|---|---|---|---|
| Splash Potion | Common | 11 | 1.4s | 7m | 1.9m | 7.9 | Lobbed at the thickest group; splashes everyone in the circle |
| Twin Vials | Common | 6 | 0.9s | 8m | 1.3m | 6.7 | Throws two small vials at two different targets |
| Remedy Puddle | Rare | 5 x 6 | 3.4s | 9m | 2.6m | 8.8 | Leaves a puddle for 3s that cures twice a second |
| Fizz Bomb | Epic | 32 | 2.4s | 11m | 4.0m | 13.3 | Sticks to a target, fizzes for 0.6s, then bursts |
| Panacea Flask | Mythic | 62 | 2.6s | 13m | 5.5m | 23.8 | Huge splash; everyone it cures releases a second, half-strength splash |

### Shot

Fast, precise, long range.

| Weapon | Rarity | Cure | Cooldown | Range | Contact | Cure/s per target | What it does |
|---|---|---|---|---|---|---|---|
| Tonic Revolver | Common | 9 | 0.8s | 9m | 0.4m | 11.3 | Quick single shot at the nearest infected |
| Syringe Rifle | Rare | 22 | 2.2s | 18m | 0.4m | 10.0 | Long-range dart that passes through 3 targets |
| Scatter Sprayer | Rare | 3 x 5 | 1.5s | 7m | 0.5m | 10.0 | Five droplets in a cone; strongest up close |
| Serum Carbine | Epic | 15 | 1.1s | 14m | 0.4m | 13.6 | Shot bounces to 3 more targets within 5m |
| Gatling Doser | Legendary | 3 | 0.16s | 12m | 0.4m | 18.8 | Stream of doses that speeds up while it keeps firing |

### Herbal

Lingering zones that hold ground.

| Weapon | Rarity | Cure | Cooldown | Range | Contact | Cure/s per target | What it does |
|---|---|---|---|---|---|---|---|
| Sage Bundle | Common | 3 | 0.5s | 2.4m | 2.4m | 6.0 | Healing smoke that constantly surrounds you |
| Healing Seeds | Common | 16 | 2.2s | 4m | 1.8m | 7.3 | Plants a flower that bursts when an infected steps near (max 5) |
| Pollen Cloud | Rare | 4 x 8 | 3.6s | 9m | 2.4m | 8.9 | Cloud that drifts towards infected for 4s and slows them 20% |
| Vine Snare | Epic | 9 x 4 | 2.8s | 10m | 2.2m | 12.9 | Roots everyone in the circle for 1.5s while curing them |
| Elderbloom | Legendary | 12 x 6 | 4.2s | 8m | 4.5m | 17.1 | Grows a giant flower for 6s that pulses cure and protects villagers inside |

### Light

Protection and support.

| Weapon | Rarity | Cure | Cooldown | Range | Contact | Cure/s per target | What it does |
|---|---|---|---|---|---|---|---|
| Blessed Lantern | Common | 5 | 0.55s | 7m | 1.1m | 9.1 | Flies to infected in range, hovers over them until they are cured, then moves on. Several lanterns split up |
| Hand Bell | Rare | 20 | 2.2s | 6m | 6.0m | 9.1 | Ring spreads out from you and stops infected for 0.4s |
| Guiding Star | Rare | 10 | 1.0s | 14m | 0.6m | 10.0 | Homing light that never misses |
| Sunbeam Mirror | Epic | 3 | 0.2s | 12m | 0.8m | 15.0 | Steady beam that sweeps from target to target |
| Dawnbreaker | Mythic | 75 | 3.0s | 20m | 4.5m | 25.0 | Column of sunrise on the most dangerous infected on the map |

### Spark

Chains and helpers.

| Weapon | Rarity | Cure | Cooldown | Range | Contact | Cure/s per target | What it does |
|---|---|---|---|---|---|---|---|
| Static Jar | Common | 8 | 1.2s | 7m | 0.5m | 6.7 | Spark that jumps to 2 more targets within 4m |
| Steam Kettle | Common | 2 | 0.3s | 5m | 1.5m | 6.7 | Short cone of healing steam that pushes infected back |
| Clockwork Nurse | Rare | 9 | 1.0s | 10m | 0.5m | 9.0 | Small helper that follows you and treats targets by itself |
| Storm Coil | Epic | 12 x 8 | 7.0s | 9m | 5.0m | 13.7 | Places a coil for 8s that zaps the nearest 3 infected each second |
| Miracle Engine | Legendary | 28 | 1.6s | 12m | 3.0m | 17.5 | Fires a bolt that bursts and jumps to 4 more targets |

### Touch

Close range, high risk.

| Weapon | Rarity | Cure | Cooldown | Range | Contact | Cure/s per target | What it does |
|---|---|---|---|---|---|---|---|
| Healer's Lancet | Common | 5 | 0.55s | 2.8m | 0.8m | 9.1 | Very fast jab at the closest infected |
| Herb Spade | Common | 14 | 1.3s | 3m | 2.0m | 10.8 | Wide sweep with a strong push |
| Mercy Hammer | Rare | 24 | 2.3s | 3.5m | 3.5m | 10.4 | Slams the ground and cures everyone around you |
| Spear of Relief | Epic | 18 | 1.3s | 5.5m | 0.9m | 13.8 | Long thrust through everyone in a line |
| Saint's Sabre | Legendary | 19 | 0.95s | 4.0m | 3.0m | 20.0 | Full circle slash; each cure makes the next slash 10% wider (max 50%) |

## Merging table

Multipliers compared with the weapon's lowest rarity. Range and contact do not change.

| Steps up | Cure | Cooldown | Cure per second | Copies needed |
|---|---|---|---|---|
| 0 | x1.00 | x1.00 | x1.00 | 1 |
| 1 | x1.35 | x0.95 | x1.42 | 2 |
| 2 | x1.82 | x0.90 | x2.02 | 4 |
| 3 | x2.46 | x0.86 | x2.87 | 8 |
| 4 | x3.32 | x0.81 | x4.08 | 16 |

- A Common weapon can go up 4 steps, a Rare 3, an Epic 2, a Legendary 1. Mythic weapons cannot merge.
- With all 5 slots full, you can still buy a weapon if it merges straight away.
- Combining is a button on the weapon, so you can choose to keep two copies instead.

## Full item list: relics

Bought in the relic shop and kept for the run. Weapons are never sold there. Crown of Dawn arrives with the family sets in stage 4.

| Relic | Rarity | Effect | Max |
|---|---|---|---|
| Running Boots | Common | +6% move speed | 5 |
| Plague Mask | Common | -7% infection taken | 5 |
| Herbal Diet | Common | +25% infection recovery | 5 |
| Throwing Glove | Common | +6% range | 5 |
| Wide-Neck Flask | Common | +6% contact area | 5 |
| Quick Buckle | Common | +6% attack speed | 5 |
| Doctor's Notes | Common | +7% cure power | 5 |
| Lodestone | Common | +25% pickup radius | 4 |
| Merchant's Ledger | Common | +8% coins earned | 5 |
| Rabbit's Foot | Common | +10% luck | 5 |
| Strong Constitution | Rare | +1 max heart | 4 |
| Quarantine Signs | Rare | Villagers are infected 10% slower | 4 |
| Lucky Horseshoe | Rare | +40% miracle chance | 4 |
| Second Opinion | Rare | +15% cure power against Heavy types and bosses | 3 |
| Loaded Saddlebag | Rare | The shop shows 1 extra relic | 2 |
| Barber's Pole | Rare | Touch weapons gain +0.6m range | 3 |
| Pressure Gauge | Rare | Every 8th attack of each weapon is free and instant | 1 |
| Town Crier | Rare | Fleeing villagers run towards you from 12m away | 1 |
| Plague Doctor's Beak | Epic | -20% infection taken, +10% cure power | 2 |
| Copper Wiring | Epic | All chains and bounces jump 1 more time | 2 |
| Growth Serum | Epic | +15% contact area, -5% attack speed | 2 |
| Field Hospital | Epic | Standing still for 1s creates a 4m zone where villagers cannot be infected | 1 |
| Borrowed Time | Epic | Each cure cuts 0.1s from all current weapon cooldowns | 1 |
| Silver Tongue | Epic | Rerolls cost half | 1 |
| Heart of the Village | Legendary | +3% cure power for every 2 healthy villagers | 1 |
| Hourglass of Mercy | Legendary | When outbreak passes 40%, all infected freeze for 3s (once per wave) | 1 |
| Ambidexterity | Legendary | Weapons in slots 1 and 5 attack twice | 1 |
| Saint's Bones | Legendary | Revive once per run with full hearts | 1 |
| The First Cure | Mythic | Every cured villager also cures the nearest infected for 30% of its resistance | 1 |
| Crown of Dawn | Mythic | All family set bonuses count as having 1 more weapon | 1 |

## Blessings

Free, one per wave.

| Blessing | Rarity | Effect |
|---|---|---|
| Swift Feet | Common | +8% move speed |
| Thick Skin | Common | -10% infection taken |
| Deep Breaths | Common | +40% infection recovery |
| Pocket Change | Common | +10% coins earned |
| Hidden Stash | Common | Gain 25 coins |
| Sticky Fingers | Common | +30% pickup radius |
| Steady Hands | Common | +8% cure power |
| Keen Eyes | Common | +8% range |
| Alchemist | Rare | +12% contact area |
| Bounty Hunter | Rare | +1 coin per villager cured (max 3) |
| Juggler | Rare | +14% attack speed |
| Herd Immunity | Rare | Villagers are infected 15% slower |
| Four-Leaf Clover | Rare | +20% luck |
| Bedside Manner | Rare | Cured villagers run faster for 5s |
| Field Medic | Rare | Heal 1 heart at the end of every 3rd wave |
| Second Heart | Epic | +1 max heart and fully heal |
| Chain Reaction | Epic | Cured villagers release a 2.5m cure burst for 8 cure |
| Vaccine | Epic | Cured villagers stay immune for 12s |
| Sluggish Strain | Epic | Infected move 12% slower |
| Midas Touch | Epic | +20% coins earned |
| Specialist | Epic | Your most-carried family gains +25% cure power |
| Overdose | Legendary | Miracle cures splash 4m around the target |
| Guardian Angel | Legendary | Ignore the first heart lost each wave |
| Upgrade Order | Legendary | Raise one random weapon by one rarity |

## Field powerups

Dropped by cured villagers and crates. They activate on touch, so there is nothing to carry or press.

| Powerup | Effect |
|---|---|
| Speed Burst | +40% move speed for 8s |
| Clean Air | Immune to infection for 5s |
| Double Coins | 2x coins for 10s |
| Rapid Fire | 2x attack speed for 6s |
| Wide Splash | +50% contact area for 8s |
| Church Bells | All infected stop for 3s |
| Medicine Rain | Cures every infected on screen for 15 |
| Heart | Restores 1 heart |

**Drops:** each cured villager has a 12% chance to drop something, multiplied by luck / 20 (Heavy types 32%, elites always). A drop is coins 55%, a powerup 38%, or a heart 7%. A crate lands about every 20s, at most 2 at a time, and gives coins plus one powerup.


## Synergies

### Family sets

Counts different weapons of the same family.

| Family | 2 weapons | 3 weapons | 5 weapons |
|---|---|---|---|
| Brew | +12% contact area | Splashes leave a small puddle for 1.5s | Every 5th throw is a double-size splash that also calms panicking villagers |
| Shot | +10% attack speed | Shots pass through 1 extra target | Every shot fires one extra projectile |
| Herbal | Zones last 25% longer | Infected inside zones move 20% slower | Healthy villagers inside zones cannot be infected |
| Light | +10% infection resistance | Cured villagers stay immune 4s longer | Once per wave, losing your last heart leaves you on 1 heart and cures everyone within 8m |
| Spark | Chains jump to 1 extra target | +15% cure power against targets that are already half cured | Every 10th hit releases lightning on 5 random infected |
| Touch | +8% move speed | +20% cure power while an infected is within 4m | You cannot gain infection for 0.5s after each cure |

### Weapon pairs

Active while you carry both.

| Synergy | Weapons | Effect |
|---|---|---|
| Shaken, Not Stirred | Splash Potion + Fizz Bomb | Splashes set off fizzing bombs early for +50% cure |
| Double Dose | Twin Vials + Tonic Revolver | Every 6th revolver shot also throws a free pair of vials |
| Electric Puddle | Remedy Puddle + Static Jar | Sparks that touch a puddle hit everyone standing in it |
| Boiling Point | Remedy Puddle + Steam Kettle | Steam over a puddle makes a healing cloud for 3s |
| Marksman's Kit | Tonic Revolver + Syringe Rifle | The dart marks targets; revolver shots do double cure to them |
| Bullet Garden | Scatter Sprayer + Healing Seeds | Cured targets drop a seed that plants itself |
| Smoke Signals | Sage Bundle + Guiding Star | Stars launched from inside the smoke split into two |
| Overgrowth | Vine Snare + Pollen Cloud | Rooted targets take +60% cure from pollen |
| Evensong | Hand Bell + Blessed Lantern | Each bell ring sends the lantern on one wide 5m orbit |
| House of Mirrors | Sunbeam Mirror + Guiding Star | The beam splits towards every star in flight |
| Night Shift | Clockwork Nurse + Healer's Lancet | The nurse copies your lancet jabs at half strength |
| Lightning Rod | Storm Coil + Spear of Relief | Thrusting through a coil sends its charge down the whole line |
| Shockwave | Mercy Hammer + Hand Bell | Hammer slams ring the bell for free |
| Gravekeeper's Garden | Herb Spade + Healing Seeds | Every spade sweep plants one seed; seed limit rises to 9 |
| Perpetual Motion | Gatling Doser + Miracle Engine | The engine's bolts keep the gatling at full speed |
| Last Light | Dawnbreaker + Panacea Flask | Dawn columns also release a Panacea splash at half strength |
| Ricochet Grid | Serum Carbine + Storm Coil | Shots that hit near a coil bounce 3 more times |
| Sacred Grove | Elderbloom + Blessed Lantern | The lantern also orbits the giant flower while it is alive |
| First Blade of Morning | Saint's Sabre + Dawnbreaker | Every 10 sabre cures call down a free dawn column |

## Characters

One new character unlocks each time you clear wave 20, in this order. Father Elias is available from the start.

**Shared base:** 3 hearts, 7.0 move speed, 0% to everything else. Later characters are more specialised, not simply stronger.

| # | Character | Hearts | Speed | Cure | Attack speed | Range | Area | Resist | Luck | Starts with |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Father Elias | 3 | 7.0 | 0 | 0 | 0 | 0 | 0 | 0 | Splash Potion |
| 2 | Rosa Delgado | 3 | 7.4 | 0 | +10% | 0 | -10% | 0 | +5 | Twin Vials |
| 3 | Buck Harlan | 3 | 7.0 | 0 | 0 | +20% | -10% | 0 | 0 | Tonic Revolver |
| 4 | Old Pete | 4 | 6.6 | +5% | 0 | -15% | 0 | +5% | 0 | Herb Spade |
| 5 | Clara Whitlock | 3 | 7.7 | -5% | 0 | 0 | 0 | 0 | +10 | Blessed Lantern |
| 6 | Silas Crane | 3 | 7.0 | -10% | 0 | 0 | 0 | 0 | +10 | Static Jar |
| 7 | Willow | 3 | 7.2 | 0 | 0 | -10% | +15% | 0 | 0 | Sage Bundle |
| 8 | Mateo Cruz | 3 | 7.3 | 0 | +12% | -15% | 0 | 0 | 0 | Steam Kettle |
| 9 | Dusty Jack | 4 | 6.4 | 0 | 0 | 0 | +10% | 0 | 0 | Healing Seeds |
| 10 | Sergeant Cole | 3 | 6.8 | -10% | +10% | 0 | 0 | +5% | 0 | Tonic Revolver and Healer's Lancet |
| 11 | Swift Hawk | 2 | 8.4 | +10% | +10% | 0 | 0 | 0 | 0 | Healer's Lancet |
| 12 | Grandmother Aiyana | 3 | 6.2 | 0 | 0 | 0 | +20% | +10% | +5 | Pollen Cloud |
| 13 | Red McGraw | 3 | 7.5 | +10% | 0 | -20% | 0 | -10% | 0 | Scatter Sprayer |
| 14 | Captain Hargrove | 4 | 6.5 | 0 | -5% | 0 | +10% | +5% | 0 | Hand Bell |
| 15 | Tala | 3 | 7.6 | 0 | +5% | +10% | -10% | 0 | 0 | Guiding Star |
| 16 | Big Tom | 5 | 6.0 | +15% | -15% | -10% | +10% | +10% | -5 | Mercy Hammer |
| 17 | Diego Vargas | 3 | 7.0 | -15% | +10% | 0 | 0 | 0 | +5 | Clockwork Nurse |
| 18 | Grey Wolf | 2 | 7.4 | +20% | -10% | +25% | -20% | 0 | 0 | Syringe Rifle |
| 19 | Knuckles Malone | 4 | 6.8 | +10% | 0 | -30% | 0 | +10% | -10 | Herb Spade and Mercy Hammer |
| 20 | Running Elk | 3 | 8.0 | 0 | +5% | 0 | -10% | -5% | 0 | Spear of Relief |
| 21 | Chief Stone Bear | 4 | 6.4 | -10% | -10% | 0 | +15% | +10% | +10 | Elderbloom |

| Character | Passive | Model |
|---|---|---|
| Father Elias | Balanced. Cured villagers are immune 2s longer | `Character_Priest_Male_01` |
| Rosa Delgado | Brew weapons attack 10% faster | `Character_Mexican_Female_01` |
| Buck Harlan | +1% cure power for every metre to the target | `Character_Hunter_Male_01` |
| Old Pete | Cures have a 10% chance to dig up 3 coins | `Character_GoldMiner_Male_01` |
| Clara Whitlock | Pickup radius is doubled | `Character_Traveller_Female_01` |
| Silas Crane | Weapons and relics cost 12% less | `Character_SnakeOilSales_Male_01` |
| Willow | Herbal weapons attack 15% faster | `Character_NativeAmerican_Female_01` |
| Mateo Cruz | +15% attack speed for 3s after a cure | `Character_Mexican_Male_01` |
| Dusty Jack | Herbal weapons have 25% more contact area | `Character_GoldMiner_Male_02` |
| Sergeant Cole | Starts with 2 weapons, but the shop shows 1 fewer relic | `Character_Soldier_Male_01` |
| Swift Hawk | After running 25m, the next hit is a miracle cure | `Character_NativeAmericanWarrior_Male_01` |
| Grandmother Aiyana | Villagers near her (6m) are infected 25% slower | `Character_NativeAmericanElder_Female_01` |
| Red McGraw | +25% coins, but weapons and relics cost 10% more | `Character_Bandit_Male_01` |
| Captain Hargrove | Healthy villagers within 8m help: each gives +2% cure power | `Character_Captain_Male_01` |
| Tala | The first hit on every target does double cure | `Character_NativeAmericanWarrior_Female_01` |
| Big Tom | Pushes infected away when he loses a heart | `Character_Thug_Male_01` |
| Diego Vargas | Spark weapons attack 30% faster | `Character_Mexican_Male_02` |
| Grey Wolf | +30% cure power while no infected is within 6m | `Character_NativeAmericanWarrior_Male_02` |
| Knuckles Malone | Starts with 2 weapons, but only finds Touch weapons (stage 4: Touch set bonuses need 1 fewer weapon) | `Character_Thug_Male_02` |
| Running Elk | Each cure gives +3% move speed for 5s (max 30%) | `Character_NativeAmericanWarrior_Male_03` |
| Chief Stone Bear | Starts with a Legendary weapon, but shop weapons cost 20% more | `Character_NativeAmericanChief_Male_01` |

**Unlock rules**

- A win with any unlocked character unlocks the next one in the list.
- Locked characters appear as silhouettes, with their name and "Clear wave 20 to unlock".
- Unlocks and each character's best wave are saved permanently. Losing never removes them.
- Knuckles Malone is only offered Touch weapons.
- Until stage 4 adds the 13 missing weapons, 15 characters start with a stand-in from the same family and rarity. Each one switches to its real weapon by itself once that weapon exists.

Resist lowers the infection you take. Luck is added to the base of 20 and raises the odds of better rarities and drops.

Several models are Native American characters. Their kits are based on role and playstyle; please review their names and outfits with care before release.

## Shop and rarity

**Income per wave**

| Source | Coins |
|---|---|
| Each cure | 1, or 3 for a Brute, more for later ones; up to x1.5 in a combo; elites pay double |
| Each healthy villager at the end | 1 |
| Clearing the wave | 8 + 2 per wave number |
| Village health bonus | up to 5 + 1 per wave number |
| Curing a boss | 60, 100, 150, then the win |

**Shop rules**

- **Weapon offers:** 3 random weapons after every wave, shown with the blessings and paid for with coins. About 1 in 4 offers copy a weapon you carry (Epic copies from wave 4, Legendary from wave 9), so combining does not rely on luck alone.
- **Relic shop:** 5 random relics, on the next screen.
- The first reroll costs 5 coins plus the wave number, then +3 each time. Weapons and relics reroll separately.
- Selling a weapon returns half its price.
- Prices rise 7% per wave.
- The aim is to afford 1 to 3 of the 8 items on offer each wave, so every purchase is a choice.

| Rarity | Base price | Waves 1-4 | Waves 5-9 | Waves 10-14 | Waves 15-20 |
|---|---|---|---|---|---|
| Common | 25 | 75% | 55% | 38% | 25% |
| Rare | 50 | 23% | 32% | 35% | 33% |
| Epic | 95 | 2% | 11% | 20% | 26% |
| Legendary | 170 | 0% | 2% | 6% | 13% |
| Mythic | 300 | 0% | 0% | 1% | 3% |

## Infected types

When a villager is infected, the wave decides which type they become. Curing any type gives you back a healthy villager. Runner and Brute already exist in the game; the rest are new.

Speed and reach are compared with a Shambler. Resistance is the wave 1 value and grows as described above.

| Type | From wave | Resistance | Speed | Reach | Coins | Max at once | Role |
|---|---|---|---|---|---|---|---|
| Shambler | 1 | 30 | x1.00 | x1.00 | 1 | No limit | Basic |
| Runner | 2 | 22 | x1.35 | x0.85 | 1 | No limit | Fast |
| Crawler | 3 | 18 | x0.70 | x0.80 | 1 | No limit | Ambusher |
| Brute | 4 | 90 | x0.80 | x1.50 | 3 | 4 | Heavy |
| Spitter | 6 | 36 | x0.90 | x0.90 | 6 | 4 | Ranged |
| Screamer | 7 | 42 | x1.00 | x1.00 | 7 | 2 | Support |
| Shieldbearer | 8 | 60 | x0.85 | x1.00 | 7 | 3 | Heavy |
| Leaper | 9 | 36 | x1.10 | x0.90 | 7 | 3 | Fast |
| Spreader | 11 | 54 | x0.95 | x1.00 | 8 | 3 | Zone |
| Bloater | 12 | 78 | x0.70 | x1.20 | 8 | 3 | Heavy |
| Mender | 13 | 48 | x0.95 | x0.80 | 10 | 2 | Support |
| Stalker | 14 | 42 | x1.15 | x0.90 | 9 | 3 | Ambusher |
| Relapser | 16 | 48 | x1.00 | x1.00 | 8 | 4 | Trick |
| Hexer | 17 | 66 | x0.80 | x0.90 | 11 | 2 | Support |
| Herder | 18 | 72 | x0.90 | x1.00 | 12 | 1 | Support |
| Colossus | 19 | 270 | x0.60 | x2.00 | 20 | 1 | Heavy |

| Type | What it does | How to deal with it | How to recognise it |
|---|---|---|---|
| Shambler | Hunts by sight, sound and smell. The standard infected | Anything | Green tint |
| Runner | Sprints and flanks you. Weak, but catches fleeing villagers | Shot, Spark | Orange, slightly small |
| Crawler | Lies still in cover until someone is within 5m, then lunges once | Zones and auto-aim reveal it | Pale yellow, crawling, no ground circle until it moves |
| Brute | Slow, with a wide infection circle. Cannot be pushed | Keep your distance; Light, Shot | Purple, large |
| Spitter | Stays 8m away and lobs bile. The puddle infects for 3s after a 1s warning circle | Keep moving; long-range Shot | Lime, swollen cheeks, dripping |
| Screamer | Stops and screams for 1.5s when it sees you. Everyone within 12m charges you | Any stun or 6 cure during the scream stops it | White, head thrown back |
| Shieldbearer | Carries a door. Blocks 70% of Shot and Touch cure from the front | Splashes, zones, or getting behind it | Holds a wooden door |
| Leaper | Crouches for 0.6s, then jumps up to 7m, over fences | Step aside; it is dazed for 1s after landing | Red, hunched |
| Spreader | Leaves a trail that infects anyone standing in it for 4s | Cure it early; Herbal zones erase the trail | Brown, dripping footprints |
| Bloater | When cured, releases a 3m infectious cloud for 2s | Cure it away from villagers; Shot | Round, pulsing green |
| Mender | Restores 4 resistance per second to infected within 7m, but not to itself | Cure it first; Guiding Star, Syringe Rifle | Dark teal, linked by threads |
| Stalker | Nearly invisible beyond 6m. Only attacks villagers who are alone | Light weapons reveal it for 4s | Shimmering outline |
| Relapser | Turns back 4s after being cured, once, with half resistance | Hit it again while it glows, or stand within 3m of it | Flickers between healthy and green |
| Hexer | Your weapons are 30% slower within 8m of it | Outrange it, or rush it with Touch | Violet, floating rags |
| Herder | Infected within 10m are 20% faster and hunt as a group | Cure it first; the group scatters for 3s | Tall, carries a lantern pole |
| Colossus | Walks straight at the biggest group of villagers and smashes through fences | All weapons together; it slows by 25% at half resistance | Giant, cracked skin |

**Rules that keep it fair**

- A new type arrives on every wave without a boss. Its name and a one-line tip show at the start, and at least one is guaranteed to appear that wave, even if its share is small.
- If a type is at its limit, the next villager becomes a Shambler instead.
- Every special attack has a warning you can see and hear.
- Weapons still target the nearest infected first, so you choose targets by where you stand.

### Elites

From wave 8, 5% of newly infected villagers become elites, rising by 1% each wave to 17% on wave 20. Elites have double resistance, a gold outline and one trait. Curing one pays double coins and always drops something. Shamblers, Runners, Brutes and Leapers can be elite.

| Trait | Effect |
|---|---|
| Hardened | Takes 25% less cure |
| Swift | 25% faster |
| Contagious | Infects twice as fast |
| Regenerating | Restores 5% resistance per second if not hit for 2s |
| Anchored | Cannot be slowed, stunned, rooted or pushed |
| Vengeful | When cured, all infected within 6m speed up 30% for 3s |

### Patient zero strains

Patient zeros still cannot be cured, and weapons ignore them. From wave 6, each one is picked at random from the strains unlocked so far, with no repeats until all have been used.

| Strain | From wave | What it does |
|---|---|---|
| The Carrier | 1 | Seeks out groups of villagers, as today |
| The Sprinter | 6 | 25% faster, but rests for 2s after each infection |
| The Sower | 9 | Leaves an infectious trail behind it for 3s |
| The Whisperer | 13 | Draws healthy villagers within 8m slowly towards it |
| The Shade | 16 | Vanishes for 3s every 10s; the minimap still shows it |

## The 20 waves

| Wave | Length | Villagers | Patient zeros | Shambler resistance | New |
|---|---|---|---|---|---|
| 1 | 45s | 16 | 1 | 30 | Shambler |
| 2 | 50s | 18 | 1 | 33 | Runner |
| 3 | 55s | 20 | 1 | 35 | Crawler |
| 4 | 60s | 22 | 1 | 38 | Brute |
| 5 | 65s | 24 | 2 | 41 | Boss 1: The Butcher |
| 6 | 70s | 26 | 2 | 44 | Spitter |
| 7 | 75s | 28 | 2 | 46 | Screamer |
| 8 | 80s | 30 | 2 | 49 | Shieldbearer |
| 9 | 85s | 32 | 3 | 52 | Leaper |
| 10 | 90s | 34 | 3 | 54 | Boss 2: The Twins |
| 11 | 90s | 36 | 3 | 57 | Spreader |
| 12 | 90s | 38 | 3 | 60 | Bloater |
| 13 | 90s | 38 | 4 | 62 | Mender |
| 14 | 90s | 38 | 4 | 65 | Stalker |
| 15 | 90s | 38 | 4 | 68 | Boss 3: The Preacher |
| 16 | 90s | 38 | 4 | 70 | Relapser |
| 17 | 90s | 38 | 5 | 73 | Hexer |
| 18 | 90s | 38 | 5 | 76 | Herder |
| 19 | 90s | 38 | 5 | 79 | Colossus |
| 20 | 90s | 38 | 5 | 81 | Final boss: The First Infected |

### What each wave is made of

The share of newly infected villagers that become each type.

| Wave | Mix |
|---|---|
| 1 | Shambler 100% |
| 2 | Shambler 85%, Runner 15% |
| 3 | Shambler 65%, Runner 15%, Crawler 20% |
| 4 | Shambler 60%, Runner 20%, Crawler 10%, Brute 10% |
| 5 | Shambler 70%, Runner 20%, Crawler 10% |
| 6 | Shambler 50%, Runner 20%, Brute 10%, Spitter 20% |
| 7 | Shambler 50%, Runner 25%, Crawler 10%, Screamer 15% |
| 8 | Shambler 45%, Runner 15%, Spitter 15%, Shieldbearer 25% |
| 9 | Shambler 40%, Runner 25%, Brute 10%, Leaper 25% |
| 10 | Shambler 60%, Runner 25%, Spitter 15% |
| 11 | Shambler 35%, Runner 15%, Crawler 15%, Shieldbearer 15%, Spreader 20% |
| 12 | Shambler 35%, Runner 20%, Screamer 10%, Leaper 15%, Bloater 20% |
| 13 | Shambler 30%, Runner 20%, Brute 20%, Shieldbearer 15%, Mender 15% |
| 14 | Shambler 30%, Runner 20%, Spitter 15%, Crawler 15%, Stalker 20% |
| 15 | Shambler 50%, Runner 25%, Shieldbearer 15%, Leaper 10% |
| 16 | Shambler 25%, Runner 20%, Spreader 15%, Bloater 15%, Relapser 25% |
| 17 | Shambler 25%, Runner 20%, Brute 15%, Spitter 15%, Leaper 15%, Hexer 10% |
| 18 | Shambler 25%, Runner 25%, Mender 10%, Stalker 15%, Relapser 20%, Herder 5% |
| 19 | Shambler 25%, Runner 20%, Shieldbearer 15%, Bloater 15%, Hexer 10%, Screamer 10%, Colossus 5% |
| 20 | Shambler 45%, Runner 30%, Leaper 15%, Relapser 10% |

Wave time totals about 26 minutes. With shop visits, expect roughly 35 to 40 minutes for a full run, so unlocking all 21 characters takes 20 wins, or at least 12 hours.

Boss waves end early if you cure the boss. If the timer runs out first on waves 5, 10 or 15, you survive but miss the boss reward. On wave 20 there is no timer: you must cure the First Infected to win.

## Bosses

| Boss | Wave | Resistance | How it fights | How to beat it |
|---|---|---|---|---|
| The Butcher | 5 | 250 | Slow and huge. Charges in a straight line after a 1s warning | Sidestep the charge; it is stunned for 2s if it hits a wall |
| The Twins | 10 | 250 each | One hunts you, the other hunts villagers. If one is cured, the other becomes 30% faster | Bring both low before curing either |
| The Preacher | 15 | 900 | Stands still and preaches; villagers within 7m slowly turn. Teleports every 12s | Rush him after each teleport |
| The First Infected | 20 | 1500 | Below 66% it summons 4 Runners every 15s. Below 33% its infection circle doubles | Clear the Runners first and use long range at the end |

Bosses can be slowed but not stopped, rooted or pushed.

## Stats and rules

| Stat | Base | Limit | Meaning |
|---|---|---|---|
| Hearts | 3 | 1 to 12 | Lost when your infection bar fills |
| Move speed | 7.0 | 2 to 16 | Metres per second |
| Cure power | 100 | 50 to 500 | Multiplies every hit |
| Attack speed | 100 | 50 to 300 | At 200, weapons fire twice as often |
| Range | 100 | 50 to 170 | How far weapons reach |
| Contact area | 100 | 50 to 200 | Changes the contact radius |
| Infection taken | 100 | 15 to 500 | Lower is better |
| Recovery | 12% per second | none | How fast your infection bar drains when safe |
| Luck | 20 | 1 to 100 | The chance of Epic or better, and of drops, is multiplied by luck / 20 |
| Miracle chance | 5% | 60% | Chance of double cure |
| Pickup radius | 1.6m | 10m | Collects coins and powerups |
| Coin gain | 100 | 1000 | Coin multiplier |

- Every percentage multiplies the current value, so bonuses build on each other. Example: luck 20 with +10% is 22, and another +10% makes 24.2.
- Blessing cards and relics show the stat before and after.
- A hit is: weapon cure x rarity step x cure power / 100 x 2 if it is a miracle.
- Freshly cured villagers are immune for 1.5s.

## Controls

| Action | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Move | WASD or arrows | Left stick | Left thumb stick |
| Attack | Automatic | Automatic | Automatic |
| Pause | Esc | Start | Pause button |

Moving is the only thing you do during a wave, so mobile play works with one thumb.

## Editing the game in Unity

All game data is in `Assets/_SOs/Resources`. Select an asset to change it in the Inspector.

| Folder | What you can edit |
|---|---|
| Characters | Portrait, model, hearts, speed, stats, passive text and strength, start weapons, unlock order |
| Enemies | Resistance, speed, reach, size, colour, first wave, how common it is, rewards |
| Weapons, Relics, Blessings | Name, description, icon, rarity and numbers |
| Stats | Name, icon and starting value |
| PowerUps | Name, duration and strength |
| Rarities | Colour, price and chance at each wave |
| Settings | Waves and difficulty, economy, loot, combat |
| Visuals | Effect prefabs and UI sprites |

- **Keep the `Resources` folder.** The game loads the assets from it by folder name.
- **Icons:** replace a picture in `Assets/_Prefabs/Icons`, or drag another sprite into the asset's Icon or Portrait field.
- **New character, weapon, relic or blessing:** right-click in the matching folder, then Create > Poison Prison. Give it an Id no other asset there uses. It is in the game straight away.
- **Enemies, rarities, power-ups and stats** have one asset for each type in code. A new type needs code first.
- **Descriptions** are plain text, so update them when you change a number. The green before and after line updates by itself.
- **Passives and special effects** have their numbers on the asset (Passive Amount, Effect Amount). What they do is in code.

## Screens

- **Main menu:** New Game shows how many of the 21 characters are unlocked and opens the character screen.
- **Character select:** portrait grid, the 3D character standing in the village, stat bars, passive, starting weapon and best wave.
- **In game:** hearts, infection bar, wave timer, outbreak bar, coins, minimap, and 5 weapon slots with rarity-coloured frames and cooldown rings. Active synergies show as small icons beside the slots.
- **Icons:** every weapon, relic, blessing and stat has its own picture. The current ones are placeholders with initials.
- **Tooltips:** weapons and stats show only their picture. Hovering for about a third of a second shows the name, and for weapons also the rarity, description and numbers. Holding a finger on it does the same.
- **After each wave:** 3 free blessings to choose from, 3 weapons for sale, and your 5 weapons with Combine and Sell. An offer that would combine or complete a synergy is pointed out.
- **Relic shop:** 5 relics, your weapons, relics and blessings owned, all stats, and family progress.
- **Item book:** every weapon, relic and synergy found so far.
- **Game over and victory:** three panels with the run's results, final stats, and the weapons, relics and blessings carried. Victory also names the newly unlocked character.

**Rarity colours:** Common grey, Rare blue, Epic purple, Legendary gold, Mythic red.

## Saving

- A run is saved at each shop, so you can quit and continue. This keeps character, wave, coins, hearts, weapons with rarity, relics and blessings.
- Saved runs from the current version will not work with the new items and will be cleared once. Records are kept.

## What gets removed

- Usable items: Antidote, Speed Tonic, Garlic Ward, Calming Bell, and their hotbar and keys
- Click, tap and stick aiming, and the aim marker
- Potion count, potion capacity, free wave potions and potion pickups
- Waves beyond 20

## Build order

1. **Weapon core:** resistance, auto-aim, 5 slots, Splash Potion plus 5 more weapons, and the first 4 infected types; remove usable items.
2. **Run structure:** 20 waves, victory screen, new shop, rarities, merging, relics and blessings.
3. **Characters:** selection screen, 21 characters, unlocks and saving.
4. **Full arsenal:** remaining 24 weapons, family sets and pairs.
5. **Enemies, bosses and balance:** the other 12 infected types, elites, strains, 4 boss fights, tuning. Until then, waves use the first 4 types.

## Art needed

Infected types reuse the villager models with different tints, sizes and effects. The Shieldbearer needs a door prop, the Herder a lantern pole, and the Crawler a crawling animation; the project has none yet.

These weapons have a suitable model in the project already:

- Splash Potion: existing potion
- Tonic Revolver: `SM_Wep_Revolver_01`
- Syringe Rifle: `SM_Wep_Rifle_01`
- Scatter Sprayer: `SM_Wep_Shotgun_01`
- Serum Carbine: `SM_Wep_Rifle_02`
- Gatling Doser: `SM_Wep_ChainGun_01`
- Healing Seeds: `SM_Env_Flower_01`
- Blessed Lantern: `SM_Prop_Lantern_01`
- Healer's Lancet: `SM_Wep_Knife_01`
- Herb Spade: `SM_Wep_Spade_01`
- Mercy Hammer: `SM_Wep_Hammer_01`
- Spear of Relief: `SM_Wep_Spear_01`
- Saint's Sabre: `SM_Wep_Sword_01`

The other 17 need a model or an effect. Several can be effects only (smoke, beams, sparks), using the particle packs already in the project. Every weapon and relic also needs an icon.
