# Hidewaterfix Mod

This annoyed me for a while and finally I learned enough to tackle it.
It's a rendering bug where boats near the edge of your screen sometimes leave a floating, hull-shaped cutout on the water surface.

Tested for 1.23.0-rc.1!
Only touches boat water-mask rendering, so it works alongside other mods without issues.
Works locally for both singleplayer and multiplayer, and server admins can drop it into their server's Mods folder so joining players automatically download it.
Note: 1.23.0-rc.1 updated EntityBehaviorHideWaterSurface.OnRenderFrame for SSBO support, which changed the render stage lifecycle and broke the previous frame-tracking approach—while leaving the underlying culling bug in place. The mod has been rewritten to match the new render pipeline.

# Technical Details
During the Opaque pass, SystemRenderEntities.OnRenderOpaque3D checks entity.IsRendered before calling DoRender3DOpaque, which is where EntityShapeRenderer.loadModelMatrix updates esr.ModelMat.
When a boat is frustum-culled or out of range, entity.IsRendered becomes false and esr.ModelMat stops updating, leaving its camera-relative offset frozen on the last rendered frame.
However, EntityBehaviorHideWaterSurface.OnRenderFrame continues running during the OIT pass without checking whether the boat was actually rendered.
It keeps drawing the hideWater depth mask using that stale esr.ModelMat, punching a hull-shaped cutout across the water surface that follows the camera until the boat re-enters view.

# How It Works
This client-side Harmony patch prefixes EntityBehaviorHideWaterSurface.OnRenderFrame and checks entity.IsRendered before the depth mask is drawn.
If entity.IsRendered is false, esr.ModelMat was not updated during the Opaque pass, so the draw call is skipped cleanly until the boat re-enters view.