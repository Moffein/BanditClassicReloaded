using MonoMod.Cil;
using RoR2;
using System;
using UnityEngine;

namespace BanditClassicReloaded.Tweaks
{
    internal class ModifyPrimary
    {
        public ModifyPrimary(SkillLocator skillLocator)
        {
            GenericSkill skill = skillLocator.primary;
            skill.skillNameToken = "Blast";

            skill.skillDescriptionToken = "Fire a slug for <style=cIsDamage>200% damage</style>. Can hold up to 8 bullets.";
            skill.baseRechargeInterval = 1.4f;

            On.EntityStates.Commando.CommandoWeapon.FireShotgun.OnEnter += FireShotgun_OnEnter1;
            IL.EntityStates.Commando.CommandoWeapon.FireShotgun.OnEnter += PrimaryILTweaks;
            On.RoR2.GenericSkill.RecalculateFinalRechargeInterval += PrimaryReloadAttackSpeed;
            On.RoR2.CharacterBody.RecalculateStats += CharacterBody_RecalculateStats;
        }

        private void CharacterBody_RecalculateStats(On.RoR2.CharacterBody.orig_RecalculateStats orig, CharacterBody self)
        {
            orig(self);
            if (self.skillLocator && self.skillLocator.primary && self.skillLocator.primary.skillNameToken == "Blast")
            {
                self.skillLocator.primary.RecalculateFinalRechargeInterval();
            }
        }

        private void PrimaryReloadAttackSpeed(On.RoR2.GenericSkill.orig_RecalculateFinalRechargeInterval orig, GenericSkill self)
        {
            orig(self);

            //Pre-SkillDef/SkillIndex name matching, woohoo!
            //Pre LanguageAPI tokens, woohoo!
            if (self.characterBody && self.skillNameToken == "Blast" && self.characterBody.attackSpeed > 0f)
            {
                self.finalRechargeInterval = self.finalRechargeInterval / self.characterBody.attackSpeed;
            }
        }

        //We don't modify EntityStateConfigurations in this household.
        private void FireShotgun_OnEnter1(On.EntityStates.Commando.CommandoWeapon.FireShotgun.orig_OnEnter orig, EntityStates.BaseState self)
        {
            EntityStates.Commando.CommandoWeapon.FireShotgun.baseMaxDuration = 0.2f; //Balance around max autofire from Returns
            EntityStates.Commando.CommandoWeapon.FireShotgun.damageCoefficient = 2f;
            EntityStates.Commando.CommandoWeapon.FireShotgun.force = 400f;
            EntityStates.Commando.CommandoWeapon.FireShotgun.spreadBloomValue = 0.25f;
            orig(self);
        }

        //Fudge the animation to look normal, and increase shot radius.
        private void PrimaryILTweaks(MonoMod.Cil.ILContext il)
        {
            ILCursor c = new ILCursor(il);
            bool error = true;
            if (c.TryGotoNext(MoveType.After, x => x.MatchLdcR4(1.1f)))
            {
                c.EmitDelegate<Func<float, float>>(durationMult => durationMult * 3.5f); //0.7s orig over 0.2s new base

                if (c.TryGotoNext(MoveType.After, x => x.MatchLdcR4(1.1f)))
                {
                    c.EmitDelegate<Func<float, float>>(durationMult => durationMult * 3.5f); //0.7s orig over 0.2s new base

                    if (c.TryGotoNext(x => x.MatchCallvirt<BulletAttack>("Fire")))
                    {
                        c.EmitDelegate<Func<BulletAttack, BulletAttack>>(ba =>
                        {
                            ba.radius = 0.5f;
                            return ba;
                        });
                        error = false;
                    }
                }
            }

            if (error)
            {
                Debug.LogError("BanditClassicReloaded: Blast FixAnimDurationForAutofire IL Hook failed.");
            }
        }
    }
}
