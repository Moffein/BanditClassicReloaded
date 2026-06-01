using RoR2;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BanditClassicReloaded.Tweaks
{
    internal class ModifyLightsOut
    {
        public ModifyLightsOut(SkillLocator skillLocator)
        {
            On.RoR2.HealthComponent.TakeDamage += LightsOutGracePeriod;
            On.EntityStates.Commando.CommandoWeapon.PrepLightsOut.OnEnter += PrepLightsOut_OnEnter;
            On.EntityStates.Commando.CommandoWeapon.FireLightsOut.OnEnter += FireLightsOut_OnEnter;
            On.EntityStates.Commando.CommandoWeapon.PrepLightsOut.OnExit += FixAnimLock;
            On.EntityStates.Commando.CommandoWeapon.PrepLightsOut.FixedUpdate += PrepLightsOut_FixedUpdate;

            skillLocator.secondary.skillNameToken = "Lights Out";
            skillLocator.secondary.skillDescriptionToken = "Fire a revolver shot for <style=cIsDamage>600% damage</style>. Kills <style=cIsUtility>reset all your cooldowns</style>.";
        }

        private void PrepLightsOut_OnEnter(On.EntityStates.Commando.CommandoWeapon.PrepLightsOut.orig_OnEnter orig, EntityStates.BaseState self)
        {
            orig(self);
            var hide = self.GetComponent<HidePistolMesh>();
            if (hide)
            {
                hide.CancelHide();
            }
        }

        private void FireLightsOut_OnEnter(On.EntityStates.Commando.CommandoWeapon.FireLightsOut.orig_OnEnter orig, EntityStates.BaseState self)
        {
            orig(self);
            var hide = self.GetComponent<HidePistolMesh>();
            if (hide)
            {
                hide.HidePistolAfterDelay(1.7f);
            }
        }

        private void PrepLightsOut_FixedUpdate(On.EntityStates.Commando.CommandoWeapon.PrepLightsOut.orig_FixedUpdate orig, EntityStates.BaseState self)
        {
            self.fixedAge += Time.fixedDeltaTime;
            float duration = EntityStates.Commando.CommandoWeapon.PrepLightsOut.baseDuration / self.attackSpeedStat;
            if (self.isAuthority && self.fixedAge >= EntityStates.Commando.CommandoWeapon.PrepLightsOut.baseDuration / self.attackSpeedStat)
            {
                bool inputReleased = self.inputBank ? !self.inputBank.skill2.down : true;
                if (inputReleased)
                {
                    self.outer.SetNextState(new EntityStates.Commando.CommandoWeapon.FireLightsOut());
                    return;
                }
            }


            if (self.characterBody)
            {
                self.characterBody.SetAimTimer(0.1f);
            }
        }

        private void FixAnimLock(On.EntityStates.Commando.CommandoWeapon.PrepLightsOut.orig_OnExit orig, EntityStates.BaseState self)
        {
            self.PlayAnimation("Gesture, Additive", "Empty 0");
            self.PlayAnimation("Gesture, Override", "Empty 0");
            orig(self);
        }

        private void LightsOutGracePeriod(On.RoR2.HealthComponent.orig_TakeDamage orig, HealthComponent self, DamageInfo damageInfo)
        {
            if ((damageInfo.damageType & DamageType.ResetCooldownsOnKill) != 0 && damageInfo.attacker)
            {
                CharacterBody attackerBody = damageInfo.attacker.GetComponent<CharacterBody>();
                if (attackerBody)
                {
                    LightsOutTracker lot = self.GetComponent<LightsOutTracker>();
                    if (!lot)
                    {
                        lot = self.gameObject.AddComponent<LightsOutTracker>();
                        lot.healthComponent = self;
                    }

                    lot.AddAttacker(attackerBody);
                }
            }
            orig(self, damageInfo);
        }
    }
}

namespace BanditClassicReloaded
{
    public class HidePistolMesh : MonoBehaviour
    {
        private GameObject pistolChild;
        private GameObject pistolHipChild;

        private float timer;

        private void OnEnable()
        {
            ModelLocator ml = GetComponent<ModelLocator>();
            if (ml && ml.modelTransform)
            {
                ChildLocator cl = ml.modelTransform.gameObject.GetComponent<ChildLocator>();
                if (cl)
                {
                    var pistolTransform = cl.FindChild("PistolMeshHand");
                    if (pistolTransform)
                    {
                        pistolChild = pistolTransform.gameObject;
                    }

                    var pistolHipTransform = cl.FindChild("PistolMeshHip");
                    if (pistolHipTransform)
                    {
                        pistolHipChild = pistolHipTransform.gameObject;
                    }
                }
            }
        }

        private  void FixedUpdate()
        {
            if (timer >= 0f)
            {
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                {
                    HidePistolInternal();
                }
            }
        }

        public void CancelHide()
        {
            timer = 0f;
        }

        public void HidePistolAfterDelay(float delay)
        {
            timer = delay;

            if (timer <= 0f)
            {
                HidePistolInternal();
            }
        }

        private void HidePistolInternal()
        {
            if (pistolChild)
            {
                pistolChild.SetActive(false);
            }

            if (pistolHipChild)
            {
                pistolHipChild.SetActive(true);
            }
        }
    }

    public class LightsOutTracker : MonoBehaviour
    {
        private List<AttackerInfo> attackerInfos = new List<AttackerInfo>();
        public HealthComponent healthComponent;

        public class AttackerInfo
        {
            public CharacterBody attackerBody;
            public float timer;
        }

        public void AddAttacker(CharacterBody attackerBody)
        {
            if (!attackerBody) return;
            float timer = Util.HasEffectiveAuthority(attackerBody.gameObject) ? 0.2f : 0.5f;
            foreach (var attacker in attackerInfos)
            {
                if (attacker.attackerBody == attackerBody)
                {
                    attacker.timer = timer;
                    return;
                }
            }

            attackerInfos.Add(new AttackerInfo()
            {
                attackerBody = attackerBody,
                timer = timer
            });
        }

        public void TriggerResets()
        {
            if (attackerInfos.Count <= 0) return;
            foreach (var attacker in attackerInfos)
            {
                if (attacker.attackerBody && attacker.attackerBody.skillLocator)
                {
                    attacker.attackerBody.skillLocator.ResetSkills();
                }
            }
            attackerInfos.Clear();
        }

        private void OnDestroy()
        {
            TriggerResets();
        }

        private void FixedUpdate()
        {
            bool shouldRemove = false;
            for (int i = 0; i < attackerInfos.Count; i++)
            {
                attackerInfos[i].timer -= Time.fixedDeltaTime;
                if (attackerInfos[i].timer <= 0f)
                {
                    shouldRemove = true;
                }
            }

            if (shouldRemove)
            {
                for (int i = attackerInfos.Count - 1; i >= 0; i--)
                {
                    var attacker = attackerInfos[i];
                    if (attacker.timer <= 0f) attackerInfos.Remove(attacker);
                }
            }

            if (!healthComponent || !healthComponent.alive)
            {
                TriggerResets();
                Destroy(this);
            }
        }
    }
}