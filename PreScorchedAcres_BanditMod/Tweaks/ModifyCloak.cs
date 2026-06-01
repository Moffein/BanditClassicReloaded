using RoR2;
using UnityEngine;

namespace BanditClassicReloaded.Tweaks
{
    internal class ModifyCloak
    {
        public ModifyCloak(SkillLocator skillLocator)
        {
            On.EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.OnEnter += CastSmokescreenNoDelay_OnEnter;
            On.EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.OnExit += CastSmokescreenNoDelay_OnExit;
            On.EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.CastSmoke += CastSmokescreenNoDelay_CastSmoke;

            skillLocator.utility.skillNameToken = "Smoke Bomb";
            skillLocator.utility.skillDescriptionToken = "<style=cIsUtility>Turn invisible</style>. After 3 seconds or after using another ability, surprise and <style=cIsDamage>stun enemies for 200% damage</style>.";
            skillLocator.utility.noSprint = false;
            skillLocator.utility.canceledFromSprinting = false;
        }

        private void CastSmokescreenNoDelay_CastSmoke(On.EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.orig_CastSmoke orig, EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay self)
        {
            orig(self);
            if (self.isAuthority)
            {
                if (self.characterMotor && !self.characterMotor.isGrounded && self.characterMotor.velocity.y < 17f)
                {
                    self.characterMotor.velocity = new Vector3(self.characterMotor.velocity.x, 17f, self.characterMotor.velocity.z);
                }
            }
        }

        private void CastSmokescreenNoDelay_OnExit(On.EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.orig_OnExit orig, EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay self)
        {
            Util.PlaySound("Play_bandit_shift_end", self.gameObject);
            orig(self);
        }

        private void CastSmokescreenNoDelay_OnEnter(On.EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.orig_OnEnter orig, EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay self)
        {
            //Prevent state from playing these due to infinite sound bug
            EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.startCloakSoundString = "";
            EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.stopCloakSoundString = "";

            EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.damageCoefficient = 2f; //2.2f vanilla
            EntityStates.Commando.CommandoWeapon.CastSmokescreenNoDelay.radius = 12f;

            orig(self);
            Util.PlaySound("Play_bandit_shift_land", self.gameObject);

            if (self.isAuthority)
            {
                if (self.inputBank && self.inputBank.moveVector != Vector3.zero)
                {
                    if (self.characterBody)
                    {
                        self.characterBody.isSprinting = true;
                    }
                }
            }
        }
    }
}
