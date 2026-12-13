using MelonLoader;
using Il2CppSLZ.Interaction;
using Harmony;
using UnityEngine;
using Il2CppSLZ.Marrow;
using System.Runtime;
using System.Runtime.CompilerServices;
using Il2CppSLZ.Marrow.Interaction;
using MenuHelper;
using BoneLib;
using BoneLib.BoneMenu;


[assembly: MelonInfo(typeof(InteractableSettings.InteractableSettingsMod), "Interactable Settings", "1.1.0", "triangle", "https://thunderstore.io/c/bonelab/p/triangle/InteractableSettings")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace InteractableSettings
{
    public class InteractableSettingsMod : MelonMod
    {
        public static int PlayerHandLayerMask { get; set; }
        public static int FarHoverHandLayerMask { get; set; }
        public const int PullAnythingMask = 2146959103; // Exlcudes Player and Plug layers (8 and 19 respectively). Plug being allowed causes the Player layer to be force-grabbable for some reason
        public const float DefaultMaxForce = 250; // Set on all Force Pull Grips by default by SLZ

        // Preferences variables
        public enum ForcePullMode
        {
            OFF,
            ON,
            ANYTHING,
            PER_ENTITY,
        }
        public static FloatElement FPGMaxForce;
        public static MelonPreferences_Category InteractableSettings_Category;
        public static MelonPreferences_Entry<bool> InteractableIcon_HandHover_Enabled;
        public static MelonPreferences_Entry<bool> InteractableIcon_FarHandHover_Enabled;
        public static MelonPreferences_Entry<ForcePullMode> ForcePullGrip_ForcePullMode;
        public static MelonPreferences_Entry<bool> ForcePullGrip_Magazines_Enabled;
        public static MelonPreferences_Entry<bool> ForcePullGrip_Collision_Enabled;
        public static MelonPreferences_Entry<bool> ForcePullGrip_ForcePullThroughObjects_Enabled;
        public static MelonPreferences_Entry<float> ForcePullGrip_MaxForce;
        public static MelonPreferences_Entry<bool> ForcePullGrip_AprilFooled;


        public override void OnInitializeMelon()
        {
            // Init MelonLoader preferences

            InteractableSettings_Category = MelonPreferences.CreateCategory("Interactable Settings");
            ForcePullGrip_AprilFooled = InteractableSettings_Category.CreateEntry("April Fools", false);

            // Init BoneMenu elements
            Page BoneMenu_MainPage = Page.Root.CreatePage("Interactable Settings", Color.green);
            {
                Page BoneMenu_InteractableIconPage = BoneMenu_MainPage.CreatePage("Interactable Icon", Color.white);
                {
                    BoneMenu_InteractableIconPage.CreateBoolPref("Near Hand Icons", Color.white, ref InteractableIcon_HandHover_Enabled, prefDefaultValue: true);
                    BoneMenu_InteractableIconPage.CreateBoolPref("Force Pull Icons", Color.white, ref InteractableIcon_FarHandHover_Enabled, prefDefaultValue: true);
                }
                Page BoneMenu_ForcePullGripPage = BoneMenu_MainPage.CreatePage("Force Pull Grip", Color.cyan);
                {
                    BoneMenu_ForcePullGripPage.CreateEnumPref("Force Pull", Color.cyan, ref ForcePullGrip_ForcePullMode, OnChangeForcePullMode, prefDefaultValue: ForcePullMode.ON);
                    BoneMenu_ForcePullGripPage.CreateBoolPref("Force Pull Magazines", Color.cyan, ref ForcePullGrip_Magazines_Enabled, prefDefaultValue: true, tooltip: "This setting is overridden when Force Pull mode is set to OFF or ANYTHING");
                    BoneMenu_ForcePullGripPage.CreateBoolPref("Force Pull Collision", Color.cyan, ref ForcePullGrip_Collision_Enabled, prefDefaultValue: true);
                    BoneMenu_ForcePullGripPage.CreateBoolPref("Force Pull Through Objects", Color.cyan, ref ForcePullGrip_ForcePullThroughObjects_Enabled, OnEnableForcePullThroughObjects, prefDefaultValue: false);
                    FPGMaxForce = BoneMenu_ForcePullGripPage.CreateFloatPref("Force Pull Max Force", Color.cyan, ref ForcePullGrip_MaxForce, 50f, -500000f, 500000f, prefDefaultValue: 250f);
                    BoneMenu_ForcePullGripPage.CreateFunction("Reset Max Force", Color.cyan, ResetMaxForce);
                    if (!ForcePullGrip_AprilFooled.Value && DateTime.Today.Month == 4 && DateTime.Today.Day == 1)
                    {
                        ForcePullGrip_MaxForce.Value = -750f;
                        FPGMaxForce.Value = ForcePullGrip_MaxForce.Value;
                        ForcePullGrip_AprilFooled.Value = true;
                        SavePreferences();
                    }
                }

            }
            BoneLib.Hooking.OnLevelLoaded += LevelLoaded;

            LoggerInstance.Msg(" Initialized.");
        }

        // Set layermasks
        private void LevelLoaded(LevelInfo info)
        {
            PlayerHandLayerMask = Player.LeftHand.playerLayerMask;
            if (ForcePullGrip_ForcePullThroughObjects_Enabled.Value)
            {
                Player.LeftHand.playerLayerMask = int.MaxValue;
                Player.RightHand.playerLayerMask = int.MaxValue;
            }
            FarHoverHandLayerMask = Player.LeftHand.farHoverLayerMask;
            if (ForcePullGrip_ForcePullMode.Value == ForcePullMode.ANYTHING || ForcePullGrip_ForcePullMode.Value == ForcePullMode.PER_ENTITY)
            {
                Player.LeftHand.farHoverLayerMask = PullAnythingMask;
                Player.RightHand.farHoverLayerMask = PullAnythingMask;
            }
        }

        // BoneMenu methods
        public static void SavePreferences()
        {
            InteractableSettings_Category.SaveToFile(false);
        }

        public static void OnEnableForcePullThroughObjects(bool value)
        {
            if (value)
            {
                Player.LeftHand.playerLayerMask = int.MaxValue;
                Player.RightHand.playerLayerMask = int.MaxValue;
            }
            else
            {
                Player.LeftHand.playerLayerMask = PlayerHandLayerMask;
                Player.RightHand.playerLayerMask = PlayerHandLayerMask;
            }
        }

        public static void OnChangeForcePullMode(Enum value)
        {
            if ((ForcePullMode)value == ForcePullMode.ANYTHING || (ForcePullMode)value == ForcePullMode.PER_ENTITY)
            {
                Player.LeftHand.farHoverLayerMask = PullAnythingMask;
                Player.RightHand.farHoverLayerMask = PullAnythingMask;
            }
            else
            {
                Player.LeftHand.farHoverLayerMask = FarHoverHandLayerMask;
                Player.RightHand.farHoverLayerMask = FarHoverHandLayerMask;
            }
        }

        public static void ResetMaxForce()
        {
            ForcePullGrip_MaxForce.Value = DefaultMaxForce;
            FPGMaxForce.Value = DefaultMaxForce;
            SavePreferences();
        }
    }


    [HarmonyLib.HarmonyPatch]
    public class Patches
    {
        private const float ForcePullGripIdentifier = -57f;      // These are arbitrarily set identifying numbers that are unlikely to be set by anyone else. 
        private const float ExtraForcePullGripIdentifier = -58f; // The max speed property doesn't work anyways, so this should not be a problem.
        private const float MagazineForcePullGripIdentifier = -59f;

        // Interactable Icon Hand Hover disable
        [HarmonyLib.HarmonyPatch(typeof(InteractableIcon), "MyHandHoverBegin")]
        [HarmonyLib.HarmonyPrefix]
        public static bool InteractableIcon_HandHoverIconDisable()
        {
            return InteractableSettingsMod.InteractableIcon_HandHover_Enabled.Value;
        }

        // Interactable Icon Far Hand Hover disable
        [HarmonyLib.HarmonyPatch(typeof(InteractableIcon), "MyFarHandHoverBegin")]
        [HarmonyLib.HarmonyPrefix]
        public static bool InteractableIcon_FarHandHoverIconDisable()
        {
            return InteractableSettingsMod.InteractableIcon_FarHandHover_Enabled.Value;
        }

        // Force Pull Grip mode
        [HarmonyLib.HarmonyPatch(typeof(HandReciever), "get_IsFarHoverEnabled")]
        [HarmonyLib.HarmonyPrefix]
        public static bool ForcePullGrip_Mode(Grip __instance)
        {
            var __instance_ForcePullGrip = __instance.GetComponent<ForcePullGrip>();
            if (__instance && __instance_ForcePullGrip)
            {
                switch (InteractableSettingsMod.ForcePullGrip_ForcePullMode.Value)
                {
                    case InteractableSettingsMod.ForcePullMode.OFF:        // Never force pull
                        return false;

                    case InteractableSettingsMod.ForcePullMode.ON:         // Only force pulls if not using either identifier float
                        if (__instance_ForcePullGrip.maxSpeed != ForcePullGripIdentifier && __instance_ForcePullGrip.maxSpeed != ExtraForcePullGripIdentifier)
                        {
                            if (!InteractableSettingsMod.ForcePullGrip_Magazines_Enabled.Value && __instance_ForcePullGrip.maxSpeed == MagazineForcePullGripIdentifier) // Doesn't allow force pull if magazine force pulling is disabled
                            {
                                return false;
                            }
                            else return true;
                        }
                        else return false;

                    case InteractableSettingsMod.ForcePullMode.ANYTHING:   // Always allow force pull
                        return true;

                    case InteractableSettingsMod.ForcePullMode.PER_ENTITY: // Disallow force pull on identified "extra" force pulls
                        if (__instance_ForcePullGrip.maxSpeed == ExtraForcePullGripIdentifier)
                        {
                            return false;
                        }
                        if (!InteractableSettingsMod.ForcePullGrip_Magazines_Enabled.Value && __instance_ForcePullGrip.maxSpeed == MagazineForcePullGripIdentifier) // Doesn't allow force pull if magazine force pulling is disabled
                        {
                            return false;
                        }
                        else return true;

                    default:
                        return true;
                }
            }
            return false;
        }

        // Force Pull Grip collision disable + Force Pull Max Force override
        [HarmonyLib.HarmonyPatch(typeof(Grip), "add_forcePullCompleteDelegate")]
        [HarmonyLib.HarmonyPostfix]
        public static void ForcePullGrip_OnPullCollisionDisable(Grip __instance)
        {
            if (!InteractableSettingsMod.ForcePullGrip_Collision_Enabled.Value)
            {
                __instance._marrowEntity.EnableColliders(false);
            }
            {
                __instance.GetComponent<ForcePullGrip>().maxForce = InteractableSettingsMod.ForcePullGrip_MaxForce.Value;
            }
        }

        // Force Pull Grip collision re-enable
        [HarmonyLib.HarmonyPatch(typeof(Grip), "remove_forcePullCompleteDelegate")]
        [HarmonyLib.HarmonyPostfix]
        public static void ForcePullGrip_OnAttachCollisionEnable(Grip __instance)
        {
            if (!InteractableSettingsMod.ForcePullGrip_Collision_Enabled.Value)
            {
                __instance._marrowEntity.EnableColliders(true);
            }
        }

        // Add Force Pull Grip to everything
        [HarmonyLib.HarmonyPatch(typeof(Grip), "Start")]
        [HarmonyLib.HarmonyPostfix]
        public static void ForcePullGrip_AddForcePullGrip(Grip __instance)
        {
            if(__instance.GetType() != typeof(GenericGrip))
            {         // Execute if is not a Generic Grip because it can't be force pulled
                { // Execute if the force 
                    
                }
                    if (!__instance.GetComponent<ForcePullGrip>())
                {     // Execute if there is no Force Pull Grip on the grip
                    if (!__instance.transform.root.gameObject.GetComponentInChildren<ForcePullGrip>())
                    { // Execute if there are no Force Pull Grips on the entire entity
                        __instance.gameObject.AddComponent<ForcePullGrip>().maxSpeed = ForcePullGripIdentifier;
                    }
                    else
                    {     // Execute if there is at least one Force Pull Grip already
                        __instance.gameObject.AddComponent<ForcePullGrip>().maxSpeed = ExtraForcePullGripIdentifier;
                    }
                }
                if (__instance.GetComponentInParent<Magazine>() && __instance.GetComponent<ForcePullGrip>())
                { // Execute if the Force Pull Grip is that of a magazine
                    __instance.GetComponent<ForcePullGrip>().maxSpeed = MagazineForcePullGripIdentifier;
                }
            }
        }
    }
}