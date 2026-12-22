using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gclone.EditorTools
{
    /// <summary>
    /// gclone → Bygg resten av våning 1: bygger de delar av hans pappersskiss som saknas.
    ///
    /// Måtten är mätta från huset han redan byggt (22 dec):
    ///   korridorer 5 m breda och 5.16 m höga, väggar 0.4 m tjocka, rum 6 m höga.
    /// Allt nytt hamnar i "Hus/Våning 1 - nya delar". Väggar som får en dörr
    /// byts mot bitar med ett hål. Allt går att ångra med Ctrl+Z.
    /// </summary>
    public static class FloorOneBuilder
    {
        const string ContainerName = "Våning 1 - nya delar";
        const float T = 0.4f;          // väggtjocklek
        const float CorridorH = 5.16f; // korridorernas höjd (och dörrhöjd från korridor)
        const float RoomH = 6f;        // rummens höjd
        const float CeilingT = 0.3f;   // takets tjocklek
        const float DoorH = 3.55f;     // vanlig dörrhöjd (samma som hans dörrar)

        static Transform container;
        static Material wallMat, ceilingMat;

        [MenuItem("gclone/Bygg resten av våning 1", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Bygg resten av våning 1")]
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
                EditorUtility.DisplayDialog("gclone", "Våning 1 är redan byggd (\"" + ContainerName + "\" finns).", "OK");
                return;
            }

            // Väggar som ska få dörrar, hittade via en punkt mitt i väggen
            var bigWest = FindWall(house, new Vector3(8.56f, 10f, 60f));
            var bigEast = FindWall(house, new Vector3(34.06f, 10f, 60f));
            var corridorEast = FindWall(house, new Vector3(1.46f, 2f, 24f));
            if (bigWest == null || bigEast == null || corridorEast == null)
            {
                EditorUtility.DisplayDialog("gclone",
                    "Hittar inte väggarna där dörrarna ska in. Har stora rummet eller korridoren flyttats? Fråga Claude.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Bygg resten av våning 1");

            wallMat = TestLevelBuilder.GetMaterial("Tapet", new Color(0.55f, 0.5f, 0.45f));
            ceilingMat = TestLevelBuilder.GetMaterial("Mörkt trä", new Color(0.22f, 0.14f, 0.09f));

            // Behållare med skala 1 i världen (Hus är förstorat), så att alla mått nedan är i meter
            var go = new GameObject(ContainerName);
            Undo.RegisterCreatedObjectUndo(go, "Bygg våning 1");
            go.layer = ProjectSetup.GroundLayer;
            container = go.transform;
            container.SetParent(house.transform, false);
            var s = house.transform.lossyScale;
            container.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            container.position = Vector3.zero;
            container.rotation = Quaternion.identity;

            // ---------- Dörrar i väggar som redan finns ----------
            CutDoor(bigWest, 64f, 69f, CorridorH, "Stora rummet västra väggen");
            CutDoor(bigEast, 64f, 69f, CorridorH, "Stora rummet östra väggen");
            CutDoor(corridorEast, 22.5f, 26f, DoorH, "Korridorens östra vägg");

            // ---------- Vänstra korridoren (från mittkorridoren, norrut och söderut) ----------
            var left = Group("Vänstra korridoren");
            WallZ(left, -24.9f, -24.5f, 17f, 53f, CorridorH);                     // västra väggen
            WallZ(left, -19.3f, -18.9f, 17f, 53f, CorridorH, (35.4f, 40.55f, CorridorH)); // östra, hål mot mittkorridoren
            Ceiling(left, -24.9f, -18.9f, 17f, 53f, CorridorH);

            // ---------- Rummet uppe till vänster ----------
            var topLeft = Group("Rum uppe till vänster");
            Room(topLeft, -27f, -16f, 53.4f, 70f, RoomH,
                south: new[] { (-24.5f, -19.3f, CorridorH) },
                east: new[] { (64f, 69f, CorridorH) });

            // ---------- Rummet nere till vänster ----------
            var bottomLeft = Group("Rum nere till vänster");
            Room(bottomLeft, -28f, -16f, 4.6f, 16.6f, RoomH,
                north: new[] { (-24.5f, -19.3f, CorridorH) });

            // ---------- Övre korridoren (rummet uppe till vänster → stora rummet) ----------
            var top = Group("Övre korridoren");
            WallX(top, -15.6f, 8.35f, 63.6f, 64f, CorridorH);
            WallX(top, -15.6f, 8.35f, 69f, 69.4f, CorridorH);
            Ceiling(top, -15.6f, 8.35f, 63.6f, 69.4f, CorridorH);

            // ---------- Kort korridor + rummet till höger om stora rummet ----------
            var east = Group("Rum till höger (med dörren)");
            WallX(east, 34.28f, 39.3f, 63.6f, 64f, CorridorH);
            WallX(east, 34.28f, 39.3f, 69f, 69.4f, CorridorH);
            Ceiling(east, 34.28f, 39.3f, 63.6f, 69.4f, CorridorH);
            Room(east, 39.7f, 49.7f, 59f, 73f, RoomH,
                west: new[] { (64f, 69f, CorridorH) });

            // ---------- Rummet bredvid korridoren (med sängen på skissen) ----------
            // Västra väggen är korridorens vägg (som fick en dörr ovan). Samma höjd som korridoren.
            var side = Group("Rum bredvid korridoren");
            WallX(side, 1.27f, 12.9f, 15.6f, 16f, CorridorH);   // södra
            WallX(side, 1.27f, 12.9f, 32.5f, 32.9f, CorridorH); // norra
            WallZ(side, 12.5f, 12.9f, 16f, 32.5f, CorridorH);   // östra
            Ceiling(side, 1.27f, 12.9f, 15.6f, 32.9f, CorridorH);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(house.scene);
            Selection.activeGameObject = go;
            Debug.Log("[gclone] Våning 1 är byggd. Kolla i Scene-vyn och tryck Ctrl+S. Ångra med Ctrl+Z.");
        }

        // ------------------------------------------------------------------
        // Justera det som redan är byggt (utan att bygga om, så hans ändringar finns kvar)
        // ------------------------------------------------------------------

        const float DoorW = 2.5f;      // dörrbredd, som dörren i hans första rum
        const float OldRoomH = 6f;
        const float NewRoomH = 6.3f;   // samma takhöjd som hans rum

        [MenuItem("gclone/Justera våning 1 (dörrar som i första rummet, högre tak)", true)]
        static bool CanAdjust() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Justera våning 1 (dörrar som i första rummet, högre tak)")]
        public static void Adjust()
        {
            var house = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "Hus");
            var root = house != null ? house.transform.Find(ContainerName) : null;
            if (root == null)
            {
                EditorUtility.DisplayDialog("gclone", "Hittar inte \"Hus/" + ContainerName + "\".", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Justera våning 1");

            var pieces = root.GetComponentsInChildren<MeshRenderer>().Select(r => r.transform).ToList();
            int raised = 0, doors = 0;

            // 1. Högre tak i rummen: väggar som slutar på 6 m blir 6.3 m, taket flyttas upp
            foreach (var t in pieces)
            {
                if (!InRoom(t)) continue;
                var b = t.GetComponent<Renderer>().bounds;
                if (Mathf.Abs(b.max.y - OldRoomH) < 0.05f)
                {
                    SetWorldBox(t, b.min, new Vector3(b.max.x, NewRoomH, b.max.z));
                    raised++;
                }
                else if (t.name == "Tak" && Mathf.Abs(b.min.y - OldRoomH) < 0.05f)
                {
                    SetWorldBox(t, b.min + Vector3.up * (NewRoomH - OldRoomH), b.max + Vector3.up * (NewRoomH - OldRoomH));
                    raised++;
                }
            }

            // 2. Mindre dörrar: varje överstycke (som börjar på 5.16 eller 3.55 m) sitter över ett hål.
            //    Är hålet för brett fylls sidorna på och överstycket sänks, så att hålet blir 2.5 × 3.55 m.
            foreach (var t in pieces)
            {
                if (t.name != "Vägg") continue;
                var b = t.GetComponent<Renderer>().bounds;
                bool overDoor = Mathf.Abs(b.min.y - CorridorH) < 0.05f || Mathf.Abs(b.min.y - DoorH) < 0.05f;
                if (!overDoor) continue;
                if (t.parent.name.StartsWith("Korridorens östra vägg")) continue; // den dörren har han murat igen

                bool alongZ = b.size.z > b.size.x;
                float a = alongZ ? b.min.z : b.min.x;
                float c = alongZ ? b.max.z : b.max.x;
                if (c - a <= DoorW + 0.1f) continue;
                float mid = (a + c) / 2f, d0 = mid - DoorW / 2f, d1 = mid + DoorW / 2f;

                AddPiece(t, alongZ, b, a, d0, 0f, b.max.y);       // vägg till vänster om dörren
                AddPiece(t, alongZ, b, d1, c, 0f, b.max.y);       // vägg till höger om dörren
                AddPiece(t, alongZ, b, d0, d1, DoorH, b.max.y);   // nytt, lägre överstycke
                Undo.DestroyObjectImmediate(t.gameObject);
                doors++;
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(house.scene);
            EditorUtility.DisplayDialog("gclone",
                $"Klart! {doors} dörrar blev mindre och {raised} bitar i rummen blev högre.\n\nTryck Ctrl+S om du är nöjd, annars Ctrl+Z.", "OK");
        }

        static bool InRoom(Transform t)
        {
            for (var p = t.parent; p != null; p = p.parent)
                if (p.name.StartsWith("Rum")) return true;
            return false;
        }

        static void AddPiece(Transform like, bool alongZ, Bounds b, float from, float to, float y0, float y1)
        {
            var piece = Object.Instantiate(like.gameObject, like.parent);
            Undo.RegisterCreatedObjectUndo(piece, "Justera våning 1");
            piece.name = "Vägg";
            if (alongZ) SetWorldBox(piece.transform, new Vector3(b.min.x, y0, from), new Vector3(b.max.x, y1, to));
            else SetWorldBox(piece.transform, new Vector3(from, y0, b.min.z), new Vector3(to, y1, b.max.z));
        }

        // Flytta och skala en låda så att den täcker min–max i världen (gäller lådor som inte är snedvridna)
        static void SetWorldBox(Transform t, Vector3 min, Vector3 max)
        {
            Undo.RecordObject(t, "Justera våning 1");
            var ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.position = (min + max) / 2f;
            var size = max - min;
            t.localScale = new Vector3(size.x / ps.x, size.y / ps.y, size.z / ps.z);
        }

        // ------------------------------------------------------------------
        // Hjälpmetoder. Alla mått är i världen, i meter.
        // ------------------------------------------------------------------

        static Transform Group(string name)
        {
            var g = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(g, "Bygg våning 1");
            g.layer = ProjectSetup.GroundLayer;
            g.transform.SetParent(container, false);
            return g.transform;
        }

        static void Box(Transform parent, string name, Vector3 min, Vector3 max, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(b, "Bygg våning 1");
            b.name = name;
            b.layer = ProjectSetup.GroundLayer;
            b.transform.SetParent(parent, false);
            b.transform.localPosition = (min + max) / 2f;
            b.transform.localScale = max - min;
            b.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // Vägg längs X (öst–väst). Hål = (från x, till x, hålets höjd).
        static void WallX(Transform p, float x0, float x1, float z0, float z1, float h, params (float a, float b, float h)[] holes)
        {
            foreach (var (a, b, y0, y1) in Pieces(x0, x1, h, holes))
                Box(p, "Vägg", new Vector3(a, y0, z0), new Vector3(b, y1, z1), wallMat);
        }

        // Vägg längs Z (nord–syd). Hål = (från z, till z, hålets höjd).
        static void WallZ(Transform p, float x0, float x1, float z0, float z1, float h, params (float a, float b, float h)[] holes)
        {
            foreach (var (a, b, y0, y1) in Pieces(z0, z1, h, holes))
                Box(p, "Vägg", new Vector3(x0, y0, a), new Vector3(x1, y1, b), wallMat);
        }

        // Delar upp en vägg i bitar runt hålen: hela bitar mellan hålen och ett överstycke över varje hål
        static IEnumerable<(float a, float b, float y0, float y1)> Pieces(float from, float to, float h, (float a, float b, float h)[] holes)
        {
            float cursor = from;
            foreach (var hole in holes.OrderBy(x => x.a))
            {
                if (hole.a > cursor) yield return (cursor, hole.a, 0f, h);
                if (hole.h < h) yield return (hole.a, hole.b, hole.h, h);
                cursor = hole.b;
            }
            if (to > cursor) yield return (cursor, to, 0f, h);
        }

        static void Ceiling(Transform p, float x0, float x1, float z0, float z1, float h)
        {
            Box(p, "Tak", new Vector3(x0, h, z0), new Vector3(x1, h + CeilingT - 0.02f, z1), ceilingMat);
        }

        // Ett rum: inre mått x0–x1, z0–z1. Väggarna hamnar utanför de inre måtten.
        static void Room(Transform p, float x0, float x1, float z0, float z1, float h,
            (float, float, float)[] north = null, (float, float, float)[] south = null,
            (float, float, float)[] east = null, (float, float, float)[] west = null)
        {
            var none = new (float, float, float)[0];
            WallX(p, x0 - T, x1 + T, z0 - T, z0, h, south ?? none);
            WallX(p, x0 - T, x1 + T, z1, z1 + T, h, north ?? none);
            WallZ(p, x0 - T, x0, z0, z1, h, west ?? none);
            WallZ(p, x1, x1 + T, z0, z1, h, east ?? none);
            Ceiling(p, x0 - T, x1 + T, z0 - T, z1 + T, h);
        }

        static GameObject FindWall(GameObject house, Vector3 point)
        {
            return house.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.GetComponent<BoxCollider>() != null && r.bounds.Contains(point))
                .OrderBy(r => r.bounds.size.x * r.bounds.size.z) // den tunnaste (väggen, inte golv/tak)
                .Select(r => r.gameObject)
                .FirstOrDefault();
        }

        // Byter en befintlig vägg mot bitar med ett dörrhål. Väggen måste gå längs X eller Z.
        static void CutDoor(GameObject wall, float a, float b, float holeH, string name)
        {
            var bounds = wall.GetComponent<Renderer>().bounds;
            var mat = wall.GetComponent<Renderer>().sharedMaterial;
            var parent = Group(name + " (med dörr)");
            var oldMat = wallMat;
            wallMat = mat;

            float h = bounds.max.y;
            var holes = new[] { (a, b, holeH) };
            bool alongZ = bounds.size.z > bounds.size.x;
            foreach (var (p0, p1, y0, y1) in Pieces(alongZ ? bounds.min.z : bounds.min.x, alongZ ? bounds.max.z : bounds.max.x, h, holes))
            {
                // Bitarna under golvet (om väggen sticker ner) behåller väggens underkant
                float bottom = y0 == 0f ? bounds.min.y : y0;
                if (alongZ)
                    Box(parent, "Vägg", new Vector3(bounds.min.x, bottom, p0), new Vector3(bounds.max.x, y1, p1), wallMat);
                else
                    Box(parent, "Vägg", new Vector3(p0, bottom, bounds.min.z), new Vector3(p1, y1, bounds.max.z), wallMat);
            }

            wallMat = oldMat;
            Undo.DestroyObjectImmediate(wall);
        }
    }
}
