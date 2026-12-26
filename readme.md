# Hidewaterfix Mod

This annoyed me for a while and finally I learned enough to tackle it.
It's a rendering bug where boats near the edge of your screen sometimes leave a floating, hull-shaped cutout on the water surface.

Tested for 1.22 and 1.23!
Only touches boat water-mask rendering, so it works alongside other mods without issues.
Works locally for both singleplayer and multiplayer, and server admins can drop it into their server's Mods folder so joining players automatically download it.

# Technical Details
When a boat moves near the edge of the player's field of view, EntityShapeRenderer frustum-culls the boat during the Opaque pass and stops updating esr.ModelMat, leaving its camera-relative offset frozen on the last rendered frame.
However, EntityBehaviorHideWaterSurface.OnRenderFrame continues running during the OIT pass without checking whether the boat was culled.
It keeps drawing the hideWater depth mask using that stale esr.ModelMat, punching a hull-shaped cutout across the water surface that follows the camera until the boat re-enters view.

# How It Works
This client-side patch tracks the current render frame and stamps an entity's EntityShapeRenderer whenever DoRender3DOpaque runs a non-shadow pass (isShadowPass == false).
Before EntityBehaviorHideWaterSurface.OnRenderFrame draws the depth mask, it verifies that esr.ModelMat was updated on the current frame and skips the draw call if the boat was culled.