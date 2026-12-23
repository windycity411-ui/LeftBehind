# Asset Brief — CH_Heroine (LeftBehind Protagonist, 1-B Style)

```text
ASSET      CH_Heroine
CATEGORY   character (biped, stylized low-poly anime-watercolor)
VIEWS      - ref/front.jpg: straight-on orthographic A-pose WITH backpack (1-B v2)
           - ref/front_base.jpg: straight-on orthographic A-pose WITHOUT backpack (for base body/rigging)
           - ref/turnaround.jpg: 16:9 3-panel orthographic sheet (front / right side / back), aligned height, ground near bottom margin
           - Camera estimate: azimuth 0° / 90° / 180°, elevation 0°, lens 0 (orthographic)
SCALE      Total height 1.56 m (Korean young girl / early teen, matching LeftBehind world door/furniture scale).
           Width (arms in A-pose) ~1.02 m, depth (with backpack) ~0.34 m.
           Coordinate convention: Blender metres, Z up, facing -Y, origin at floor midpoint between feet (z = 0).
PROPORTIONS (measured from ref/turnaround.jpg)
           - Total height: ~6.1 heads (head height ~0.255 m including hair volume)
           - Chin height: ~1.305 m
           - Shoulder height: ~1.25 m, shoulder width (outer sleeve): ~0.38 m
           - Waist / jacket hem height: ~0.82 m
           - Crotch height: ~0.77 m (~49% of total height)
           - Knee height: ~0.42 m
           - Ankle height: ~0.09 m
           - Backpack top-to-bottom: ~1.22 m down to ~0.84 m (width ~0.27 m, depth ~0.16 m)
PARTS      (overlap order)
           1. Base body / head / neck / hands (deforming, separate head/hands for crisp low-poly planes)
           2. Hair main volume + bangs + low ponytail + yellow rectangular hair clip (right side)
           3. Hoodie (muted beige-gray pullover + resting hood behind neck/shoulders)
           4. Olive field/zip jacket (open front, collar, ribbed cuffs/hem, two sleeves)
           5. Trousers (dark brown-grey loose straight-leg pants)
           6. Sneakers (cream/off-white low-top canvas shoes, left & right)
           7. Burgundy backpack + two shoulder straps + small yellow star charm (separate detachable object for gameplay)
SILHOUETTE 1. Low messy ponytail + yellow clip on right side
           2. Open olive jacket layered over hood & chunky hoodie collar
           3. Burgundy backpack silhouette + dangling yellow star charm (bottom-right from back)
           4. Straight-leg loose trousers with clean faceted low-poly folds
           5. Cream low-top sneakers planted flat on z = 0
MATERIALS  - Skin: warm light peach, matte (roughness 0.78–0.88), soft blush on cheeks
           - Hair: dark brown-black (#332C28), matte (0.72–0.85)
           - Yellow hair clip & star charm: muted warm yellow (#E3B745), matte-satin (0.55–0.70)
           - Jacket: olive moss green (#727850), matte cloth (0.85–0.95)
           - Hoodie: muted heather beige-gray (#AFA595), matte fleece (0.90–0.97)
           - Trousers: dark brown-grey (#5A5049) with bottom dust wash, matte (0.88–0.96)
           - Sneakers: cream off-white (#DCD5C5), matte canvas/rubber (0.82–0.92)
           - Backpack: muted burgundy (#7B4249), matte canvas (0.86–0.95)
ARTICULATION Humanoid biped (Unity StarterAssetsThirdPerson / Mixamo compatible); optional bone for ponytail + star charm.
INFERRED   - Left side profile mirrored from right side (except yellow hair clip on right side only)
           - Sneaker sole tread pattern (flat minimal low-poly sole)
           - Unseen inner layer under hoodie (not modelled in Phase 2 blockout)
TARGET     Unity 6000.7.1f1 (URP, LB_WatercolorLowPoly.shader), GLB/FBX export, low-poly hero tier (~4k–8k tris target for final LOW), Z-up -Y forward in Blender.
```
