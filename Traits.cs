using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using Obeliskial_Content;
using UnityEngine;
using static Grandchampy.CustomFunctions;
using static Grandchampy.Plugin;
using static Grandchampy.DescriptionFunctions;
using static Grandchampy.CharacterFunctions;
using System.Text;
using TMPro;
using Obeliskial_Essentials;
using System.Data.Common;

namespace Grandchampy
{
    [HarmonyPatch]
    internal class Traits
    {
        // list of your trait IDs

        public static string[] simpleTraitList = ["trait0", "trait1a", "trait1b", "trait2a", "trait2b", "trait3a", "trait3b", "trait4a", "trait4b"];

        public static string[] myTraitList = simpleTraitList.Select(trait => subclassname.ToLower() + trait).ToArray(); // Needs testing

        public static string trait0 = myTraitList[0];
        // static string trait1b = myTraitList[1];
        public static string trait2a = myTraitList[3];
        public static string trait2b = myTraitList[4];
        public static string trait4a = myTraitList[7];
        public static string trait4b = myTraitList[8];

        // public static int infiniteProctection = 0;
        // public static int bleedInfiniteProtection = 0;
        public static bool isDamagePreviewActive = false;

        public static bool isCalculateDamageActive = false;
        public static int infiniteProctection = 0;

        public static string debugBase = "Binbin - Testing " + heroName + " ";


        public static void DoCustomTrait(string _trait, ref Trait __instance)
        {
            // get info you may need
            Enums.EventActivation _theEvent = Traverse.Create(__instance).Field("theEvent").GetValue<Enums.EventActivation>();
            Character _character = Traverse.Create(__instance).Field("character").GetValue<Character>();
            Character _target = Traverse.Create(__instance).Field("target").GetValue<Character>();
            int _auxInt = Traverse.Create(__instance).Field("auxInt").GetValue<int>();
            string _auxString = Traverse.Create(__instance).Field("auxString").GetValue<string>();
            CardData _castedCard = Traverse.Create(__instance).Field("castedCard").GetValue<CardData>();
            Traverse.Create(__instance).Field("character").SetValue(_character);
            Traverse.Create(__instance).Field("target").SetValue(_target);
            Traverse.Create(__instance).Field("theEvent").SetValue(_theEvent);
            Traverse.Create(__instance).Field("auxInt").SetValue(_auxInt);
            Traverse.Create(__instance).Field("auxString").SetValue(_auxString);
            Traverse.Create(__instance).Field("castedCard").SetValue(_castedCard);
            TraitData traitData = Globals.Instance.GetTraitData(_trait);
            List<CardData> cardDataList = [];
            List<string> heroHand = MatchManager.Instance.GetHeroHand(_character.HeroIndex);
            Hero[] teamHero = MatchManager.Instance.GetTeamHero();
            NPC[] teamNpc = MatchManager.Instance.GetTeamNPC();

            if (!IsLivingHero(_character))
            {
                return;
            }
            string traitName = traitData.TraitName;
            string traitId = _trait;


            if (_trait == trait0)
            {
                // trait0: Thorns on you deal Cold Damage. 
                LogDebug($"Handling Trait {traitId}: {traitName}");
            }


            else if (_trait == trait2a)
            {
                // trait2a: When you play a Defense that costs energy Refund 1. Can be activated an additional time each turn for every 20 Chill on you. (Once per turn)
                int bonusActivations = _character.EffectCharges("chill") / 20;
                if (CanIncrementTraitActivations(_trait, bonusActivations: bonusActivations) && _castedCard.HasCardType(Enums.CardType.Defense) && MatchManager.Instance.energyJustWastedByHero > 0)
                {
                    IncrementTraitActivations(_trait);
                    GainEnergy(_character, 1);
                    ApplyAuraCurseToAll("wet", 1, AppliesTo.Monsters, sourceCharacter: _character, useCharacterMods: true);
                    IncrementTraitActivations(_trait);
                }

            }



            else if (_trait == trait2b)
            {
                // trait2b: When you apply Chill, gain 1 Thorns 
                LogDebug($"Handling Trait {traitId}: {traitName}");
                if (_auxString == "chill" && _auxInt > 0)
                {
                    _target.SetAuraTrait(_character, "thorns", 1);
                    DisplayTraitScroll(_character, traitData);
                }

            }

            else if (_trait == trait4a)
            {
                // trait 4a; On hit, apply 2 Wet. Wet increases Blunt and Cold damage by 1 per charge.
                if (IsLivingNPC(_target))
                {
                    LogDebug($"Handling Trait {traitId}: {traitName}");
                    _target.SetAuraTrait(_character, "wet", 2);
                }

            }

            else if (_trait == trait4b)
            {
                // trait 4b: At the start of your turn, apply Block equal to your Chill to all heroes.
                LogDebug($"Handling Trait {traitId}: {traitName}");
                int chillAmount = _character.EffectCharges("chill");
                if (chillAmount > 0)
                {
                    ApplyAuraCurseToAll("block", chillAmount, AppliesTo.Heroes, sourceCharacter: _character, useCharacterMods: true);
                }
            }

        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Trait), "DoTrait")]
        public static bool DoTrait(Enums.EventActivation _theEvent, string _trait, Character _character, Character _target, int _auxInt, string _auxString, CardData _castedCard, ref Trait __instance)
        {
            if ((UnityEngine.Object)MatchManager.Instance == (UnityEngine.Object)null)
                return false;
            Traverse.Create(__instance).Field("character").SetValue(_character);
            Traverse.Create(__instance).Field("target").SetValue(_target);
            Traverse.Create(__instance).Field("theEvent").SetValue(_theEvent);
            Traverse.Create(__instance).Field("auxInt").SetValue(_auxInt);
            Traverse.Create(__instance).Field("auxString").SetValue(_auxString);
            Traverse.Create(__instance).Field("castedCard").SetValue(_castedCard);
            if (Content.medsCustomTraitsSource.Contains(_trait) && myTraitList.Contains(_trait))
            {
                DoCustomTrait(_trait, ref __instance);
                return false;
            }
            return true;
        }



        [HarmonyPostfix]
        [HarmonyPatch(typeof(AtOManager), "GlobalAuraCurseModificationByTraitsAndItems")]
        // [HarmonyPriority(Priority.Last)]
        public static void GlobalAuraCurseModificationByTraitsAndItemsPostfix(ref AtOManager __instance, ref AuraCurseData __result, string _type, string _acId, Character _characterCaster, Character _characterTarget)
        {
            // LogInfo($"GACM {subclassName}");

            Character characterOfInterest = _type == "set" ? _characterTarget : _characterCaster;
            string traitOfInterest;
            switch (_acId)
            {
                // trait0: Thorns on you deal Cold Damage rather than Piercing Damage.

                // trait2a:

                // trait2b:

                // trait 4a;Wet on enemies increases Blunt and Cold damage by 1 per charge.

                // trait 4b:

                case "wet ":
                    traitOfInterest = trait4a;
                    if (IfCharacterHas(characterOfInterest, CharacterHas.Trait, traitOfInterest, AppliesTo.Monsters))
                    {
                        __result.IncreasedDamageReceivedType = Enums.DamageType.Blunt;
                        __result.IncreasedDirectDamageReceivedPerStack = 1f;
                        __result.IncreasedDamageReceivedType2 = Enums.DamageType.Cold;
                        __result.IncreasedDirectDamageReceivedPerStack2 = 1f;
                    }
                    break;
                case "thorns":
                    traitOfInterest = trait0;
                    if (IfCharacterHas(characterOfInterest, CharacterHas.Trait, traitOfInterest, AppliesTo.ThisHero))
                    {
                        __result.DamageReflectedType = Enums.DamageType.Cold;
                    }
                    break;
            }
        }

        // [HarmonyPrefix]
        // [HarmonyPatch(typeof(Character), "HealAuraCurse")]
        // public static void HealAuraCursePrefix(ref Character __instance, AuraCurseData AC, ref int __state)
        // {
        //     LogInfo($"HealAuraCursePrefix {subclassName}");
        //     string traitOfInterest = trait4b;
        //     if (IsLivingHero(__instance) && __instance.HaveTrait(traitOfInterest) && AC == GetAuraCurseData("stealth"))
        //     {
        //         __state = Mathf.FloorToInt(__instance.GetAuraCharges("stealth") * 0.25f);
        //         // __instance.SetAuraTrait(null, "stealth", 1);

        //     }

        // }

        // [HarmonyPostfix]
        // [HarmonyPatch(typeof(Character), "HealAuraCurse")]
        // public static void HealAuraCursePostfix(ref Character __instance, AuraCurseData AC, int __state)
        // {
        //     LogInfo($"HealAuraCursePrefix {subclassName}");
        //     string traitOfInterest = trait4b;
        //     if (IsLivingHero(__instance) && __instance.HaveTrait(traitOfInterest) && AC == GetAuraCurseData("stealth") && __state > 0)
        //     {
        //         // __state = __instance.GetAuraCharges("stealth");
        //         __instance.SetAuraTrait(null, "stealth", __state);
        //     }

        // }




        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterItem), nameof(CharacterItem.CalculateDamagePrePostForThisCharacter))]
        public static void CalculateDamagePrePostForThisCharacterPrefix()
        {
            isDamagePreviewActive = true;
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(CharacterItem), nameof(CharacterItem.CalculateDamagePrePostForThisCharacter))]
        public static void CalculateDamagePrePostForThisCharacterPostfix()
        {
            isDamagePreviewActive = false;
        }


        [HarmonyPrefix]
        [HarmonyPatch(typeof(MatchManager), nameof(MatchManager.SetDamagePreview))]
        public static void SetDamagePreviewPrefix()
        {
            isDamagePreviewActive = true;
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MatchManager), nameof(MatchManager.SetDamagePreview))]
        public static void SetDamagePreviewPostfix()
        {
            isDamagePreviewActive = false;
        }

        // [HarmonyPostfix]
        // [HarmonyPatch(typeof(Character), nameof(Character.SetEvent))]
        // public static void SetEventPostfix(
        //     Enums.EventActivation theEvent,
        //     Character target = null,
        //     int auxInt = 0,
        //     string auxString = "")
        // {
        //     if (theEvent == Enums.EventActivation.BeginTurnCardsDealt && AtOManager.Instance.TeamHaveTrait(trait2b))
        //     {
        //         string cardToPlay = "tacticianexpectedprophecy";
        //         PlayCardForFree(cardToPlay);
        //     }

        // }

        // [HarmonyPostfix]
        // [HarmonyPatch(typeof(Character), nameof(Character.GetTraitAuraCurseModifiers))]
        // public static void GetTraitAuraCurseModifiersPostfix(ref Character __instance, ref Dictionary<string, int> __result)
        // {
        //     // trait2a:
        //     // Block charges applied +1 for every 3 Dark on you.
        //     // trait4b Shield of Nazarick increases Block charges for every 2 Dark on you.

        //     string traitOfInterest = trait2a;
        //     if (IsLivingHero(__instance) && __instance.HaveTrait(traitOfInterest))
        //     {
        //         LogDebug($"Handling Trait {traitOfInterest}");
        //         int nDark = __instance.EffectCharges("dark");
        //         int bonusBlockCharges = nDark / (__instance.HaveTrait(trait4b) ? 2 : 3);

        //         if (bonusBlockCharges != 0) { __result["block"] = bonusBlockCharges; }
        //     }

        // }





    }
}

