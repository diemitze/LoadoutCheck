using System;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;

namespace RaidReady
{
    [Flags]
    internal enum Tag
    {
        None = 0,
        HeavyBleed = 1,
        LightBleed = 2,
        Fracture = 4,
        Pain = 8,
        Heal = 16,
        Water = 32,
        Food = 64,
        Stim = 128,
        Surgery = 256,
        BigHeal = 512,
        Regen = 1024,
        Stamina = 2048,
        Carry = 4096,
        Focus = 8192,
    }

    // Read straight off the item template and the game's stimulator config, so modded
    // meds and stims get badges too.
    internal static class MedTags
    {
        private const string StimulatorBase = "5448f3a64bdc2d60728b456a";

        // Heal rate (HP per second) from which a stim counts as a big, fast heal.
        private const float BigHealRate = 3f;

        public static Tag Of(Item item)
        {
            var tag = Tag.None;

            if (item is Meds meds)
            {
                var fx = meds.HealthEffectsComponent;
                if (fx != null)
                {
                    if (fx.DamageEffects.ContainsKey(EDamageEffectType.HeavyBleeding)) tag |= Tag.HeavyBleed;
                    if (fx.DamageEffects.ContainsKey(EDamageEffectType.LightBleeding)) tag |= Tag.LightBleed;
                    if (fx.DamageEffects.ContainsKey(EDamageEffectType.Fracture)) tag |= Tag.Fracture;
                    if (fx.DamageEffects.ContainsKey(EDamageEffectType.DestroyedPart)) tag |= Tag.Surgery;
                    if (fx.DamageEffects.ContainsKey(EDamageEffectType.Pain)) tag |= Tag.Pain;
                }

                // Sanitar-type kits heal 1 HP a tick, not worth a health badge.
                var kit = meds.MedKitComponent;
                if (kit != null && kit.HpResourceRate >= 10f && kit.MaxHpResource > 0) tag |= Tag.Heal;

                if (meds.Template.ParentId?.ToString() == StimulatorBase)
                {
                    var stim = StimTags(fx?.StimulatorBuffs);
                    tag |= stim == Tag.None ? Tag.Stim : stim;
                }
            }
            else if (item is FoodDrink food)
            {
                var fx = food.HealthEffectsComponent;
                if (fx != null)
                {
                    if (fx.HealthEffects.ContainsKey(EHealthFactorType.Hydration)) tag |= Tag.Water;
                    if (fx.HealthEffects.ContainsKey(EHealthFactorType.Energy)) tag |= Tag.Food;
                }
            }
            return tag;
        }

        // What a stim is good for, from its buff list. Plain syringe when nothing stands out.
        private static Tag StimTags(string buffsName)
        {
            if (string.IsNullOrEmpty(buffsName)) return Tag.None;

            var buffs = Singleton<GlobalConfiguration>.Instance?.Health?.Effects?.Stimulator?.Buffs;
            if (buffs == null || !buffs.TryGetValue(buffsName, out var list) || list == null) return Tag.None;

            var tag = Tag.None;
            float healRate = 0f;
            bool poison = false;

            foreach (var b in list)
            {
                switch (b.BuffType)
                {
                    case EStimulatorBuffType.HealthRate:
                        if (b.Value > healRate) healRate = b.Value;
                        // Obdolbos-style: a huge negative rate means it hurts you
                        if (b.Value <= -50f) poison = true;
                        break;
                    case EStimulatorBuffType.MaxStamina:
                    case EStimulatorBuffType.StaminaRate:
                        if (b.Value > 0f) tag |= Tag.Stamina;
                        break;
                    case EStimulatorBuffType.WeightLimit:
                        if (b.Value > 0f) tag |= Tag.Carry;
                        break;
                    case EStimulatorBuffType.RemoveAllBloodLosses:
                        tag |= Tag.HeavyBleed | Tag.LightBleed;
                        break;
                    case EStimulatorBuffType.SkillRate:
                        if (b.Value <= 0f) break;
                        if (b.SkillName == "Endurance") tag |= Tag.Stamina;
                        else if (b.SkillName == "Attention" || b.SkillName == "Perception") tag |= Tag.Focus;
                        break;
                }
            }

            if (!poison && healRate > 0f)
                tag |= healRate >= BigHealRate ? Tag.BigHeal : Tag.Regen;

            return tag;
        }

        public static readonly Tag[] Order =
        {
            Tag.HeavyBleed, Tag.LightBleed, Tag.Fracture, Tag.Surgery, Tag.Pain, Tag.Heal,
            Tag.BigHeal, Tag.Regen, Tag.Stamina, Tag.Carry, Tag.Focus, Tag.Stim,
            Tag.Water, Tag.Food,
        };
    }
}
