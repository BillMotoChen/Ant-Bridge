using System.Collections.Generic;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Where everything stands on the board. Matches the size of the 3D models.</summary>
    public static class BoardLayout
    {
        public const int SquadSize = 6;
        public const int VisibleSquads = 2; // squads that fit on a lane; the others wait outside the screen
        public const int VisiblePiles = 2;  // piles that fit on a food line; the others grow later
        public const float ShoreHeight = 0.86f;
        public const float GrassHeight = 0.9f;

        private const float TrayFloor = ShoreHeight + 0.3f;
        private const float BridgeTop = 1.2f;       // walking on top of the lying ants
        private const float BridgeAntHeight = 0.79f;
        private const float ColumnWidth = 2.98f;
        private const float SlotZ = -4.85f;
        private const float LaneZ = -8.05f;
        private const float SlotLaneBorder = -6.1f; // taps nearer than this belong to the lanes
        private const float ShoreEdge = -1f;
        private const float FirstIslandZ = 2.83f;
        private const float IslandStep = 5.62f;
        private const float IslandHalfDepth = 1.75f;
        private const float WaterGap = FirstIslandZ - IslandHalfDepth - ShoreEdge;
        private const float WalkSide = 0.3f;        // ants keep to one side, so the two directions do not collide

        private static readonly Vector3 DoorFront = new(2.1f, ShoreHeight, -3.45f);
        private static readonly Vector3 Door = new(3.15f, ShoreHeight, -3.5f);

        private static readonly Vector3 ExtraSlot = new(-3.05f, ShoreHeight, -2.4f); // the fourth slot, for the golden ants
        private const int SlotsInRow = 3;

        private static float ColumnX(int column) => (column - 1) * ColumnWidth;

        public const float HugeFoodSide = 1.35f; // ants walk around a huge food at this distance

        // Six things in two rows of three. 0-2 is the front row (closer to the camera).
        private static Vector3 InGroup(int index, float width, float depth) =>
            new((index % 3 - 1) * width, 0f, index < 3 ? -depth : depth);

        public static Vector3 SlotTray(int slot) => slot < SlotsInRow ? new Vector3(ColumnX(slot), ShoreHeight, SlotZ) : ExtraSlot;
        public static Vector3 LaneTray(int lane) => new(ColumnX(lane), ShoreHeight, LaneZ);
        public static Vector3 Island(int island) => new(0f, 0f, FirstIslandZ + island * IslandStep);

        public static Vector3 InSlot(int slot, int ant) =>
            SlotMiddle(slot) + InGroup(ant, 0.86f, 0.45f);

        private static Vector3 SlotMiddle(int slot)
        {
            Vector3 tray = SlotTray(slot);
            return new Vector3(tray.x, TrayFloor, tray.z - 0.2f);
        }

        /// <summary>The golden ants walk in from the left, outside the screen.</summary>
        public static Vector3 GoldenEntrance(int ant) => new Vector3(-8.5f, ShoreHeight, ExtraSlot.z - 0.2f) + InGroup(ant, 0.86f, 0.45f);

        public static Vector3 InLane(int lane, int place, int ant) =>
            new Vector3(ColumnX(lane), TrayFloor, -7.37f - place * 1.86f) + InGroup(ant, 0.86f, 0.45f);

        /// <summary>Little ant that shows the color of the next squad to come in.</summary>
        public static Vector3 NextAnt(int lane) => new(ColumnX(lane) + 0.5f, TrayFloor, -10.2f);
        public static Vector3 QueueBadge(int lane) => new(ColumnX(lane) + 1.05f, TrayFloor + 0.2f, -10.2f);

        /// <summary>How far down (z) the board can be seen, for squads that walk in from outside.</summary>
        public static float BottomEdge(Ray bottomRay) => OnPlane(bottomRay, TrayFloor).z;

        /// <summary>One of the six foods of a pile.</summary>
        public static Vector3 FoodPile(int island, int line, int lineCount, int pile, int pileCount, int food) =>
            Island(island) + InGroup(food, 0.8f, 0.38f) + new Vector3(FoodLineX(line, lineCount), GrassHeight,
                pileCount == 1 ? 0.37f : Mathf.Lerp(-0.85f, 0.9f, pile / (pileCount - 1f)));

        /// <summary>Where an ant of a lost squad stands: the middle of the island, between two food lines.</summary>
        public static Vector3 InLostSquad(int island, int ant) =>
            Island(island) + new Vector3(0f, GrassHeight, 0.4f) + InGroup(ant, 0.86f, 0.45f);

        public static Vector3 HelpSign(int island) => Island(island) + new Vector3(0f, GrassHeight, 0f);

        /// <summary>The queen waits on the left side of the shore. Her new house is on the right side of the last island.</summary>
        public static readonly Vector3 QueenStart = new(-3.3f, ShoreHeight, -2.4f);
        public static readonly Vector3 QueenPlan = new(-1.15f, ShoreHeight + 1.2f, -2.5f); // her speech bubble
        /// <summary>She steps aside when the golden ants need her place.</summary>
        public static readonly Vector3 QueenAside = new(-0.9f, ShoreHeight, -2.4f);
        public static readonly Vector3 QueenPlanAside = QueenPlan + QueenAside - QueenStart;
        public static Vector3 QueenHome(int island) => Island(island) + new Vector3(3.3f, GrassHeight, -0.45f);

        /// <summary>Adds the queen's way over the middle of all bridges to the door of her new house.</summary>
        public static void AddQueensWay(List<Vector3> path, int bridgeCount)
        {
            int first = path.Count;
            AddWayOut(path, bridgeCount);
            for (int i = first; i < path.Count; i++) path[i] += Vector3.right * WalkSide;
            Vector3 home = QueenHome(bridgeCount - 1);
            path.Add(home + new Vector3(-1.3f, 0f, -0.75f));
            path.Add(home + new Vector3(-0.25f, 0f, -0.8f));
        }

        /// <summary>Where a huge food stands: near the front, so its top stays below the level title.</summary>
        public static Vector3 HugeFood(int island, int line, int lineCount) =>
            Island(island) + new Vector3(FoodLineX(line, lineCount), GrassHeight, -0.4f);

        /// <summary>Where an ant of two squads (0-11) waits around a huge food, seen from its middle.</summary>
        public static Vector3 AroundHugeFood(int ant)
        {
            float angle = (ant + 0.5f) / (2 * SquadSize) * 2f * Mathf.PI;
            return new Vector3(Mathf.Sin(angle) * HugeFoodSide, 0f, -Mathf.Cos(angle) * 1.2f);
        }

        /// <summary>Where the same ant walks under the huge food: three next to each other, four rows, narrow enough for a bridge.</summary>
        public static Vector3 UnderHugeFood(int ant) => new((ant % 3 - 1) * 0.62f, 0f, (ant / 3 - 1.5f) * 0.66f);

        /// <summary>Sign that shows how many squads a huge food needs, and the little ant next to it.</summary>
        public static Vector3 NeededBadge(Vector3 hugeFood) => hugeFood + new Vector3(0.4f, 0.2f, -1.2f);
        public static Vector3 NeededAnt(Vector3 hugeFood) => hugeFood + new Vector3(-0.42f, 0f, -1.2f);

        /// <summary>Little food that shows what grows next, behind the food line.</summary>
        public static Vector3 NextFood(int island, int line, int lineCount) =>
            Island(island) + new Vector3(FoodLineX(line, lineCount) - 0.55f, GrassHeight, 2.1f);
        public static Vector3 FoodBadge(int island, int line, int lineCount) =>
            Island(island) + new Vector3(FoodLineX(line, lineCount) + 0.35f, GrassHeight, 2.1f);

        private static float FoodLineX(int line, int lineCount) =>
            lineCount == 1 ? 0f : Mathf.Lerp(-2.75f, 2.75f, line / (lineCount - 1f));

        /// <summary>Where the tutorial finger points: the middle of a squad.</summary>
        public static Vector3 LaneTapPoint(int lane) => new(ColumnX(lane), TrayFloor + 0.4f, -7.37f);
        public static Vector3 SlotTapPoint(int slot) => SlotMiddle(slot) + Vector3.up * 0.4f;

        // The land edge where a bridge starts.
        private static float NearEdge(int bridge) =>
            bridge == 0 ? ShoreEdge : FirstIslandZ + (bridge - 1) * IslandStep + IslandHalfDepth;

        private static float LandHeight(int bridge) => bridge == 0 ? ShoreHeight : GrassHeight;

        /// <summary>Ants 0-1 are the row closest to the shore.</summary>
        public static Vector3 InBridge(int bridge, int ant) =>
            new(ant % 2 == 0 ? -0.48f : 0.48f, BridgeAntHeight, NearEdge(bridge) - 0.42f + ant / 2 * 0.94f);

        public static Vector3 BridgeMarker(int bridge) => new(0f, 0.1f, NearEdge(bridge) + WaterGap * 0.5f);
        public static Vector3 RecallMarker(int bridge) => new(1.45f, 0.1f, NearEdge(bridge) + WaterGap * 0.5f);

        /// <summary>What a frog wants, next to it.</summary>
        public static Vector3 FrogWish(int bridge) => BridgeMarker(bridge) + new Vector3(1.6f, 0.4f, 0.6f);

        /// <summary>Where the ants stand to feed a frog.</summary>
        public static Vector3 FrogFront(int bridge, int ant) =>
            new((ant % 3 - 1) * 0.75f, LandHeight(bridge), NearEdge(bridge) - 0.5f - ant / 3 * 0.6f);
        public static Vector3 FrogMouth(int bridge) => BridgeMarker(bridge) + new Vector3(0f, 0.9f, -0.5f);

        /// <summary>Where the honey of a glued bridge lies.</summary>
        public static Vector3 Honey(int bridge) => new(0f, 0f, NearEdge(bridge));

        /// <summary>Adds the way from the shore over the bridges, ending on the far side of the last one.</summary>
        public static void AddWayOut(List<Vector3> path, int bridgeCount)
        {
            for (int i = 0; i < bridgeCount; i++)
            {
                path.Add(new Vector3(-WalkSide, LandHeight(i), NearEdge(i) - 1.5f));
                path.Add(new Vector3(-WalkSide, BridgeTop, NearEdge(i) - 0.6f));
                path.Add(new Vector3(-WalkSide, BridgeTop, NearEdge(i) + WaterGap));
                path.Add(new Vector3(-WalkSide, GrassHeight, NearEdge(i) + WaterGap + 0.35f));
            }
        }

        /// <summary>Adds the way back to the shore, starting on the far side of the last bridge.</summary>
        public static void AddWayBack(List<Vector3> path, int bridgeCount)
        {
            for (int i = bridgeCount - 1; i >= 0; i--)
            {
                path.Add(new Vector3(WalkSide, GrassHeight, NearEdge(i) + WaterGap + 0.35f));
                path.Add(new Vector3(WalkSide, BridgeTop, NearEdge(i) + WaterGap));
                path.Add(new Vector3(WalkSide, BridgeTop, NearEdge(i) - 0.6f));
                path.Add(new Vector3(WalkSide, LandHeight(i), NearEdge(i) - 1.5f));
            }
        }

        /// <summary>Adds the way over the ants that already lie in this bridge, to one ant's own spot.</summary>
        public static void AddWayIntoBridge(List<Vector3> path, int bridge, int ant)
        {
            Vector3 spot = InBridge(bridge, ant);
            path.Add(new Vector3(spot.x, LandHeight(bridge), NearEdge(bridge) - 1.5f));
            if (ant >= 2) path.Add(new Vector3(spot.x, BridgeTop, NearEdge(bridge) - 0.6f));
            if (ant >= 2) path.Add(new Vector3(spot.x, BridgeTop, spot.z - 0.3f));
            path.Add(spot);
        }

        public static void AddWayOutOfBridge(List<Vector3> path, int bridge, int ant)
        {
            Vector3 spot = InBridge(bridge, ant);
            if (ant >= 2) path.Add(new Vector3(spot.x, BridgeTop, spot.z - 0.3f));
            if (ant >= 2) path.Add(new Vector3(spot.x, BridgeTop, NearEdge(bridge) - 0.6f));
            path.Add(new Vector3(spot.x, LandHeight(bridge), NearEdge(bridge) - 1.5f));
        }

        /// <summary>The same way back for ants that walk as one block in the middle of the bridge.</summary>
        public static void AddWayBack(List<Vector3> path, int bridgeCount, Vector3 placeInBlock)
        {
            int first = path.Count;
            AddWayBack(path, bridgeCount);
            for (int i = first; i < path.Count; i++) path[i] += placeInBlock + Vector3.left * WalkSide;
        }

        public static void AddWayHome(List<Vector3> path)
        {
            path.Add(DoorFront);
            path.Add(Door);
        }

        /// <summary>Which column (lane or slot) was tapped. Returns false when the tap is not on a tray.</summary>
        public static bool TryGetTray(Ray ray, out int column, out bool isLane)
        {
            Vector3 point = OnPlane(ray, TrayFloor);
            column = Mathf.RoundToInt(point.x / ColumnWidth) + 1;
            isLane = point.z < SlotLaneBorder;
            return column is >= 0 and <= 2 && point.z > LaneZ - 2.2f && point.z < SlotZ + 1.6f;
        }

        public static bool IsOnExtraSlot(Ray ray)
        {
            Vector3 offset = OnPlane(ray, TrayFloor) - ExtraSlot;
            return Mathf.Abs(offset.x) < 1.4f && Mathf.Abs(offset.z) < 1.05f;
        }

        public static bool IsNear(Ray ray, Vector3 target, float radius)
        {
            Vector3 point = OnPlane(ray, target.y);
            return (point - target).sqrMagnitude < radius * radius;
        }

        private static Vector3 OnPlane(Ray ray, float height) =>
            ray.GetPoint((height - ray.origin.y) / ray.direction.y);
    }
}
