using System.Linq;
using PixelAdventure.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace PixelAdventure.Editor
{
    public static partial class TrollLevelBuilder
    {
        private static GameObject Extract(string name, Transform parent, BoundsInt bounds, params Tilemap[] sources)
        {
            var go = Child(name, parent); go.transform.position = sources[0].CellToWorld(bounds.position);
            go.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 0);
            foreach (Tilemap source in sources)
            {
                Tilemap copy = Map(source.name + " - moved tiles", go.transform);
                copy.transform.localPosition = source.CellToWorld(bounds.position) - go.transform.position;
                copy.tileAnchor = source.tileAnchor;
                copy.GetComponent<TilemapRenderer>().sortingOrder = source.GetComponent<TilemapRenderer>().sortingOrder + 1;
                foreach (Vector3Int cell in bounds.allPositionsWithin)
                {
                    TileBase tile = source.GetTile(cell);
                    if (tile == null) continue;
                    Vector3Int local = cell - bounds.position;
                    copy.SetTile(local, tile);
                    copy.SetTileFlags(local, TileFlags.None);
                    copy.SetTransformMatrix(local, source.GetTransformMatrix(cell));
                    copy.SetColor(local, source.GetColor(cell));
                    source.SetTile(cell, null);
                }
            }
            return go;
        }

        private static void AddGreenTraps(Scene scene)
        {
            if (Root(scene, "Troll Traps") != null) return;
            Transform traps = new GameObject("Troll Traps").transform;
            Camera camera = Find<Camera>(scene).Single();
            Tilemap terrain = Find<Tilemap>(scene).Single(map => map.name == "Terrain");
            Tilemap brick = Find<Tilemap>(scene).Single(map => map.name == "Blocks and Brick");
            var retreat = Extract("01 - San ne chan", traps, new BoundsInt(5, -14, 0, 3, 2, 1), terrain, brick);
            Vector2 first = retreat.transform.position;
            float top = terrain.CellToWorld(new Vector3Int(5, -12, 0)).y;
            ConfigureTrap(retreat, traps, first + Vector2.right * Cell * 2,
                new Rect(first.x - 0.02f, top + 0.02f, Cell * 3 + 0.04f, 0.3f), camera,
                "The landing warns, retreats two tiles, then returns once. Bait it from the fixed step and wait for it to settle.", descend: true);
            GameObject head = Hazard(traps, "01 - Rock Head below abandoned landing", new Vector2(first.x + Cell * 1.2f, top - 0.3f), "Traps/Rock Head/Idle.png", 0.115f);
            head.transform.localScale = Vector3.one * 0.6f;
            head.GetComponent<CircleCollider2D>().radius = 0.18f;

            var bridge = Extract("02 - Cau gach gia", traps, new BoundsInt(24, -10, 0, 1, 2, 1), brick);
            Vector2 gap = bridge.transform.position;
            float bridgeTop = brick.CellToWorld(new Vector3Int(24, -8, 0)).y;
            ConfigureTrap(bridge, traps, gap, new Rect(gap.x - 0.035f, bridgeTop + 0.015f, Cell + 0.07f, 0.25f), camera,
                "The central brick column vanishes on the first footfall. The left and right bridge ends remain solid.", disappear: true, grounded: true);
            GameObject secondHead = Hazard(traps, "02 - Rock Head under false bridge", new Vector2(gap.x + Cell * 0.5f, -2.19f), "Traps/Rock Head/Idle.png", 0.15f);
            secondHead.transform.localScale = Vector3.one * 0.8f;
            secondHead.GetComponent<CircleCollider2D>().radius = 0.18f;
        }

        private static void AddPinkTraps(Scene scene)
        {
            if (Root(scene, "Troll Traps") != null) return;
            Transform traps = new GameObject("Troll Traps").transform;
            Camera camera = Find<Camera>(scene).Single();
            Tilemap terrain = Find<Tilemap>(scene).Single(map => map.name == "Terrain");
            GameObject pusher = Chunk("01 - Khoi dat tho ra", traps, new Vector2(4.86f, -2.12f), "Orange", 3, 2);
            ConfigureTrap(pusher, traps, new Vector2(4.22f, -2.12f), new Rect(4.16f, -2.12f, 0.48f, 0.44f), camera,
                "A hidden wall slab shoots left as the player approaches the right-hand steps. It retracts after one use.",
                returnHome: true, impulse: new Vector2(-2.8f, -0.3f));
            GameObject lift = Extract("02 - San hat tung", traps, new BoundsInt(20, -15, 0, 2, 1, 1), terrain);
            Vector2 start = lift.transform.position;
            float top = terrain.CellToWorld(new Vector3Int(20, -14, 0)).y;
            ConfigureTrap(lift, traps, start + Vector2.up * Cell, new Rect(start.x, top, Cell * 2, 0.26f), camera,
                "This floor lifts one tile and launches a player actually standing on it. Trigger once, then use it safely after it settles.",
                grounded: true, returnHome: true, impulse: new Vector2(0.2f, 3.9f));
            Pendulum(traps, "02 - Ball above rising floor", new Vector2(start.x + Cell, -1.45f), 0.45f, 18, 2.2f);
        }

        private static GameObject Pendulum(Transform parent, string name, Vector2 anchor, float length, float angle, float period)
        {
            GameObject pivot = Child(name, parent); pivot.transform.position = anchor;
            Rigidbody2D body = pivot.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            SpriteRenderer block = Sprite("Anchor block", pivot.transform, anchor, "Terrain/Terrain (16x16) 1.png");
            block.sprite = T("Wood Block 13-01").sprite;
            for (float distance = 0.07f; distance < length - 0.04f; distance += 0.07f)
                Sprite("Chain", pivot.transform, anchor + Vector2.down * distance, "Traps/Spiked Ball/Chain.png", 4);
            Hazard(pivot.transform, "Spiked Ball", anchor + Vector2.down * length, "Traps/Spiked Ball/Spiked Ball.png", 0.105f);
            var motion = pivot.AddComponent<TrollHazardMotion>();
            Set(motion, data => { data.FindProperty("motion").enumValueIndex = 1; Ref(data, "body", body);
                data.FindProperty("maxAngle").floatValue = angle; data.FindProperty("period").floatValue = period; });
            return pivot;
        }
    }
}
