using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeRancherUltrawide
{
    // The 3D camera is already Hor+ (Unity vertical FOV). The cropping comes from
    // scene CanvasScalers that match screen width, so on wide screens the UI scales
    // past the top and bottom edges. Matching height when aspect > 16:9 keeps it inside.
    // Optionally the UI is then squeezed horizontally into a centered 16:9 area.
    //
    // UnityEngine.UI types are reached by reflection so the plugin builds against
    // public NuGet packages only (no game DLLs needed in CI).
    [BepInPlugin("brandon.slimerancher.ultrawide", "Slime Rancher Ultrawide", "1.3.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ConfigEntry<bool> FixUI;
        internal static ConfigEntry<bool> Center16x9;

        private void Awake()
        {
            FixUI = Config.Bind("UI", "MatchHeightOnWideScreens", true,
                "Scale UI by screen height when the aspect ratio is wider than 16:9, so HUD and menus are not cut off.");
            Center16x9 = Config.Bind("UI", "KeepHUDIn16x9Area", true,
                "Keep HUD and menu elements inside a centered 16:9 area instead of the far screen edges. Full-screen backgrounds still fill the screen.");
            UI.Init(new Harmony("brandon.slimerancher.ultrawide"));
            SceneManager.sceneLoaded += (s, m) => UI.FixAll();
            Logger.LogInfo("Slime Rancher Ultrawide loaded");
        }

        // Re-apply to every scaler when the resolution/aspect changes (OnEnable patch covers new ones).
        private float lastAspect;
        private void Update()
        {
            float aspect = (float)Screen.width / Screen.height;
            if (Mathf.Approximately(aspect, lastAspect)) return;
            lastAspect = aspect;
            UI.FixAll();
        }
    }

    internal static class UI
    {
        private static Type scalerType, layoutGroupType;
        private static PropertyInfo uiScaleMode, screenMatchMode, matchWidthOrHeight;

        // Enum values from UnityEngine.UI.CanvasScaler.
        private const int ScaleWithScreenSize = 1;
        private const int MatchWidthOrHeight = 0;

        // Original horizontal anchors (min.x, max.x), so re-applying after a resolution change starts from the game's values.
        private static readonly Dictionary<RectTransform, Vector2> original = new Dictionary<RectTransform, Vector2>();

        internal static void Init(Harmony harmony)
        {
            scalerType = AccessTools.TypeByName("UnityEngine.UI.CanvasScaler");
            layoutGroupType = AccessTools.TypeByName("UnityEngine.UI.LayoutGroup");
            uiScaleMode = AccessTools.Property(scalerType, "uiScaleMode");
            screenMatchMode = AccessTools.Property(scalerType, "screenMatchMode");
            matchWidthOrHeight = AccessTools.Property(scalerType, "matchWidthOrHeight");
            harmony.Patch(AccessTools.Method(scalerType, "OnEnable"),
                postfix: new HarmonyMethod(typeof(UI), nameof(OnEnablePostfix)));
        }

        private static void OnEnablePostfix(Component __instance) => Fix(__instance);

        internal static void FixAll()
        {
            foreach (var dead in original.Keys.Where(k => k == null).ToList()) original.Remove(dead);
            foreach (var s in Resources.FindObjectsOfTypeAll(scalerType)) Fix((Component)s);
        }

        private static void Fix(Component s)
        {
            if (!Plugin.FixUI.Value || s == null || Convert.ToInt32(uiScaleMode.GetValue(s, null)) != ScaleWithScreenSize) return;
            float aspect = (float)Screen.width / Screen.height;
            bool wide = aspect > 16f / 9f + 0.01f;
            if (wide)
            {
                screenMatchMode.SetValue(s, Enum.ToObject(screenMatchMode.PropertyType, MatchWidthOrHeight), null);
                matchWidthOrHeight.SetValue(s, 1f, null);
            }

            var canvas = s.GetComponent<Canvas>();
            if (canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) return;
            float k = wide && Plugin.Center16x9.Value ? (16f / 9f) / aspect : 1f;
            Squeeze((RectTransform)s.transform, k, 0);
        }

        // Remap horizontal anchors toward the center by k. Full-width stretched children
        // (backgrounds, containers) keep filling the screen; their children are remapped instead.
        private static void Squeeze(RectTransform parent, float k, int depth)
        {
            if (depth > 4 || parent.GetComponent(layoutGroupType) != null) return;
            foreach (Transform t in parent)
            {
                if (!(t is RectTransform rt)) continue;
                if (!original.TryGetValue(rt, out var o))
                {
                    o = new Vector2(rt.anchorMin.x, rt.anchorMax.x);
                    original[rt] = o;
                }
                if (o.x <= 0.001f && o.y >= 0.999f)
                {
                    Squeeze(rt, k, depth + 1);
                    continue;
                }
                rt.anchorMin = new Vector2(0.5f + (o.x - 0.5f) * k, rt.anchorMin.y);
                rt.anchorMax = new Vector2(0.5f + (o.y - 0.5f) * k, rt.anchorMax.y);
            }
        }
    }
}
