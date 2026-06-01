using RoR2;
using RoR2.Projectile;
using UnityEngine;
using UnityEngine.Networking;

namespace BanditClassicReloaded.Tweaks
{
    internal class ModifyThermite
    {
        public ModifyThermite(SkillLocator skillLocator)
        {
            skillLocator.special.skillNameToken = "Thermite Bomb";
            skillLocator.special.skillDescriptionToken = "Toss a thermite grenade that deals <style=cIsDamage>160% damage per second</style> for 10 seconds.";

            GameObject thermitePrefab = Resources.Load<GameObject>("Prefabs/Projectiles/Thermite");

            //Replace jank vanilla method with consistent blastattacks
            Object.Destroy(thermitePrefab.GetComponent<ProjectileOverlapAttack>());
            Object.Destroy(thermitePrefab.GetComponent<ProjectileImpactExplosion>());
            thermitePrefab.AddComponent<ThermiteDamageComponent>();

            thermitePrefab.GetComponent<SphereCollider>().radius = 0.5f;

            var ps = thermitePrefab.GetComponent<ProjectileSimple>();
            ps.lifetime = 10f;

            On.EntityStates.Commando.CommandoWeapon.FireThermite.OnEnter += FireThermite_OnEnter;
        }

        private void FireThermite_OnEnter(On.EntityStates.Commando.CommandoWeapon.FireThermite.orig_OnEnter orig, EntityStates.BaseState self)
        {
            EntityStates.Commando.CommandoWeapon.FireThermite.damageCoefficient = 1.6f;
            orig(self);
            self.PlayAnimation("Gesture, Additive", "FireRevolver");
            self.PlayAnimation("Gesture, Override", "FireRevolver");
            var hide = self.GetComponent<HidePistolMesh>();
            if (hide)
            {
                hide.HidePistolAfterDelay(0f);
            }

            if (self.isAuthority)
            {
                if (self.characterMotor && !self.characterMotor.isGrounded && self.characterMotor.velocity.y < 6f)
                {
                    self.characterMotor.velocity = new Vector3(self.characterMotor.velocity.x, 6f, self.characterMotor.velocity.z);   //Bandit2 FireShiv Shorthop Velocity = 6
                }
            }

            Util.PlaySound("Play_engi_M2_throw", self.gameObject);
        }
    }
}

namespace BanditClassicReloaded
{
    [RequireComponent(typeof(ProjectileDamage), typeof(ProjectileController))]
    public class ThermiteDamageComponent : MonoBehaviour
    {
        public float blastRadius = 3f;
        public float ticksPerSecond = 2f;
        public GameObject blastEffectPrefab = Resources.Load<GameObject>("Prefabs/Effects/ImpactEffects/ExplosionVFX");

        private bool stuckOnce;
        private float timer;

        private ProjectileDamage projectileDamage;
        private ProjectileController projectileController;
        private ProjectileStickOnImpact psi;

        private void OnEnable()
        {
            if (!projectileDamage) projectileDamage = GetComponent<ProjectileDamage>();
            if (!projectileController) projectileController = GetComponent<ProjectileController>();

            psi = GetComponent<ProjectileStickOnImpact>();
            if (psi)
            {
                stuckOnce = psi.stuck;
            }
            else
            {
                stuckOnce = true;
            }
        }

        private void FixedUpdate()
        {
            if (!NetworkServer.active) return;

            if (!stuckOnce && psi.stuck) stuckOnce = true;

            timer += Time.fixedDeltaTime;
            if (timer >= 1f / ticksPerSecond)
            {
                timer = 0f;
                DoBlastAttackServer();
            }
        }

        public void DoBlastAttackServer()
        {
            if (!stuckOnce) return;
            new BlastAttack()
            {
                attacker = projectileController.owner,
                canHurtAttacker = false,
                baseDamage = projectileDamage.damage / ticksPerSecond,
                baseForce = 0f,
                bonusForce = Vector3.zero,
                crit = projectileDamage.crit,
                damageType = DamageType.Generic,
                position = transform.position,
                falloffModel = BlastAttack.FalloffModel.None,
                inflictor = gameObject,
                procChainMask = default,
                procCoefficient = 1f,
                radius = blastRadius,
                damageColorIndex = DamageColorIndex.Default,
                teamIndex = projectileController.teamFilter ? projectileController.teamFilter.teamIndex : TeamIndex.None,
            }.Fire();

            if (blastEffectPrefab)
            {
                EffectManager.instance.SpawnEffect(blastEffectPrefab, new EffectData()
                {
                    origin = transform.position,
                    scale = blastRadius
                }, true);
            }
        }
    }
}
