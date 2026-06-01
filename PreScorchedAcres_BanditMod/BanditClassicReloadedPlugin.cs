using BepInEx;
using RoR2;
using UnityEngine;
using R2API;
using System.Security.Permissions;
using System.Security;
using System;
using MonoMod.Cil;
using BanditClassicReloaded.Tweaks;
using static Facepunch.Steamworks.Inventory.Item;
using static ProBuilder.Core.pb_UV;
using static ProBuilder.MeshOperations.pb_MeshImporter;
using static UnityEngine.GUI;
using System.Collections;

[module: UnverifiableCode]
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
namespace BanditClassicReloaded
{
    [BepInDependency("com.bepis.r2api")]
    [BepInPlugin("com.Moffein.BanditClassicReloaded", "BanditClassicReloaded", "1.0.3")]
    public class BanditClassicReloadedPlugin : BaseUnityPlugin
    {
        private void Awake()
        {
            GameObject bodyPrefab = Resources.Load<GameObject>("Prefabs/CharacterBodies/BanditBody");

            //Fix glacial freeze
            var ssoh = bodyPrefab.GetComponent<SetStateOnHurt>();
            if (ssoh && ssoh.idleStateMachine != null && ssoh.idleStateMachine.Length > 0)
            {
                ssoh.idleStateMachine[0] = ssoh.idleStateMachine[1];
            }

            bodyPrefab.GetComponent<ModelLocator>().modelTransform.gameObject.AddComponent<MenuSound>();
            bodyPrefab.AddComponent<HidePistolMesh>();
            SkillLocator skillLocator = bodyPrefab.GetComponent<SkillLocator>();
            new ModifyPrimary(skillLocator);
            new ModifyLightsOut(skillLocator);
            new ModifyCloak(skillLocator);
            new ModifyThermite(skillLocator);

            SurvivorAPI.SurvivorCatalogReady += SurvivorAPI_SurvivorCatalogReady;
            On.RoR2.CameraRigController.OnEnable += DisableLobbyFade;
        }
        public static void DisableLobbyFade(On.RoR2.CameraRigController.orig_OnEnable orig, CameraRigController self)
        {
            SceneDef sd = RoR2.SceneCatalog.GetSceneDefForCurrentScene();
            if (sd && sd.sceneName.Equals("lobby"))
            {
                self.fadeStartDistance = -1f;
                self.fadeEndDistance = -1f;
            }
            orig(self);
        }

        private void SurvivorAPI_SurvivorCatalogReady(object sender, EventArgs e)
        {
            GameObject bodyPrefab = Resources.Load<GameObject>("Prefabs/CharacterBodies/BanditBody");
            SurvivorDef sd = new SurvivorDef
            {
                bodyPrefab = bodyPrefab,
                descriptionToken = "The Bandit is a high-skill combo character that can dish out devastating revolver shots while weaving in and out of stealth. <style=cSub>\r\n\r\n< ! > Your gun can be reloaded while in stealth \u2013 if you can\u2019t afford the downtime, do it while hidden!\r\n\r\n < ! > A successful reset on Lights Out can easily be the difference between life and death.\r\n\r\n < ! > Smokebomb can be used to escape sticky situations.\r\n\r\n < ! > Thermite Bomb deals a high amount of damage \u2013 getting resets on Lights Out against weak enemies can allow you to stack multiple Thermite Bombs on a boss.\r\n </style>\r\n",

                displayPrefab = bodyPrefab.GetComponent<ModelLocator>().modelTransform.gameObject,
                primaryColor = new Color(0.8039216f, 0.48235294f, 0.84313726f),
                unlockableName = "",
                survivorIndex = SurvivorIndex.Count
            };
            SurvivorAPI.SurvivorDefinitions.Insert(SurvivorAPI.SurvivorDefinitions.Count, sd);
        }
    }

    public class MenuSound : MonoBehaviour
    {
        public GameObject effectPrefab = Resources.Load<GameObject>("Prefabs/Effects/SmokescreenEffect");
        private void OnEnable()
        {
            SceneDef sd = SceneCatalog.GetSceneDefForCurrentScene();
            if (sd && sd.sceneName == "lobby")
            {
                if (EffectManager.instance)
                {
                    EffectManager.instance.SpawnEffect(effectPrefab, new EffectData()
                    {
                        origin = transform.position,
                        rotation = transform.rotation
                    }, false);
                }
                Util.PlaySound("Play_bandit_shift_end", gameObject);
            }

            Destroy(this);
        }
    }
}
