using System;
using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;

namespace AntBridge
{
    /// <summary>
    /// Builds a level from its data, turns taps into moves and shows what the rules decide.
    /// The rules change at once; every squad then acts out its own list of steps, so the player never has to wait.
    /// </summary>
    public class LevelBoard : MonoBehaviour
    {
        private const float MarkerRadius = 0.95f;
        private const float RecallRadius = 0.65f;
        private const float PulseSpeed = 5f;
        private const float PulseSize = 0.08f;
        private const float PickUpDistance = 0.45f;
        private const float EntranceDistance = 1.5f; // how far below the screen new squads start

        // One squad on screen.
        private class SquadView
        {
            public readonly Ant[] Ants = new Ant[BoardLayout.SquadSize];
            public readonly Queue<IEnumerator> Steps = new();
            public bool IsActing;
        }

        // One bridge on screen.
        private class BridgeView
        {
            public Transform Marker, RecallMarker;
            public bool IsReady;         // ants are lying down, others may cross
            public bool IsClear = true;  // no ants of an earlier bridge are left here
            public int Crossing;         // ants that still need this bridge
            public bool RecallRequested; // recall as soon as nobody needs it
        }

        // The squads of one lane that are still outside the screen.
        private class LaneQueue
        {
            public QueueBadge Badge;
            public Ant NextAnt;
            public AntType NextType;
        }

        [SerializeField] private BoardSettings settings;
        [SerializeField] private TapArea tapArea;
        [SerializeField] private Camera boardCamera;
        [SerializeField] private Transform house;

        [Header("Prefabs")]
        [SerializeField] private GameObject slotTray;
        [SerializeField] private GameObject laneTray;
        [SerializeField] private GameObject island;
        [SerializeField] private GameObject bridgeMarker;
        [SerializeField] private GameObject recallMarker;
        [SerializeField] private QueueBadge queueBadge;

        private readonly Dictionary<Squad, SquadView> squads = new();
        private readonly Dictionary<int, GameObject[]> piles = new();
        private readonly List<Transform> slotTrays = new();
        private readonly List<BridgeView> bridges = new();
        private readonly List<LaneQueue> queues = new();
        private readonly List<Vector3> path = new();
        private SquadView[] slotUsers = Array.Empty<SquadView>(); // squads still standing in a slot
        private readonly Stack<BoardRules> history = new(); // states before each move
        private LevelData level;
        private PrefabPool pool;
        private BoardRules rules;
        private Squad selected;
        private Vector3 markerScale;
        private int deliveredFood, totalFood;

        /// <summary>Delivered food, total food.</summary>
        public event Action<int, int> FoodDelivered;
        public event Action LevelCompleted;
        public event Action<bool> UndoAvailableChanged;

        private void Awake()
        {
            pool = new PrefabPool(transform);
            markerScale = bridgeMarker.transform.localScale;
        }

        private void OnEnable() => tapArea.Tapped += OnTapped;
        private void OnDisable() => tapArea.Tapped -= OnTapped;

        /// <summary>Clears the board and sets up a level.</summary>
        public void Load(LevelData levelData)
        {
            level = levelData;
            history.Clear();
            Show(new BoardRules(level));
        }

        /// <summary>Takes back the last move.</summary>
        public void Undo()
        {
            if (history.Count == 0 || deliveredFood == totalFood) return;
            Show(history.Pop());
        }

        // Puts everything where it belongs in this state, without animation.
        private void Show(BoardRules state)
        {
            StopAllCoroutines();
            Tween.CompleteAll(onTarget: house);
            pool.ReleaseAll();
            squads.Clear();
            piles.Clear();
            slotTrays.Clear();
            queues.Clear();
            bridges.Clear();
            selected = null;
            rules = state;
            slotUsers = new SquadView[rules.SlotCount];

            for (int i = 0; i < rules.SlotCount; i++) slotTrays.Add(Spawn(slotTray, BoardLayout.SlotTray(i)));
            for (int i = 0; i < level.Lanes.Count; i++)
            {
                Spawn(laneTray, BoardLayout.LaneTray(i));
                for (int j = 0; j < VisibleSquads(i); j++) SpawnInLane(rules.SquadInLane(i, j), i, j, 0f);
                queues.Add(new LaneQueue { Badge = SpawnMarker(queueBadge.gameObject, BoardLayout.QueueBadge(i)).GetComponent<QueueBadge>() });
                RefreshQueue(i);
            }

            for (int i = 0; i < rules.SlotCount; i++)
                if (rules.SquadInSlot(i) != null) slotUsers[i] = SpawnInSlot(rules.SquadInSlot(i), i);

            deliveredFood = totalFood = 0; // counted while the islands are filled
            for (int i = 0; i < level.Islands.Count; i++) SpawnIsland(level.Islands[i], i);
            for (int i = 0; i < rules.BridgeCount; i++)
            {
                bool isBuilt = rules.SquadInBridge(i) != null;
                if (isBuilt) SpawnInBridge(rules.SquadInBridge(i), i);
                bridges.Add(new BridgeView
                {
                    IsReady = isBuilt,
                    IsClear = !isBuilt,
                    Marker = SpawnMarker(bridgeMarker, BoardLayout.BridgeMarker(i)),
                    RecallMarker = SpawnMarker(recallMarker, BoardLayout.RecallMarker(i))
                });
            }

            RefreshMarkers();
            FoodDelivered?.Invoke(deliveredFood, totalFood);
            UndoAvailableChanged?.Invoke(history.Count > 0);
        }

        private Transform Spawn(GameObject prefab, Vector3 position) =>
            pool.Get(prefab, position, prefab.transform.rotation).transform;

        // Markers face the camera and sit a little closer to it, so nothing on the board covers them.
        private Transform SpawnMarker(GameObject prefab, Vector3 position)
        {
            Transform view = boardCamera.transform;
            return pool.Get(prefab, position - view.forward * 1.5f, view.rotation).transform;
        }

        private SquadView SpawnInLane(Squad squad, int lane, int place, float offsetZ)
        {
            SquadView view = AddSquad(squad);
            for (int i = 0; i < view.Ants.Length; i++)
                view.Ants[i] = SpawnAnt(squad.Type, BoardLayout.InLane(lane, place, i) + Vector3.forward * offsetZ, settings.standScale);
            return view;
        }

        // A squad that was waiting outside starts just below the screen and then walks to its place.
        private SquadView SpawnBelowScreen(Squad squad, int lane, int place)
        {
            float bottom = BoardLayout.BottomEdge(boardCamera.ScreenPointToRay(new Vector3(boardCamera.pixelWidth * 0.5f, 0f)));
            float offset = Mathf.Min(0f, bottom - EntranceDistance - BoardLayout.InLane(lane, place, 0).z);
            return SpawnInLane(squad, lane, place, offset);
        }

        private int VisibleSquads(int lane) => Mathf.Min(rules.SquadsInLane(lane), BoardLayout.VisibleSquads);

        private void RefreshQueue(int lane)
        {
            LaneQueue queue = queues[lane];
            int waiting = rules.SquadsInLane(lane) - BoardLayout.VisibleSquads;
            queue.Badge.gameObject.SetActive(waiting > 0);
            if (waiting > 0) queue.Badge.SetCount(waiting);

            AntType next = waiting > 0 ? rules.SquadInLane(lane, BoardLayout.VisibleSquads).Type : null;
            if (next == queue.NextType) return;
            if (queue.NextAnt != null) pool.Release(queue.NextAnt.gameObject);
            queue.NextType = next;
            queue.NextAnt = next != null ? SpawnAnt(next, BoardLayout.NextAnt(lane), settings.nextAntScale) : null;
        }

        private SquadView SpawnInSlot(Squad squad, int slot)
        {
            SquadView view = AddSquad(squad);
            for (int i = 0; i < view.Ants.Length; i++) view.Ants[i] = SpawnAnt(squad.Type, BoardLayout.InSlot(slot, i), settings.standScale);
            return view;
        }

        private void SpawnInBridge(Squad squad, int bridge)
        {
            SquadView view = AddSquad(squad);
            for (int i = 0; i < view.Ants.Length; i++)
            {
                view.Ants[i] = SpawnAnt(squad.Type, BoardLayout.InBridge(bridge, i), settings.standScale);
                view.Ants[i].LieDownAtOnce();
            }
        }

        private SquadView AddSquad(Squad squad)
        {
            var view = new SquadView();
            squads.Add(squad, view);
            return view;
        }

        private Ant SpawnAnt(AntType type, Vector3 position, float size)
        {
            Ant ant = pool.Get(type.AntPrefab.gameObject, position, Quaternion.identity).GetComponent<Ant>();
            ant.Setup(settings, position, size);
            return ant;
        }

        private void SpawnIsland(LevelData.Island data, int index)
        {
            Vector3 center = BoardLayout.Island(index);
            Spawn(island, center);
            if (data.decoration != null) Spawn(data.decoration, center);

            for (int line = 0; line < data.foodLines.Count; line++)
            {
                List<AntType> types = data.foodLines[line].piles;
                for (int pile = 0; pile < types.Count; pile++)
                {
                    totalFood += BoardLayout.SquadSize;
                    if (rules.IsPileTaken(index, line, pile))
                    {
                        deliveredFood += BoardLayout.SquadSize;
                        continue;
                    }

                    var foods = new GameObject[BoardLayout.SquadSize];
                    for (int i = 0; i < foods.Length; i++)
                    {
                        Vector3 position = BoardLayout.FoodPile(index, line, data.foodLines.Count, pile, types.Count, i);
                        foods[i] = Spawn(types[pile].FoodPrefab, position + Vector3.up * types[pile].FoodHalfHeight).gameObject;
                    }

                    piles.Add(PileKey(index, line, pile), foods);
                }
            }
        }

        private static int PileKey(int island, int line, int pile) => island * 10000 + line * 100 + pile;

        // ---------- Tutorial and undo ----------

        // Each move is one step, so undo also takes the tutorial back one step.
        private LevelData.TutorialStep CurrentStep =>
            history.Count < level.Tutorial.Count ? level.Tutorial[history.Count] : null;

        private bool IsAllowed(LevelData.TapTarget target, int index)
        {
            LevelData.TutorialStep step = CurrentStep;
            return step == null || (step.target == target && step.index == index);
        }

        /// <summary>Where the tutorial finger should point. False when there is nothing to tap right now.</summary>
        public bool TryGetTutorialPoint(out Vector3 point)
        {
            point = default;
            LevelData.TutorialStep step = rules != null && !rules.IsWon ? CurrentStep : null;
            if (step == null) return false;

            switch (step.target)
            {
                case LevelData.TapTarget.Lane:
                    point = BoardLayout.LaneTapPoint(step.index);
                    return rules.SquadsInLane(step.index) > 0 && FindFreeSlot() >= 0;
                case LevelData.TapTarget.RecallButton:
                    BridgeView bridge = bridges[step.index];
                    point = bridge.RecallMarker.position;
                    return bridge.RecallMarker.gameObject.activeSelf && !bridge.RecallRequested;
                default:
                    int builder = FindBuilderSlot();
                    bool isChosen = builder >= 0 && rules.SquadInSlot(builder).Type == step.squad;
                    point = isChosen ? bridges[step.index].Marker.position : BoardLayout.SlotTapPoint(FindSlotOf(step.squad));
                    return true;
            }
        }

        private int FindSlotOf(AntType type)
        {
            for (int i = 0; i < rules.SlotCount; i++)
                if (rules.SquadInSlot(i) != null && rules.SquadInSlot(i).Type == type) return i;
            return 0;
        }

        // Call right before a move changes the rules.
        private void Remember()
        {
            history.Push(new BoardRules(rules));
            UndoAvailableChanged?.Invoke(true);
        }

        // ---------- Taps ----------

        private void OnTapped(Vector2 screenPoint)
        {
            if (rules == null || rules.IsWon) return;

            Ray ray = boardCamera.ScreenPointToRay(screenPoint);
            for (int i = 0; i < bridges.Count; i++)
            {
                if (bridges[i].Marker.gameObject.activeSelf && BoardLayout.IsNear(ray, bridges[i].Marker.position, MarkerRadius))
                {
                    TryBuild(i);
                    return;
                }

                if (bridges[i].RecallMarker.gameObject.activeSelf && BoardLayout.IsNear(ray, bridges[i].RecallMarker.position, RecallRadius))
                {
                    RequestRecall(i);
                    return;
                }
            }

            if (!BoardLayout.TryGetTray(ray, out int column, out bool isLane)) return;
            if (isLane) TryDispatch(column);
            else TrySelect(column);
        }

        private void TryDispatch(int lane)
        {
            if (lane >= rules.LaneCount || rules.SquadsInLane(lane) == 0 || !IsAllowed(LevelData.TapTarget.Lane, lane)) return;

            int slot = FindFreeSlot();
            if (slot < 0)
            {
                ShakeSlots();
                return;
            }

            SquadView squad = squads[rules.SquadInLane(lane, 0)];
            Remember();
            rules.Dispatch(lane, slot);
            slotUsers[slot] = squad;
            Act(squad, WalkToSlot(squad, slot));
            for (int place = 0; place < VisibleSquads(lane); place++)
            {
                Squad next = rules.SquadInLane(lane, place);
                if (!squads.TryGetValue(next, out SquadView view)) view = SpawnBelowScreen(next, lane, place);
                Act(view, WalkToLanePlace(view, lane, place));
            }

            RefreshQueue(lane);

            ShowResult();
        }

        private void TrySelect(int slot)
        {
            if (slot >= rules.SlotCount || rules.SquadInSlot(slot) == null) return;
            Squad squad = rules.SquadInSlot(slot);
            if (CurrentStep != null && CurrentStep.squad != squad.Type) return;
            Select(squad == selected ? null : squad);
        }

        private void TryBuild(int bridge)
        {
            if (!IsAllowed(LevelData.TapTarget.BridgeSite, bridge)) return;
            int slot = FindBuilderSlot();
            if (slot < 0 || !rules.CanBuild(slot, bridge))
            {
                ShakeSlots();
                return;
            }

            SquadView squad = squads[rules.SquadInSlot(slot)];
            Select(null);
            Remember();
            rules.Build(slot, bridge);
            ReserveBridges(bridge);
            Act(squad, BecomeBridge(squad, bridge));
            ShowResult();
        }

        // The selected squad, or the only one waiting. With several waiting, the player has to choose.
        private int FindBuilderSlot()
        {
            int found = -1, count = 0;
            for (int i = 0; i < rules.SlotCount; i++)
            {
                Squad squad = rules.SquadInSlot(i);
                if (squad == null) continue;
                if (squad == selected) return i;
                found = i;
                count++;
            }

            return count == 1 ? found : -1;
        }

        private void RequestRecall(int bridge)
        {
            if (!IsAllowed(LevelData.TapTarget.RecallButton, bridge)) return;
            if (FindFreeSlot() < 0) ShakeSlots();
            else bridges[bridge].RecallRequested = true;
        }

        private void Recall(int bridge)
        {
            bridges[bridge].RecallRequested = false;
            int slot = FindFreeSlot();
            if (slot < 0 || !rules.CanRecall(bridge, slot))
            {
                ShakeSlots();
                return;
            }

            SquadView squad = squads[rules.SquadInBridge(bridge)];
            Remember();
            rules.Recall(bridge, slot);
            bridges[bridge].IsReady = false;
            bridges[bridge].IsClear = false;
            slotUsers[slot] = squad;
            ReserveBridges(bridge);
            Act(squad, LeaveBridge(squad, bridge, slot));
            ShowResult();
        }

        // Prefers a slot nobody is standing in anymore. A squad may still be there, about to leave.
        private int FindFreeSlot()
        {
            int free = -1;
            for (int i = 0; i < rules.SlotCount; i++)
            {
                if (rules.SquadInSlot(i) != null) continue;
                if (slotUsers[i] == null) return i;
                if (free < 0) free = i;
            }

            return free;
        }

        private void Select(Squad squad)
        {
            if (selected != null) SetHopping(squads[selected], false);
            selected = squad;
            if (selected != null) SetHopping(squads[selected], true);
        }

        private static void SetHopping(SquadView squad, bool isHopping)
        {
            foreach (Ant ant in squad.Ants) ant.IsSelected = isHopping;
        }

        private void ShakeSlots()
        {
            foreach (Transform tray in slotTrays)
            {
                Tween.CompleteAll(onTarget: tray);
                Tween.ShakeLocalPosition(tray, settings.notAllowed);
            }
        }

        // ---------- Showing the result of a move ----------

        private void ShowResult()
        {
            foreach (Haul haul in rules.Hauls)
            {
                if (haul.Squad == selected) Select(null);
                ReserveBridges(haul.Island + 1);
                SquadView squad = squads[haul.Squad];
                Act(squad, CarryHome(squad, haul));
            }

            RefreshMarkers();
        }

        private void RefreshMarkers()
        {
            for (int i = 0; i < bridges.Count; i++)
            {
                bool isBuilt = rules.SquadInBridge(i) != null;
                bridges[i].Marker.gameObject.SetActive(!isBuilt && rules.CanReachBridge(i));
                bridges[i].RecallMarker.gameObject.SetActive(isBuilt && bridges[i].IsReady && rules.CanReachBridge(i) && !rules.IsWon);
            }
        }

        private void Update()
        {
            if (rules == null) return;

            // The marker calls for attention while a squad is waiting to be used.
            bool isWaiting = false;
            for (int i = 0; i < rules.SlotCount; i++) isWaiting |= rules.SquadInSlot(i) != null;
            float pulse = isWaiting ? 1f + Mathf.Sin(Time.time * PulseSpeed) * PulseSize : 1f;

            for (int i = 0; i < bridges.Count; i++)
            {
                bridges[i].Marker.localScale = markerScale * pulse;
                if (bridges[i].RecallRequested && bridges[i].IsReady && bridges[i].Crossing == 0) Recall(i);
            }
        }

        // Bridges in use cannot be recalled until every ant that needs them has crossed.
        private void ReserveBridges(int count)
        {
            for (int i = 0; i < count; i++) bridges[i].Crossing += BoardLayout.SquadSize;
        }

        private void FinishCrossing(int count)
        {
            for (int i = 0; i < count; i++) bridges[i].Crossing--;
        }

        // A squad finishes one step before it starts the next one.
        private void Act(SquadView squad, IEnumerator step)
        {
            squad.Steps.Enqueue(step);
            if (!squad.IsActing) StartCoroutine(RunSteps(squad));
        }

        private IEnumerator RunSteps(SquadView squad)
        {
            squad.IsActing = true;
            while (squad.Steps.Count > 0) yield return squad.Steps.Dequeue();
            squad.IsActing = false;
        }

        private IEnumerator WalkToLanePlace(SquadView squad, int lane, int place)
        {
            for (int i = 0; i < squad.Ants.Length; i++) WalkTo(squad.Ants[i], BoardLayout.InLane(lane, place, i), 0f);
            yield return WaitForArrival(squad);
        }

        private IEnumerator WalkToSlot(SquadView squad, int slot)
        {
            for (int i = 0; i < squad.Ants.Length; i++) WalkTo(squad.Ants[i], BoardLayout.InSlot(slot, i), 0f);
            yield return WaitForArrival(squad);
        }

        private void WalkTo(Ant ant, Vector3 position, float delay)
        {
            path.Clear();
            path.Add(position);
            ant.Walk(path, delay);
        }

        private static IEnumerator WaitForArrival(SquadView squad)
        {
            foreach (Ant ant in squad.Ants)
                while (ant.IsWalking) yield return null;
        }

        private IEnumerator WaitForBridges(int count)
        {
            for (int i = 0; i < count; i++)
                while (!bridges[i].IsReady) yield return null;
        }

        private void LeaveSlot(SquadView squad)
        {
            for (int i = 0; i < slotUsers.Length; i++)
                if (slotUsers[i] == squad) slotUsers[i] = null;
        }

        private IEnumerator BecomeBridge(SquadView squad, int bridge)
        {
            yield return WaitForBridges(bridge);
            while (!bridges[bridge].IsClear) yield return null;

            LeaveSlot(squad);
            for (int i = 0; i < squad.Ants.Length; i++)
            {
                path.Clear();
                BoardLayout.AddWayOut(path, bridge);
                BoardLayout.AddWayIntoBridge(path, bridge, i);
                squad.Ants[i].Walk(path, i * settings.antInterval);
            }

            foreach (Ant ant in squad.Ants)
            {
                while (ant.IsWalking) yield return null;
                ant.LieDown();
                FinishCrossing(bridge);
            }

            bridges[bridge].IsReady = true;
            RefreshMarkers();
        }

        private IEnumerator LeaveBridge(SquadView squad, int bridge, int slot)
        {
            // The far end gets up first, so nobody is left alone in the water.
            for (int i = 0; i < squad.Ants.Length; i++)
            {
                path.Clear();
                BoardLayout.AddWayOutOfBridge(path, bridge, i);
                BoardLayout.AddWayBack(path, bridge);
                squad.Ants[i].Walk(path, (squad.Ants.Length - 1 - i) * settings.antInterval);
            }

            yield return WaitForArrival(squad);
            for (int i = 0; i < squad.Ants.Length; i++) FinishCrossing(bridge);
            bridges[bridge].IsClear = true;
            yield return WalkToSlot(squad, slot);
        }

        private IEnumerator CarryHome(SquadView squad, Haul haul)
        {
            yield return WaitForBridges(haul.Island + 1);

            LeaveSlot(squad);
            GameObject[] foods = piles[PileKey(haul.Island, haul.Line, haul.Pile)];
            for (int i = 0; i < squad.Ants.Length; i++) StartCoroutine(CarryOne(squad.Ants[i], foods[i], haul.Island + 1, i));
        }

        private IEnumerator CarryOne(Ant ant, GameObject food, int bridgeCount, int order)
        {
            path.Clear();
            BoardLayout.AddWayOut(path, bridgeCount);
            Vector3 foodPosition = food.transform.position;
            path.Add(new Vector3(foodPosition.x, BoardLayout.GrassHeight, foodPosition.z - PickUpDistance));
            ant.Walk(path, order * settings.antInterval);
            while (ant.IsWalking) yield return null;

            ant.PickUp(food.transform);
            path.Clear();
            BoardLayout.AddWayBack(path, bridgeCount);
            ant.Walk(path, settings.pickUp.duration);
            while (ant.IsWalking) yield return null;
            FinishCrossing(bridgeCount);

            path.Clear();
            BoardLayout.AddWayHome(path);
            ant.Walk(path, 0f);
            while (ant.IsWalking) yield return null;

            ant.Shrink();
            while (!ant.IsGone) yield return null;
            pool.Release(food);
            pool.Release(ant.gameObject);
            Tween.CompleteAll(onTarget: house);
            Tween.PunchScale(house, settings.houseBounce);

            deliveredFood++;
            FoodDelivered?.Invoke(deliveredFood, totalFood);
            if (deliveredFood < totalFood) yield break;

            yield return new WaitForSeconds(settings.winDelay);
            LevelCompleted?.Invoke();
        }
    }
}
