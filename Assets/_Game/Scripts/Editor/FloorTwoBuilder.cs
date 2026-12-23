using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gclone.EditorTools
{
    /// <summary>
    /// gclone → Bygg våning 2: bygger hans skiss av våning 2 (22 dec).
    ///
    /// Golvet ligger på 12.83 m, samma höjd som platån i stora salen. Mått som på våning 1:
    /// korridorer 5 m breda och 5.16 m höga, rum 6.3 m höga, dörrar 2.5 × 3.55 m.
    /// Två taggiga sprickor: en i salens västra vägg och ett schakt ner till rum 2 (2).
    /// Allt nytt hamnar i "Hus/Våning 2". Allt går att ångra med Ctrl+Z.
    /// </summary>
    public static class FloorTwoBuilder
    {
        const string ContainerName = "Våning 2";
        const float F = 12.83f;          // golvets ovansida
        const float SlabT = 0.3f;        // golvets/takets tjocklek
        const float T = 0.4f;            // väggtjocklek
        const float RoomTop = F + 6.3f;
        const float CorTop = F + 5.16f;
        const float DoorW = 2.5f, DoorH = 3.55f;

        static Transform container;
        static Material wallMat, floorMat, ceilingMat;

        [MenuItem("gclone/Bygg våning 2", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Bygg våning 2")]
        public static void Build()
        {
            var house = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "Hus");
            if (house == null)
            {
                EditorUtility.DisplayDialog("gclone", "Hittar inget objekt som heter \"Hus\". Öppna banan HemsoktHus.", "OK");
                return;
            }
            if (house.transform.Find(ContainerName) != null)
            {
                EditorUtility.DisplayDialog("gclone", "Våning 2 är redan byggd (\"" + ContainerName + "\" finns).", "OK");
                return;
            }

            // Befintliga delar som får hål. Hittas via en punkt inuti dem.
            var hallNorth = FindBox(house, new Vector3(19f, 14.5f, 74.1f));
            var hallWestNorth = FindBox(house, new Vector3(8.56f, 14.5f, 71.4f));
            var hallWestSouth = FindBox(house, new Vector3(8.56f, 14.5f, 52f));
            var hallEast = FindBox(house, new Vector3(34.06f, 14.5f, 66.5f));
            var room22Ceiling = FindBox(house, new Vector3(21.2f, 6.15f, 37.85f));
            if (new[] { hallNorth, hallWestNorth, hallWestSouth, hallEast, room22Ceiling }.Any(x => x == null))
            {
                EditorUtility.DisplayDialog("gclone",
                    "Hittar inte alla väggar där hålen ska in. Har stora salen eller rum 2 (2) ändrats? Fråga Claude.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Bygg våning 2");

            wallMat = TestLevelBuilder.GetMaterial("Tapet", new Color(0.55f, 0.5f, 0.45f));
            floorMat = TestLevelBuilder.GetMaterial("Trägolv", new Color(0.45f, 0.3f, 0.18f));
            ceilingMat = TestLevelBuilder.GetMaterial("Mörkt trä", new Color(0.22f, 0.14f, 0.09f));

            // Behållare med skala 1 i världen (Hus är förstorat), så att alla mått nedan är meter
            var go = new GameObject(ContainerName);
            Undo.RegisterCreatedObjectUndo(go, "Bygg våning 2");
            go.layer = ProjectSetup.GroundLayer;
            container = go.transform;
            container.SetParent(house.transform, false);
            var s = house.transform.lossyScale;
            container.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            container.position = Vector3.zero;
            container.rotation = Quaternion.identity;

            // ---------- Dörrar och sprickor i stora salens väggar ----------
            Replace(hallNorth, "Salens norra vägg (dörr till korridoren)", 17.8f, 20.3f, F, F + DoorH, NoCells);
            Replace(hallWestNorth, "Salens västra vägg (dörr till gången)", 70.2f, 72.7f, F, F + DoorH, NoCells);
            Replace(hallEast, "Salens östra vägg (dörr till rummet)", 65.25f, 67.75f, F, F + DoorH, NoCells);
            var wallCrack = new Blob(52.5f, 15.3f, 2.6f, 2.2f, 7);
            Replace(hallWestSouth, "Salens västra vägg (spricka)", 48.5f, 56.5f, F, 18.6f, (u, v) => !wallCrack.Inside(u, v));

            // ---------- Rum uppe till vänster ----------
            var g = Group("Rum uppe till vänster");
            Slab(g, -8.4f, 3.4f, 74.1f, 86.4f);
            WallX(g, -8.4f, 3.4f, 74.1f, 74.5f, RoomTop, Door(0.5f));            // söder, dörr till vänstra gången
            WallX(g, -8.4f, 3.4f, 86f, 86.4f, RoomTop);                          // norr
            WallZ(g, -8.4f, -8f, 74.5f, 86f, RoomTop);                           // väster
            WallZ(g, 3f, 3.4f, 74.5f, 86f, RoomTop, Door(77.2f));                // öster, dörr till norra korridoren
            Ceiling(g, -8.4f, 3.4f, 74.1f, 86.4f, RoomTop);

            // ---------- Norra korridoren (bakom salen) ----------
            g = Group("Norra korridoren");
            Slab(g, 3.4f, 45.1f, 74.3f, 80.1f);
            WallX(g, 3.4f, 45.1f, 74.3f, 74.7f, CorTop, Door(19.05f), Door(39.5f)); // söder: dörr till salen och till rummet till höger
            WallX(g, 3.4f, 45.1f, 79.7f, 80.1f, CorTop);
            WallZ(g, 44.7f, 45.1f, 74.7f, 79.7f, CorTop);
            Ceiling(g, 3.4f, 45.1f, 74.3f, 80.1f, CorTop);

            // ---------- Vänstra gången (norrut) ----------
            g = Group("Vänstra gången");
            Slab(g, -2.4f, 3.4f, 58.4f, 74.1f);
            WallZ(g, -2.4f, -2f, 58.4f, 74.1f, CorTop);
            WallZ(g, 3f, 3.4f, 58.4f, 74.1f, CorTop, (69f, 73.9f, F, CorTop));   // öppen mot gången in till salen
            Ceiling(g, -2.4f, 3.4f, 58.4f, 74.1f, CorTop);

            // ---------- Kort gång in till salen ----------
            g = Group("Gång in till salen");
            Slab(g, 3f, 8.35f, 68.6f, 74.3f);
            WallX(g, 3f, 8.35f, 68.6f, 69f, CorTop);
            WallX(g, 3f, 8.35f, 73.9f, 74.3f, CorTop);
            Ceiling(g, 3f, 8.35f, 68.6f, 74.3f, CorTop);

            // ---------- Rummet med sprickan i väggen ----------
            g = Group("Rum med sprickan i väggen");
            Slab(g, -2.4f, 8.35f, 46.6f, 58.4f);
            WallX(g, -2.4f, 8.35f, 58f, 58.4f, RoomTop, Door(0.5f));
            WallX(g, -2.4f, 8.35f, 46.6f, 47f, RoomTop, Door(0.5f));
            WallZ(g, -2.4f, -2f, 47f, 58f, RoomTop);
            Ceiling(g, -2.4f, 8.35f, 46.6f, 58.4f, RoomTop);

            // ---------- Gången ner till rummet med sprickan i golvet ----------
            g = Group("Gång till sprickrummet");
            Slab(g, -2.4f, 16.8f, 35.1f, 40.9f);
            Slab(g, -2.4f, 3.4f, 40.9f, 46.6f);
            WallZ(g, -2.4f, -2f, 35.1f, 46.6f, CorTop);
            WallZ(g, 3f, 3.4f, 40.5f, 46.6f, CorTop);
            WallX(g, 3f, 16.8f, 40.5f, 40.9f, CorTop);
            WallX(g, -2.4f, 16.8f, 35.1f, 35.5f, CorTop);
            Ceiling(g, -2.4f, 16.8f, 35.1f, 40.9f, CorTop);
            Ceiling(g, -2.4f, 3.4f, 40.9f, 46.6f, CorTop);

            // ---------- Rummet med sprickan i golvet (ovanför rum 2 (2)) ----------
            g = Group("Rum med sprickan i golvet");
            var floorCrack = new Blob(21.2f, 37.85f, 1.5f, 1.5f, 3);
            var slab = Box(g, "Golv", new Vector3(16.8f, F - SlabT, 34.1f), new Vector3(25.6f, F, 41.2f), floorMat);
            Replace(slab, "Golv med spricka", 19.2f, 23.2f, 35.85f, 39.85f, (u, v) => !floorCrack.Inside(u, v), g);
            WallZ(g, 16.8f, 17.2f, 34.1f, 41.2f, RoomTop, Door(38f));
            WallX(g, 16.8f, 25.6f, 34.1f, 34.5f, RoomTop);
            WallZ(g, 25.2f, 25.6f, 34.5f, 41.2f, RoomTop);
            Ceiling(g, 16.8f, 25.6f, 34.1f, 41.2f, RoomTop);

            // Schaktet: en taggig gång från sprickan ner genom taket på rum 2 (2)
            var shaft = Group("Schakt ner till rum 2 (2)");
            var outer = new Blob(21.2f, 37.85f, 2.1f, 2.1f, 3);
            Cells(shaft, Plane.Floor, 18.6f, 23.8f, 35.25f, 40.45f, 6.3f, F - SlabT, 0.25f,
                (u, v) => !floorCrack.Inside(u, v) && outer.Inside(u, v), wallMat);
            Replace(room22Ceiling, "Rum 2 (2) tak med spricka", 19.2f, 23.2f, 35.85f, 39.85f, (u, v) => !floorCrack.Inside(u, v));

            // ---------- Rummet till höger (ovanför rummet med dörren) ----------
            g = Group("Rum till höger");
            Slab(g, 34.28f, 45.1f, 58.6f, 74.3f);
            WallX(g, 34.28f, 45.1f, 58.6f, 59f, RoomTop, Door(39.5f));
            WallZ(g, 44.7f, 45.1f, 59f, 74.3f, RoomTop);
            Ceiling(g, 34.28f, 45.1f, 58.6f, 74.7f, RoomTop);

            // ---------- Rummet nere till höger ----------
            g = Group("Rum nere till höger");
            Slab(g, 34.28f, 45.1f, 47.2f, 58.6f);
            WallX(g, 34.28f, 45.1f, 47.2f, 47.6f, RoomTop);
            WallZ(g, 44.7f, 45.1f, 47.6f, 58.6f, RoomTop);
            Ceiling(g, 34.28f, 45.1f, 47.2f, 58.6f, RoomTop);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(house.scene);
            Selection.activeGameObject = go;
            Debug.Log("[gclone] Våning 2 är byggd. Kolla i Scene-vyn och tryck Ctrl+S. Ångra med Ctrl+Z.");
        }

        // ------------------------------------------------------------------
        // Taggiga hål: en "blob" med ojämn kant (summan av några sinusvågor runt om)
        // ------------------------------------------------------------------

        struct Blob
        {
            readonly float cu, cv, ru, rv, a, b, c;
            public Blob(float cu, float cv, float ru, float rv, int seed)
            {
                this.cu = cu; this.cv = cv; this.ru = ru; this.rv = rv;
                var rnd = new System.Random(seed);
                a = (float)rnd.NextDouble() * 6.28f;
                b = (float)rnd.NextDouble() * 6.28f;
                c = (float)rnd.NextDouble() * 6.28f;
            }
            public bool Inside(float u, float v)
            {
                float du = (u - cu) / ru, dv = (v - cv) / rv;
                float angle = Mathf.Atan2(dv, du);
                float edge = 1f + 0.25f * Mathf.Sin(3f * angle + a) + 0.15f * Mathf.Sin(7f * angle + b) + 0.1f * Mathf.Sin(13f * angle + c);
                return du * du + dv * dv < edge * edge;
            }
        }

        static readonly Func<float, float, bool> NoCells = (u, v) => false;

        // WallAlongZ: u = z, v = y, w = x.   WallAlongX: u = x, v = y, w = z.   Floor: u = x, v = z, w = y.
        enum Plane { WallAlongZ, WallAlongX, Floor }

        static GameObject BoxUVW(Transform p, Plane plane, float u0, float u1, float v0, float v1, float w0, float w1, Material m, string name = "Bit")
        {
            switch (plane)
            {
                case Plane.WallAlongZ: return Box(p, name, new Vector3(w0, v0, u0), new Vector3(w1, v1, u1), m);
                case Plane.WallAlongX: return Box(p, name, new Vector3(u0, v0, w0), new Vector3(u1, v1, w1), m);
                default: return Box(p, name, new Vector3(u0, w0, v0), new Vector3(u1, w1, v1), m);
            }
        }

        // Fyller ett område med små lådor där solid(u, v) är sant. Lådor bredvid varandra slås ihop per rad.
        static void Cells(Transform p, Plane plane, float u0, float u1, float v0, float v1, float w0, float w1,
            float cell, Func<float, float, bool> solid, Material m)
        {
            int nu = Mathf.Max(1, Mathf.CeilToInt((u1 - u0) / cell));
            int nv = Mathf.Max(1, Mathf.CeilToInt((v1 - v0) / cell));
            float cu = (u1 - u0) / nu, cv = (v1 - v0) / nv;
            for (int j = 0; j < nv; j++)
            {
                float va = v0 + j * cv, vMid = va + cv / 2f;
                int i = 0;
                while (i < nu)
                {
                    if (!solid(u0 + (i + 0.5f) * cu, vMid)) { i++; continue; }
                    int start = i;
                    while (i < nu && solid(u0 + (i + 0.5f) * cu, vMid)) i++;
                    BoxUVW(p, plane, u0 + start * cu, u0 + i * cu, va, va + cv, w0, w1, m);
                }
            }
        }

        // Byter en låda mot en ram runt området u0–u1, v0–v1, och fyller området med celler (för taggiga hål).
        // Med NoCells blir det ett vanligt fyrkantigt hål (t.ex. en dörr).
        static void Replace(GameObject piece, string name, float u0, float u1, float v0, float v1,
            Func<float, float, bool> solid, Transform parent = null)
        {
            var r = piece.GetComponent<Renderer>();
            var b = r.bounds;
            var m = r.sharedMaterial;
            Plane plane = b.size.y < b.size.x && b.size.y < b.size.z ? Plane.Floor
                : b.size.z > b.size.x ? Plane.WallAlongZ : Plane.WallAlongX;

            float U0, U1, V0, V1, W0, W1;
            switch (plane)
            {
                case Plane.WallAlongZ: U0 = b.min.z; U1 = b.max.z; V0 = b.min.y; V1 = b.max.y; W0 = b.min.x; W1 = b.max.x; break;
                case Plane.WallAlongX: U0 = b.min.x; U1 = b.max.x; V0 = b.min.y; V1 = b.max.y; W0 = b.min.z; W1 = b.max.z; break;
                default: U0 = b.min.x; U1 = b.max.x; V0 = b.min.z; V1 = b.max.z; W0 = b.min.y; W1 = b.max.y; break;
            }

            var g = Group(name, parent);
            if (u0 > U0) BoxUVW(g, plane, U0, u0, V0, V1, W0, W1, m);
            if (u1 < U1) BoxUVW(g, plane, u1, U1, V0, V1, W0, W1, m);
            if (v0 > V0) BoxUVW(g, plane, u0, u1, V0, v0, W0, W1, m);
            if (v1 < V1) BoxUVW(g, plane, u0, u1, v1, V1, W0, W1, m);
            Cells(g, plane, u0, u1, v0, v1, W0, W1, 0.3f, solid, m);
            Undo.DestroyObjectImmediate(piece);
        }

        // ------------------------------------------------------------------
        // Väggar, golv och tak. Alla mått i världen, i meter.
        // ------------------------------------------------------------------

        // En dörr centrerad på "mitt" (längs väggen), 2.5 × 3.55 m från golvet
        static (float a, float b, float y0, float y1) Door(float mid) => (mid - DoorW / 2f, mid + DoorW / 2f, F, F + DoorH);

        static void WallX(Transform p, float x0, float x1, float z0, float z1, float top, params (float a, float b, float y0, float y1)[] holes)
            => Wall(p, Plane.WallAlongX, x0, x1, z0, z1, top, holes);

        static void WallZ(Transform p, float x0, float x1, float z0, float z1, float top, params (float a, float b, float y0, float y1)[] holes)
            => Wall(p, Plane.WallAlongZ, z0, z1, x0, x1, top, holes);

        static void Wall(Transform p, Plane plane, float u0, float u1, float w0, float w1, float top, (float a, float b, float y0, float y1)[] holes)
        {
            float cursor = u0;
            foreach (var h in holes.OrderBy(x => x.a))
            {
                if (h.a > cursor) BoxUVW(p, plane, cursor, h.a, F, top, w0, w1, wallMat, "Vägg");
                if (h.y0 > F) BoxUVW(p, plane, h.a, h.b, F, h.y0, w0, w1, wallMat, "Vägg");
                if (h.y1 < top) BoxUVW(p, plane, h.a, h.b, h.y1, top, w0, w1, wallMat, "Vägg");
                cursor = h.b;
            }
            if (u1 > cursor) BoxUVW(p, plane, cursor, u1, F, top, w0, w1, wallMat, "Vägg");
        }

        static void Slab(Transform p, float x0, float x1, float z0, float z1)
            => Box(p, "Golv", new Vector3(x0, F - SlabT, z0), new Vector3(x1, F, z1), floorMat);

        static void Ceiling(Transform p, float x0, float x1, float z0, float z1, float y)
            => Box(p, "Tak", new Vector3(x0, y, z0), new Vector3(x1, y + SlabT, z1), ceilingMat);

        static Transform Group(string name, Transform parent = null)
        {
            var g = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(g, "Bygg våning 2");
            g.layer = ProjectSetup.GroundLayer;
            g.transform.SetParent(parent != null ? parent : container, false);
            return g.transform;
        }

        static GameObject Box(Transform parent, string name, Vector3 min, Vector3 max, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(b, "Bygg våning 2");
            b.name = name;
            b.layer = ProjectSetup.GroundLayer;
            b.transform.SetParent(parent, false);
            b.transform.localPosition = (min + max) / 2f;
            b.transform.localScale = max - min;
            b.GetComponent<Renderer>().sharedMaterial = mat;
            return b;
        }

        // Den minsta lådan (med Box Collider) under Hus som innehåller punkten
        static GameObject FindBox(GameObject house, Vector3 point)
        {
            return house.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.GetComponent<BoxCollider>() != null && r.bounds.Contains(point))
                .OrderBy(r => r.bounds.size.x * r.bounds.size.y * r.bounds.size.z)
                .Select(r => r.gameObject)
                .FirstOrDefault();
        }
    }
}
