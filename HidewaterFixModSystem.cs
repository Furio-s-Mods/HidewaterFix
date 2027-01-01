using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace HidewaterFixMod;

public class HidewaterFixModSystem : ModSystem
{
    private const string HarmonyId = "hidewaterfix.hidewatersurface";
    private Harmony? harmony;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        MethodInfo? hideWaterRender = AccessTools.Method(
            typeof(EntityBehaviorHideWaterSurface),
            nameof(EntityBehaviorHideWaterSurface.OnRenderFrame),
            new[] { typeof(float), typeof(EnumRenderStage) }
        );

        if (hideWaterRender == null)
        {
            api.Logger.Error("[HidewaterFix] Could not locate EntityBehaviorHideWaterSurface.OnRenderFrame; skipping patch.");
            return;
        }

        harmony = new Harmony(HarmonyId);
        harmony.Patch(
            hideWaterRender,
            prefix: new HarmonyMethod(typeof(HidewaterFixModSystem), nameof(HideWaterOnRenderFramePrefix))
        );

        api.Logger.Notification("[HidewaterFix] Applied stale water-occlusion mask fix.");
    }

    private static bool HideWaterOnRenderFramePrefix(EntityBehavior __instance)
    {
        return __instance.entity != null && __instance.entity.IsRendered;
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(HarmonyId);
        harmony = null;
        base.Dispose();
    }
}
