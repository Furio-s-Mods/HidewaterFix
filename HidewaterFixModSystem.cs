using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace HidewaterFixMod;

public class HidewaterFixModSystem : ModSystem
{
    private const string HarmonyId = "hidewaterfix.hidewatersurface";

    private sealed class FrameStamp
    {
        public long FrameId;
    }

    private static readonly ConditionalWeakTable<EntityShapeRenderer, FrameStamp> freshOpaqueFrames = new();
    private static long currentFrameId;

    private ICoreClientAPI? capi;
    private Harmony? harmony;
    private FrameTrackerRenderer? frameTracker;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        MethodInfo? opaqueMethod = AccessTools.Method(typeof(EntityShapeRenderer), nameof(EntityShapeRenderer.DoRender3DOpaque), new[] { typeof(float), typeof(bool) });
        MethodInfo? hideWaterRender = AccessTools.Method(typeof(EntityBehaviorHideWaterSurface), nameof(EntityBehaviorHideWaterSurface.OnRenderFrame), new[] { typeof(float), typeof(EnumRenderStage) });

        if (opaqueMethod == null || hideWaterRender == null)
        {
            api.Logger.Error("[HidewaterFix] Could not locate target render methods; skipping patch.");
            return;
        }

        capi = api;
        frameTracker = new FrameTrackerRenderer();
        api.Event.RegisterRenderer(frameTracker, EnumRenderStage.Before, "hidewaterfix-frametracker");

        harmony = new Harmony(HarmonyId);
        harmony.Patch(opaqueMethod, postfix: new HarmonyMethod(typeof(HidewaterFixModSystem), nameof(DoRender3DOpaquePostfix)));
        harmony.Patch(hideWaterRender, prefix: new HarmonyMethod(typeof(HidewaterFixModSystem), nameof(HideWaterOnRenderFramePrefix)));

        api.Logger.Notification("[HidewaterFix] Applied stale water-occlusion mask fix.");
    }

    private static void DoRender3DOpaquePostfix(EntityShapeRenderer __instance, bool isShadowPass)
    {
        if (isShadowPass) return;

        freshOpaqueFrames.GetOrCreateValue(__instance).FrameId = currentFrameId;
    }

    private static bool HideWaterOnRenderFramePrefix(EntityBehavior __instance)
    {
        if (__instance.entity?.Properties?.Client?.Renderer is not EntityShapeRenderer esr)
        {
            return false;
        }

        return freshOpaqueFrames.TryGetValue(esr, out FrameStamp? stamp) && stamp.FrameId == currentFrameId;
    }

    public override void Dispose()
    {
        if (capi != null && frameTracker != null)
        {
            capi.Event.UnregisterRenderer(frameTracker, EnumRenderStage.Before);
        }

        harmony?.UnpatchAll(HarmonyId);
        harmony = null;
        frameTracker = null;
        capi = null;
        currentFrameId = 0;

        base.Dispose();
    }

    private sealed class FrameTrackerRenderer : IRenderer
    {
        public double RenderOrder => -1.0;
        public int RenderRange => 999;

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage) => currentFrameId++;
        public void Dispose() { }
    }
}
