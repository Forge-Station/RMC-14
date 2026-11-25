# S.P.E.C.I.A.L. System Integration Analysis

## Overview

This document contains the analysis of existing game systems that can be adapted for a Fallout-style S.P.E.C.I.A.L. attribute system.

---

## S - Strength (Сила)

### Affected Systems:
| System | File | Event/Hook | Effect |
|--------|------|------------|--------|
| **Melee Damage** | `Content.Shared\Weapons\Melee\SharedMeleeWeaponSystem.cs` | `GetMeleeDamageEvent` | +5% damage per point |
| **Heavy Attack** | Same | `GetHeavyDamageModifierEvent` | Bonus multiplier |
| **Throwing Distance** | `Content.Shared\Throwing\ThrowingSystem.cs` | `BeforeThrowEvent` | Modify `ThrowSpeed` |
| **Throwing Damage** | Same | `TryThrow()` | Scale impulse |

### Key Files:
- `Content.Shared\_RMC14\Weapons\Melee\SharedRMCMeleeWeaponSystem.cs`
- `Content.Shared\_RMC14\Weapons\Melee\MeleeDamageMultiplierComponent.cs`
- `Content.Shared\Throwing\BeforeThrowEvent.cs`

### Integration Pattern:
```csharp
SubscribeLocalEvent<GetMeleeDamageEvent>(OnGetMeleeDamage);
// args.Damage *= (1 + (Strength - 5) * 0.05f);
```

---

## P - Perception (Восприятие)

### Affected Systems:
| System | File | Event/Hook | Effect |
|--------|------|------------|--------|
| **Weapon Accuracy** | `Content.Shared\_RMC14\Weapons\Ranged\CMGunSystem.cs` | `GetWeaponAccuracyEvent` | +accuracy multiplier |
| **Weapon Spread** | Same | `GunRefreshModifiersEvent` | Reduce MinAngle/MaxAngle |
| **Projectile Range** | `Content.Shared\_RMC14\Projectiles\RMCProjectileSystem.cs` | Accuracy falloff | Extend effective range |
| **Aim Speed** | `Content.Shared\_RMC14\Weapons\Ranged\AimedShot\SharedRMCAimedShotSystem.cs` | `AimDuration` | Reduce aim time |
| **Detection Range** | `Content.Shared\_RMC14\Rangefinder\RangefinderComponent.cs` | `Range` property | Extend spotting range |

### Key Files:
- `Content.Shared\_RMC14\Weapons\Ranged\GetWeaponAccuracyEvent.cs`
- `Content.Shared\_RMC14\Weapons\Ranged\RMCWeaponAccuracyComponent.cs`
- `Content.Shared\Weapons\Ranged\Events\GunRefreshModifiersEvent.cs`

---

## E - Endurance (Выносливость)

### Affected Systems:
| System | File | Event/Hook | Effect |
|--------|------|------------|--------|
| **Max Health** | `Content.Shared\Mobs\Components\MobThresholdsComponent.cs` | Thresholds dict | Scale death/crit thresholds |
| **Damage Resistance** | `Content.Shared\Damage\Systems\DamageableSystem.cs` | `DamageModifyEvent` | Reduce incoming damage |
| **Stamina Max** | `Content.Shared\_RMC14\Stamina\RMCStaminaComponent.cs` | `Max` property | Increase max stamina |
| **Stamina Regen** | Same | `RegenPerTick` | Faster regeneration |
| **Radiation Resist** | `Content.Shared\Damage\Components\DamageableComponent.cs` | `RadiationDamageTypeIDs` | Reduce rad damage |

### Key Files:
- `Content.Shared\Damage\DamageModifierSet.cs` - Coefficients and FlatReduction
- `Content.Shared\_RMC14\Damage\DamageReceivedModifierComponent.cs` - Pattern to follow
- `Content.Shared\Armor\SharedArmorSystem.cs`

### Integration Pattern:
```csharp
// Subscribe after armor systems
SubscribeLocalEvent<DamageModifyEvent>(OnDamageModify, after: [typeof(CMArmorSystem)]);
// args.Damage *= (1 - (Endurance - 5) * 0.02f);
```

---

## C - Charisma (Харизма)

### Affected Systems:
| System | File | Event/Hook | Effect |
|--------|------|------------|--------|
| **Store Prices** | `Content.Server\Store\Systems\StoreSystem.cs` | `ListingDataWithCostModifiers` | Price discounts |
| **NPC Disposition** | `Content.Shared\_RMC14\NPC\Systems\NpcFactionSystem.cs` | Faction relations | Faster friendship |
| **Trade Prices** | `Content.Shared\Cargo\PriceCalculationEvent.cs` | `Price` property | Better buy/sell rates |

### Key Files:
- `Content.Shared\Store\Components\StoreComponent.cs`
- `Content.Shared\Store\ListingPrototype.cs` - CostModifiers system
- `Content.Shared\StoreDiscount\Components\StoreDiscountComponent.cs`

### Notes:
- **No dialogue system exists** - would need to create
- **No companion system exists** - would need to create
- Store system has built-in cost modifier support - easy integration

---

## I - Intelligence (Интеллект)

### Affected Systems:
| System | File | Event/Hook | Effect |
|--------|------|------------|--------|
| **Crafting Time** | `Content.Shared\_Forge\Crafting\CFSharedCraftingSystem.cs` | `CraftTime` | Reduce craft duration |
| **Crafting Quality** | `Content.Shared\_Forge\Crafting\Requirements\CFCraftCondition.cs` | Conditions | Better success rate |
| **Healing Speed** | `Content.Shared\Medical\Healing\HealingSystem.cs` | `Delay` | Faster medical actions |
| **Healing Amount** | Same | Damage change | More effective healing |
| **Lockpicking** | `Content.Shared\Lock\LockSystem.cs` | `UnlockTime` | Faster lockpicking |
| **Construction** | `Content.Shared\_RMC14\Construction\RMCConstructionSystem.cs` | `DoAfterTime` | Faster building |
| **Skill Learning** | `Content.Shared\_RMC14\Marines\Skills\SkillsSystem.cs` | `IncrementSkill()` | Faster skill gain |

### Key Files:
- `Content.Server\_Forge\Crafting\CFWorkbenchSystem.cs`
- `Content.Shared\_RMC14\Marines\Skills\SkillsComponent.cs` - Pattern for stats
- `Content.Shared\_RMC14\Marines\Skills\SkillDefinitionComponent.cs`

### Notes:
- **No experience system exists** - would need to create
- Skills system provides good foundation pattern

---

## A - Agility (Ловкость)

### Affected Systems:
| System | File | Event/Hook | Effect |
|--------|------|------------|--------|
| **Movement Speed** | `Content.Shared\Movement\Systems\MovementSpeedModifierSystem.cs` | `RefreshMovementSpeedModifiersEvent` | +5% speed per point |
| **Evasion** | `Content.Shared\_RMC14\Evasion\EvasionSystem.cs` | `EvasionRefreshModifiersEvent` | +2 evasion per point |
| **Wield Delay** | `Content.Shared\_RMC14\Wieldable\RMCWieldableSystem.cs` | `GetWieldDelayEvent` | -50ms per point |
| **Action Speed** | `Content.Shared\DoAfter\DoAfterArgs.cs` | `Delay` property | Reduce all DoAfter times |
| **Reload Speed** | Various | DoAfter events | Faster reloading |

### Key Files:
- `Content.Shared\Movement\Components\MovementSpeedModifierComponent.cs`
- `Content.Shared\_RMC14\Evasion\EvasionComponent.cs`
- `Content.Shared\_RMC14\Wieldable\Events\GetWieldDelayEvent.cs`
- `Content.Shared\_RMC14\DoAfter\RMCDoAfterSystem.cs`

### Integration Pattern:
```csharp
SubscribeLocalEvent<RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
// args.ModifySpeed(1 + (Agility - 5) * 0.05f);
```

---

## L - Luck (Удача)

### Affected Systems:
| System | File | Event/Hook | Effect |
|--------|------|------------|--------|
| **Critical Hits** | `Content.Shared\_RMC14\Damage\SharedRMCDamageableSystem.cs` | `DamageModifyEvent` | +0.5% crit per point |
| **Loot Drops** | `Content.Shared\Storage\EntitySpawnEntry.cs` | `SpawnProbability` | Better drop rates |
| **Evasion** | `Content.Shared\_RMC14\Evasion\EvasionComponent.cs` | `ModifiedEvasion` | Small dodge bonus |
| **Accuracy** | `Content.Shared\_RMC14\Weapons\Ranged\CMGunSystem.cs` | `GetWeaponAccuracyEvent` | Small hit bonus |
| **Critical Grace** | `Content.Shared\_RMC14\Xenonids\CriticalGrace\CriticalGraceSystem.cs` | `GetCriticalGraceTimeEvent` | Longer survival |

### Key Files:
- `Content.Shared\_RMC14\Random\RMCPseudoRandomSystem.cs`
- `Content.Shared\_RMC14\Random\Xoroshiro64S.cs`
- All systems use `IRobustRandom _random` for rolls

### Notes:
- **No critical hit system exists** - would need to create
- **No gambling system exists**
- Loot system uses `EntitySpawnCollection.GetSpawns()` with probabilities

---

## Recommended Implementation Structure

```
Content.Shared/_Forge/Special/
├── SpecialStatsComponent.cs       # Stats storage (S.P.E.C.I.A.L. values)
├── SpecialStat.cs                 # Enum definition
├── SpecialStatsSystem.cs          # Base system with stat queries
├── Modifiers/
│   ├── StrengthModifierSystem.cs  # Melee damage, throwing
│   ├── PerceptionModifierSystem.cs # Accuracy, spread, aim speed
│   ├── EnduranceModifierSystem.cs # Health, resistance, stamina
│   ├── CharismaModifierSystem.cs  # Prices, NPC relations
│   ├── IntelligenceModifierSystem.cs # Crafting, healing, skills
│   ├── AgilityModifierSystem.cs   # Speed, evasion, action speed
│   └── LuckModifierSystem.cs      # Crits, loot, random events

Content.Server/_Forge/Special/
├── SpecialStatsSystem.cs          # Server overrides
└── (modifier system overrides as needed)

Resources/Prototypes/_Forge/Special/
├── stats.yml                      # Stat definitions
└── modifiers.yml                  # Modifier configurations
```

---

## Key Events to Subscribe

| Stat | Primary Events |
|------|----------------|
| **STR** | `GetMeleeDamageEvent`, `BeforeThrowEvent`, `GetHeavyDamageModifierEvent` |
| **PER** | `GetWeaponAccuracyEvent`, `GunRefreshModifiersEvent` |
| **END** | `DamageModifyEvent`, `MapInitEvent` (for thresholds) |
| **CHR** | `PriceCalculationEvent`, store open events |
| **INT** | DoAfter events, `IncrementSkill` hook |
| **AGI** | `RefreshMovementSpeedModifiersEvent`, `EvasionRefreshModifiersEvent`, `GetWieldDelayEvent` |
| **LCK** | `DamageModifyEvent` (crits), `GetSpawns` wrapper |

---

## Existing Patterns to Follow

1. **SkillsComponent/SkillsSystem** - Dictionary-based stat storage with event modifiers
2. **DamageReceivedModifierComponent** - How to apply damage modifiers
3. **EvasionComponent** - How to use refresh modifier events
4. **MovementSpeedModifierSystem** - How to apply speed multipliers
5. **CMGunSystem** - How to apply accuracy modifiers

---

## Systems That Need to Be Created

1. **Critical Hit System** - Roll for bonus damage on attacks
2. **Experience/Leveling System** - For Intelligence skill learning bonus
3. **Dialogue System** - For Charisma speech checks
4. **Companion System** - For Charisma companion effectiveness
5. **Carry Weight System** - For Strength encumbrance
