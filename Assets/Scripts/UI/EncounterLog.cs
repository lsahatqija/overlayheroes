using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OverlayHeroes.Combat;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    internal enum EncounterEvent
    {
        Run, Progress, Spawn, Recruitment, Roster, Cast, Interrupt, Damage, Heal,
        Death, Status, Recovery, Level, Reward, Dialogue
    }

    internal readonly struct LogActor
    {
        internal readonly string Name;
        internal readonly Color Color;
        internal readonly bool RegularEnemy;
        internal readonly int Id;

        internal LogActor(Actor actor)
        {
            Id = actor == null ? 0 : actor.GetInstanceID();
            Name = actor == null ? "" : actor.name;
            Color = default;
            RegularEnemy = false;
            if (actor is Hero hero && hero.GetHeroData() is HeroData heroData)
            {
                Name = heroData.HeroClass.ToString();
                Color = heroData.logColor;
            }
            else if (actor is Enemy enemy && enemy.GetEnemyData() is EnemyData enemyData)
            {
                Name = enemyData.EnemyClass;
                Color = enemyData.logColor;
                RegularEnemy = enemyData.EnemyType != EnemyRank.Boss;
            }
        }

        internal string Render(bool sentenceStart = false)
        {
            string name = string.IsNullOrWhiteSpace(Name) ? "actor" : Name;
            string article = RegularEnemy
                ? ("aeiou".IndexOf(char.ToLowerInvariant(name[0])) >= 0 ? "an " : "a ")
                : "the ";
            if (sentenceStart)
                article = char.ToUpperInvariant(article[0]) + article.Substring(1);
            return article + RenderName();
        }

        internal string RenderName() => EncounterLogEntry.Bold(
            string.IsNullOrWhiteSpace(Name) ? "actor" : Name, Color.a > 0f ? Color : (Color?)null);
    }

    internal readonly struct LogAbility
    {
        internal readonly string Name;
        internal readonly DamageType? Type;

        internal LogAbility(Ability ability)
        {
            Name = ability == null ? null : ability.abilityName;
            Type = ability != null && ability.damage.enabled ? ability.damage.type : (DamageType?)null;
        }

        internal string Render() => EncounterLogEntry.Bold(Name ?? "Unknown ability",
            Type.HasValue ? DamageNumbersService.GetNumberColor(Type.Value) : (Color?)null);
    }

    internal sealed class EncounterLogEntry
    {
        const string HealthText = "<color=#8D1717>Health</color>";
        const string StaminaText = "<color=#24733C>Stamina</color>";
        const string AscendedText = "<color=#B58A45>Ascended</color>";

        internal long Sequence;
        internal double Elapsed;
        internal EncounterEvent Kind;
        internal bool Detail;
        internal string Message;
        internal string Speaker;
        internal LogActor[] Roster;
        internal LogActor Source;
        internal LogActor Target;
        internal LogAbility Ability;
        internal DamageType NumberType;
        internal DamageOutcome Outcome;
        internal bool Critical;
        internal bool StatusTick;
        internal float Amount;
        internal int Ticks = 1;

        internal static string Safe(string value) => (value ?? "").Replace("<", "＜").Replace(">", "＞");
        internal static string Bold(string value, Color? color = null) => color.HasValue
            ? $"<b><color=#{ColorUtility.ToHtmlStringRGBA(color.Value)}>{Safe(value)}</color></b>"
            : $"<b>{Safe(value)}</b>";

        internal string Render()
        {
            int seconds = (int)Elapsed;
            string message = Kind switch
            {
                EncounterEvent.Cast => $"{Source.Render(true)} cast {Ability.Render()}" +
                    (Target.Id != 0 && Target.Id != Source.Id ? $" at {Target.Render()}." : "."),
                EncounterEvent.Interrupt => $"{Source.Render(true)} stopped casting {Ability.Render()}.",
                EncounterEvent.Recruitment => $"{Source.Render(true)} was recruited for {Message} Essence.",
                EncounterEvent.Roster or EncounterEvent.Status => $"{Source.Render(true)} {Message}",
                EncounterEvent.Recovery => $"{Source.Render(true)} ran out of {StaminaText} and began recovering.",
                EncounterEvent.Level => $"{Source.RenderName()} {AscendedText} to Level {Message}",
                EncounterEvent.Spawn => $"{Message} began. Enemies: {string.Join(", ", Roster.Select(actor => actor.Render()))}.",
                EncounterEvent.Dialogue => $"{Bold(Speaker)}: {Safe(Message)}",
                EncounterEvent.Death => RenderDeath(),
                EncounterEvent.Damage => RenderDamage(),
                EncounterEvent.Heal => $"{Source.Render(true)} restored {Number(Amount, DamageType.Holy)} {HealthText} to {Target.Render()}.",
                _ => Message
            };
            return $"[{seconds / 60:00}:{seconds % 60:00}] {message}";
        }

        string RenderDeath()
        {
            string damage = $" ({Number(Amount, NumberType)} damage).";
            if (Source.Id == 0 || Source.Id == Target.Id && Ability.Name == null)
                return $"{Target.Render(true)} died" + damage;
            if (Source.Id == Target.Id)
                return $"{Target.Render(true)} died from their own {Ability.Render()}" + damage;
            string ability = Ability.Name != null ? $" with {Ability.Render()}" : "";
            return $"{Source.Render(true)} killed {Target.Render()}{ability}" + damage;
        }

        string RenderDamage()
        {
            string ability = Ability.Name != null ? $" with {Ability.Render()}" : "";
            if (Outcome == DamageOutcome.Dodge)
                return $"{Target.Render(true)} dodged {Source.Render()}'s attack{ability}.";
            if (Outcome == DamageOutcome.Miss)
                return $"{Source.Render(true)} missed {Target.Render()}{ability}.";
            string number = Number(Amount, NumberType);
            if (StatusTick)
                return $"{NumberType} dealt {number} damage to {Target.Render()}" +
                    (Ticks > 1 ? $" over {Ticks} ticks." : ".");
            if (Source.Id == 0)
                return $"{Target.Render(true)} took {number} damage.";
            return $"{Source.Render(true)} {(Critical ? "critically hit" : "hit")} {Target.Render()}{ability} for {number} damage.";
        }

        static string Number(float amount, DamageType type) =>
            Bold(amount.ToString("0.##", CultureInfo.CurrentCulture), DamageNumbersService.GetNumberColor(type));
    }

    internal static class EncounterLog
    {
        internal const int Capacity = 1000;
        static readonly List<EncounterLogEntry> entries = new List<EncounterLogEntry>(Capacity);
        internal static IReadOnlyList<EncounterLogEntry> Entries => entries;
        internal static int Version { get; private set; }
        internal static bool Omitted { get; private set; }
        internal static bool Active { get; private set; }
        static double started;
        static long sequence;
        static IDisposable statusActivationSubscription;
        static string zone;
        static string level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            StopRecording();
            entries.Clear();
            sequence = 0;
            Omitted = false;
            Version++;
        }

        internal static void Begin()
        {
            statusActivationSubscription ??= CombatEvents.StatusActivated.Subscribe(OnStatusActivated);
            entries.Clear();
            Omitted = false;
            Active = true;
            zone = null;
            level = null;
            started = Time.realtimeSinceStartupAsDouble;
            Add(EncounterEvent.Run, "Run started.");
        }

        internal static void Spawn(LevelManager manager, IReadOnlyList<Enemy> enemies)
        {
            string nextZone = manager.GetCurrentZone().ZoneName;
            string nextLevel = manager.GetCurrentLevel().LevelName;
            if (zone != nextZone)
            {
                Add(EncounterEvent.Progress, $"Entered {EncounterLogEntry.Safe(nextZone)}.");
                zone = nextZone;
                level = null;
            }
            if (level != nextLevel)
            {
                Add(EncounterEvent.Progress, $"Reached {EncounterLogEntry.Safe(nextLevel)}.");
                level = nextLevel;
            }

            string title = manager.inBossWave ? "Boss encounter" : $"Wave {manager.curWaveInLevel + 1}";
            Append(new EncounterLogEntry
            {
                Kind = EncounterEvent.Spawn, Message = title,
                Roster = enemies.Select(enemy => new LogActor(enemy)).ToArray()
            });
            foreach (Enemy enemy in enemies)
                if (enemy.GetEnemyData().EnemyType == EnemyRank.Boss)
                    Add(EncounterEvent.Roster, "appeared.", enemy);
        }

        internal static void End(string outcome)
        {
            Add(EncounterEvent.Run, outcome);
            StopRecording();
        }

        static void StopRecording()
        {
            Active = false;
            statusActivationSubscription?.Dispose();
            statusActivationSubscription = null;
        }

        internal static void Add(EncounterEvent kind, string message, Actor actor = null, bool detail = false) =>
            Append(new EncounterLogEntry { Kind = kind, Message = message, Source = new LogActor(actor), Detail = detail });

        internal static void Cast(Actor actor, Ability ability, Actor target, bool interrupted = false) =>
            Append(new EncounterLogEntry
            {
                Kind = interrupted ? EncounterEvent.Interrupt : EncounterEvent.Cast,
                Source = new LogActor(actor), Target = new LogActor(target), Ability = new LogAbility(ability)
            });

        internal static void Damage(DamageObject damage, Ability ability, bool killed = false, StatusEffectInfo effect = null)
        {
            if (!Active) return;
            var entry = new EncounterLogEntry
            {
                Kind = killed ? EncounterEvent.Death : EncounterEvent.Damage,
                Detail = !killed,
                Source = effect?.LogSource ?? new LogActor(damage.Attacker), Target = new LogActor(damage.Target),
                Ability = effect?.LogAbility ?? new LogAbility(ability),
                NumberType = damage.DamageType, Outcome = damage.Outcome, Critical = damage.Crit,
                StatusTick = effect != null, Amount = damage.DamageAmount
            };
            if (entry.StatusTick && !killed)
            {
                double cutoff = Time.realtimeSinceStartupAsDouble - started - 1.1d;
                for (int i = entries.Count - 1; i >= 0 && entries[i].Elapsed >= cutoff; i--)
                {
                    EncounterLogEntry previous = entries[i];
                    if (previous.Kind != EncounterEvent.Damage || !previous.StatusTick ||
                        previous.Source.Id != entry.Source.Id || previous.Target.Id != entry.Target.Id ||
                        previous.NumberType != entry.NumberType || previous.Ability.Name != entry.Ability.Name)
                        continue;
                    previous.Amount += entry.Amount;
                    previous.Ticks++;
                    Version++;
                    return;
                }
            }
            Append(entry);
        }

        internal static void Dialogue(string speaker, string text) => Append(new EncounterLogEntry
        {
            Kind = EncounterEvent.Dialogue, Speaker = speaker, Message = text
        });

        internal static void Heal(HealInfo healing) => Append(new EncounterLogEntry
        {
            Kind = EncounterEvent.Heal, Detail = true, Source = new LogActor(healing.Healer),
            Target = new LogActor(healing.Target), Amount = healing.HealAmount
        });

        internal static void StatusBuildup(StatusEffectInfo effect, float progress, float added)
        {
            if (added > 0f)
                Add(EncounterEvent.Status, $"gained {effect.EffectType.ToString().ToLowerInvariant()} buildup ({Mathf.FloorToInt(progress * 100f)}%).",
                    effect.Target, detail: true);
        }

        static void OnStatusActivated(StatusEffectInfo effect) => Status(effect);

        internal static void Status(StatusEffectInfo effect, bool expired = false)
        {
            if (effect == null) return;
            string name = effect.EffectType switch
            {
                StatusEffectType.Poison => "Poisoned",
                StatusEffectType.Curse => "Cursed",
                StatusEffectType.Freeze => "Frozen",
                StatusEffectType.Bleed => "Wounded (Bleeding)",
                _ => null
            };
            if (name == null) return;
            string message = expired ? $"is no longer {name}."
                : effect.AppliedStacks <= 1 ? $"has become {name}."
                : $"is now {name} ({effect.AppliedStacks} stacks).";
            Add(EncounterEvent.Status, message, effect.Target, detail: expired);
        }

        static void Append(EncounterLogEntry entry)
        {
            if (!Active) return;
            entry.Elapsed = Time.realtimeSinceStartupAsDouble - started;
            entry.Sequence = ++sequence;
            if (entries.Count == Capacity)
            {
                entries.RemoveAt(0);
                Omitted = true;
            }
            entries.Add(entry);
            Version++;
        }
    }
}
