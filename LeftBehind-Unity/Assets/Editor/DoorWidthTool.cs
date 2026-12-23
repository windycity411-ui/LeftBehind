using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Runtime;

// 소장님 시연 피드백(2026-12-23): 문이 너무 넓음 → 폭을 절반으로.
// Works on hand-edited scenes (202 V4 / Garden Lane): every RoomDoorAdapter keeps its hinge, the panel becomes half as
// wide, and the freed half of the opening is closed with a wall infill (solid for HomeMotion202). Decorations on the
// door (inset, glass, pull, kick plate) follow the panel. Safe to run twice: doors that already have an infill are skipped.
public static class DoorWidthTool
{
    public const float Factor = 0.5f;

    [MenuItem("LeftBehind/202/Halve Door Widths (Open Scene)")]
    public static void HalveInOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        int done = 0, skipped = 0;
        foreach (var door in Object.FindObjectsByType<RoomDoorAdapter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Halve(door)) done++; else skipped++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"DOOR WIDTH {scene.name}: halved {done}, skipped {skipped}");
    }

    public static bool Halve(RoomDoorAdapter door)
    {
        var pivot = door.pivot != null ? door.pivot : door.transform;
        var parent = pivot.parent;
        string infillName = "Wall_DoorInfill_" + pivot.name;
        if (parent != null && parent.Find(infillName) != null) return false;
        var panel = pivot.Find(pivot.name + "_Panel");
        if (panel == null) return false;

        Vector3 o = panel.localPosition, s = panel.localScale;
        int axis = Mathf.Abs(s.x) >= Mathf.Abs(s.z) ? 0 : 2;     // width runs along local x or z
        int thickAxis = axis == 0 ? 2 : 0;
        float sign = Mathf.Sign(o[axis] == 0f ? 1f : o[axis]);
        float oldW = Mathf.Abs(s[axis]);
        float newW = oldW * Factor;
        float oldEdge = sign * oldW;      // free edge (hinge sits at 0)
        float newEdge = sign * newW;

        Undo.RegisterFullObjectHierarchyUndo(pivot.gameObject, "Halve door");

        // Panel: same hinge, half width.
        o[axis] = sign * newW * 0.5f; s[axis] = newW;
        panel.localPosition = o; panel.localScale = s;

        // Decorations parented to the door.
        var remove = new List<GameObject>();
        foreach (Transform c in pivot)
        {
            if (c == panel) continue;
            Vector3 cp = c.localPosition, cs = c.localScale;
            float w = Mathf.Abs(cs[axis]);
            if (w >= oldW * 0.6f)                    // spans the door (kick plate): shrink with it
            {
                cp[axis] *= Factor; cs[axis] *= Factor;
            }
            else if (Mathf.Abs(cp[axis]) > Mathf.Abs(newEdge))
            {
                if (Mathf.Abs(oldEdge - cp[axis]) < 0.35f) cp[axis] -= oldEdge - newEdge;   // handle: keep near free edge
                else { remove.Add(c.gameObject); continue; }                                  // second leaf: gone
            }
            c.localPosition = cp; c.localScale = cs;
        }
        foreach (var g in remove) Object.DestroyImmediate(g);

        // Infill for the freed half of the opening (built in the door's closed pose).
        var infill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        infill.name = infillName;
        infill.transform.SetParent(parent, false);
        Vector3 local = panel.localPosition;
        local[axis] = sign * (newW + (oldW - newW) * 0.5f);
        infill.transform.position = pivot.TransformPoint(local);
        infill.transform.rotation = pivot.rotation;
        Vector3 size = panel.localScale;
        size[axis] = oldW - newW;
        size[thickAxis] = Mathf.Max(Mathf.Abs(size[thickAxis]), 0.25f);
        infill.transform.localScale = Vector3.Scale(size, Inverse(parent != null ? parent.lossyScale : Vector3.one));
        var mat = NearestWallMaterial(parent) ?? panel.GetComponent<Renderer>()?.sharedMaterial;
        if (mat != null) infill.GetComponent<Renderer>().sharedMaterial = mat;
        infill.AddComponent<HomeSolid202>();
        infill.isStatic = true;
        Undo.RegisterCreatedObjectUndo(infill, "Halve door");
        return true;
    }

    private static Vector3 Inverse(Vector3 v) => new Vector3(1f / v.x, 1f / v.y, 1f / v.z);

    private static Material NearestWallMaterial(Transform parent)
    {
        if (parent == null) return null;
        foreach (Transform c in parent)
            if (c.name.StartsWith("Wall_") && !c.name.StartsWith("Wall_DoorInfill_") && c.TryGetComponent<Renderer>(out var r))
                return r.sharedMaterial;
        return null;
    }
}
