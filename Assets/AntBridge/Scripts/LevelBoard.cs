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
            public bool IsHidden; // wears boxes
        }

        // One bridge on screen.
        private class BridgeView
        {
            public Transform Marker, RecallMarker, LockMarker;
            public bool HasHoney;        // the honey is on screen
            public bool IsReady;         // ants are lying down, others may cross
            public bool IsClear = true;  // no ants of an earlier bridge are left here
            public Frog Frog;            // sits here until it is fed
            public GameObject FrogWish, FrogWishFood;
            public int FrogMeals;        // foods it has eaten
            public int Crossing;         // ants that still need this bridge
            public bool RecallRequested; // recall as soon as nobody needs it
        }

        // The squads of one lane that are still outside the screen.
        private class LaneQueue
        {
            public QueueBadge Badge;
            public Ant NextAnt;
            public Ant NextLook; // the prefab of NextAnt
        }

        // One pile on screen.
        private class PileView
        {
            public readonly GameObject[] Foods; // one for huge food, otherwise one for each ant
            public int FoodLeft;                // not picked up yet
            public bool IsMoving;
            public GameObject NeededBadge, NeededAnt; // only for huge food
            public PileView(int foodCount)
            {
                Foods = new GameObject[foodCount];
                FoodLeft = foodCount;
            }
        }

        // A food line with more piles than fit on the island. When the front pile is gone,
        // the one behind it moves up and a new one grows at the back.
        private class RefillLine
        {
            public int Island, Line;
            public int Front;           // the pile that is at the front on screen
            public int NextToLeave;     // the pile whose squad may set off next
            public float NextLeaveTime; // gives the pile time to reach the front before that squad arrives
            public QueueBadge Badge;
            public GameObject NextFood;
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
        [Tooltip("Shown instead of the recall button on a bridge that sticks.")]
        [SerializeField] private GameObject lockMarker;
        [SerializeField] private GameObject honey;
        [SerializeField] private QueueBadge queueBadge;

        private readonly Dictionary<Squad, SquadView> squads = new();
        private readonly Dictionary<int, PileView> piles = new();
        private readonly List<RefillLine> refillLines = new();
        private readonly List<Transform> slotTrays = new();
        private readonly List<BridgeView> bridges = new();
        private readonly List<LaneQueue> queues = new();
        private readonly Dictionary<Squad, GameObject> helpSigns = new(); // one for each squad that is still lost
        private readonly List<Vector3> path = new();
        private SquadView[] slotUsers = Array.Empty<SquadView>(); // squads still standing in a slot
        private readonly Stack<BoardRules> history = new(); // states before each move
        private LevelData level;
        private PrefabPool pool;
        private BoardRules rules;
        private Squad selected;
        private Vector3 markerScale;
        private int deliveredFood, totalFood;
        private bool isStuck, isFinishing;
        private Coroutine stuckReport;
        private bool isTeachingGolden; // the finger shows what the golden ants are for
        private Ant queen; // only in levels where she moves
        private Transform queenHome;
        private QueenPlan queenPlan;

        /// <summary>Delivered food, total food.</summary>
        public event Action<int, int> FoodDelivered;
        public event Action LevelCompleted;
        /// <summary>No food can be reached anymore. Delivered food, total food.</summary>
        public event Action<int, int> Stuck;
        public event Action<bool> UndoAvailableChanged;
        public event Action<SoundId> SoundMade;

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
            isTeachingGolden = false;
            history.Clear();
            Show(new BoardRules(level));
        }

        /// <summary>The player has moved and not won yet, so leaving now means giving up.</summary>
        public bool IsInProgress => rules != null && !rules.IsWon && (history.Count > 0 || rules.HasGoldenSquad);

        public bool CanUndo => history.Count > 0 && !isFinishing;

        /// <summary>Takes back the last move.</summary>
        public void Undo()
        {
            if (!CanUndo) return;
            Show(history.Pop());
        }

        /// <summary>Once in a level, not during the tutorial, and not when the player would stay stuck anyway.</summary>
        public bool CanCallGoldenSquad
        {
            get
            {
                if (rules == null || rules.IsWon || rules.HasGoldenSquad || level.Tutorial.Count > 0) return false;
                if (!isStuck) return true;
                var helped = new BoardRules(rules);
                helped.AddGoldenSquad(settings.goldenAnt);
                return helped.CanStillCarry();
            }
        }

        /// <summary>A squad that can build any bridge walks in, with one more slot. Moves made before cannot be taken back.</summary>
        public void CallGoldenSquad(bool isFirstTime)
        {
            if (!CanCallGoldenSquad) return;
            if (stuckReport != null) StopCoroutine(stuckReport);
            isStuck = false;
            isTeachingGolden = isFirstTime;
            history.Clear();
            UndoAvailableChanged?.Invoke(false);

            rules.AddGoldenSquad(settings.goldenAnt);
            int slot = rules.SlotCount - 1;
            Transform tray = Spawn(slotTray, BoardLayout.SlotTray(slot));
            slotTrays.Add(tray);
            Tween.Scale(tray, new TweenSettings<Vector3>(Vector3.zero, tray.localScale, settings.trayAppear));

            Squad squad = rules.SquadInSlot(slot);
            SquadView view = AddSquad(squad);
            for (int i = 0; i < view.Ants.Length; i++) view.Ants[i] = SpawnAnt(settings.goldenAnt.AntPrefab, BoardLayout.GoldenEntrance(i), settings.standScale);
            Array.Resize(ref slotUsers, rules.SlotCount);
            slotUsers[slot] = view;
            Act(view, WalkToSlot(view, slot));
            Select(squad); // the next tap on a bridge uses it
            SoundMade?.Invoke(SoundId.Rescue);

            if (queen == null) return;
            WalkTo(queen, BoardLayout.QueenAside, 0f);
            PlaceMarker(queenPlan.transform, BoardLayout.QueenPlanAside);
        }

        // Puts everything where it belongs in this state, without animation.
        private void Show(BoardRules state)
        {
            StopAllCoroutines();
            Tween.CompleteAll(onTarget: house);
            pool.ReleaseAll();
            squads.Clear();
            piles.Clear();
            refillLines.Clear();
            slotTrays.Clear();
            queues.Clear();
            bridges.Clear();
            helpSigns.Clear();
            selected = null;
            isStuck = isFinishing = false;
            stuckReport = null;
            queen = null;
            queenPlan = null;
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
                    RecallMarker = SpawnMarker(recallMarker, BoardLayout.RecallMarker(i)),
                    LockMarker = SpawnMarker(lockMarker, BoardLayout.RecallMarker(i))
                });
                if (rules.IsGlued(i)) SpawnHoney(i);
                if (rules.FrogFood(i) != null) SpawnFrog(i);
            }

            if (level.QueenMoves)
            {
                queen = SpawnAnt(settings.queen, rules.HasGoldenSquad ? BoardLayout.QueenAside : BoardLayout.QueenStart, settings.queenScale);
                queenHome = Spawn(settings.queenHome, BoardLayout.QueenHome(rules.BridgeCount - 1));
                queenPlan = SpawnMarker(settings.queenPlan.gameObject, rules.HasGoldenSquad ? BoardLayout.QueenPlanAside : BoardLayout.QueenPlan).GetComponent<QueenPlan>();
            }

            RefreshMarkers();
            ReportProgress(false);
            UndoAvailableChanged?.Invoke(history.Count > 0);
        }

        private Transform Spawn(GameObject prefab, Vector3 position) =>
            pool.Get(prefab, position, prefab.transform.rotation).transform;

        // Markers face the camera and sit a little closer to it, so nothing on the board covers them.
        private Transform SpawnMarker(GameObject prefab, Vector3 position)
        {
            Transform marker = pool.Get(prefab, position, boardCamera.transform.rotation).transform;
            PlaceMarker(marker, position);
            return marker;
        }

        private void PlaceMarker(Transform marker, Vector3 position) => marker.position = position - boardCamera.transform.forward * 1.5f;

        private SquadView SpawnInLane(Squad squad, int lane, int place, float offsetZ)
        {
            SquadView view = AddSquad(squad);
            view.IsHidden = IsHidden(squad, place);
            for (int i = 0; i < view.Ants.Length; i++)
                view.Ants[i] = SpawnAnt(LookInLane(squad, place), BoardLayout.InLane(lane, place, i) + Vector3.forward * offsetZ, settings.standScale);
            return view;
        }

        // A squad that was waiting outside starts just below the screen and then walks to its place.
        private SquadView SpawnBelowScreen(Squad squad, int lane, int place)
        {
            float bottom = BoardLayout.BottomEdge(boardCamera.ScreenPointToRay(new Vector3(boardCamera.pixelWidth * 0.5f, 0f)));
            float offset = Mathf.Min(0f, bottom - EntranceDistance - BoardLayout.InLane(lane, place, 0).z);
            return SpawnInLane(squad, lane, place, offset);
        }

        private static bool IsHidden(Squad squad, int place) => squad.IsMystery && place > 0;
        private Ant LookInLane(Squad squad, int place) => IsHidden(squad, place) ? settings.mysteryAnt : squad.Type.AntPrefab;

        private int VisibleSquads(int lane) => Mathf.Min(rules.SquadsInLane(lane), BoardLayout.VisibleSquads);

        private void RefreshQueue(int lane)
        {
            LaneQueue queue = queues[lane];
            int waiting = rules.SquadsInLane(lane) - BoardLayout.VisibleSquads;
            queue.Badge.gameObject.SetActive(waiting > 0);
            if (waiting > 0) queue.Badge.SetCount(waiting);

            Ant next = waiting > 0 ? LookInLane(rules.SquadInLane(lane, BoardLayout.VisibleSquads), BoardLayout.VisibleSquads) : null;
            if (next == queue.NextLook) return;
            if (queue.NextAnt != null) pool.Release(queue.NextAnt.gameObject);
            queue.NextLook = next;
            queue.NextAnt = next != null ? SpawnAnt(next, BoardLayout.NextAnt(lane), settings.nextAntScale) : null;
        }

        private SquadView SpawnInSlot(Squad squad, int slot)
        {
            SquadView view = AddSquad(squad);
            for (int i = 0; i < view.Ants.Length; i++) view.Ants[i] = SpawnAnt(squad.Type.AntPrefab, BoardLayout.InSlot(slot, i), settings.standScale);
            return view;
        }

        private void SpawnInBridge(Squad squad, int bridge)
        {
            SquadView view = AddSquad(squad);
            for (int i = 0; i < view.Ants.Length; i++)
            {
                view.Ants[i] = SpawnAnt(squad.Type.AntPrefab, BoardLayout.InBridge(bridge, i), settings.standScale);
                view.Ants[i].LieDownAtOnce();
            }
        }

        private SquadView AddSquad(Squad squad)
        {
            var view = new SquadView();
            squads.Add(squad, view);
            return view;
        }

        private Ant SpawnAnt(Ant prefab, Vector3 position, float size)
        {
            Ant ant = pool.Get(prefab.gameObject, position, Quaternion.identity).GetComponent<Ant>();
            ant.Setup(settings, position, size);
            return ant;
        }

        private void SpawnIsland(LevelData.Island data, int index)
        {
            Vector3 center = BoardLayout.Island(index);
            Spawn(island, center);
            if (data.decoration != null) Spawn(data.decoration, center);
            if (rules.LostSquad(index) != null) SpawnLostSquad(rules.LostSquad(index), index);

            for (int line = 0; line < data.foodLines.Count; line++)
            {
                List<FoodType> types = data.foodLines[line].piles;
                int count = types.Count;
                int taken = 0;
                for (int pile = 0; pile < count; pile++)
                {
                    int food = types[pile].SquadsNeeded * BoardLayout.SquadSize;
                    totalFood += food;
                    if (!rules.IsPileTaken(index, line, pile)) continue;
                    deliveredFood += food;
                    taken++;
                }

                if (count <= BoardLayout.VisiblePiles)
                {
                    for (int pile = taken; pile < count; pile++) SpawnPile(index, line, pile, pile);
                    continue;
                }

                var refill = new RefillLine
                {
                    Island = index,
                    Line = line,
                    Front = taken,
                    NextToLeave = taken,
                    Badge = SpawnMarker(queueBadge.gameObject, BoardLayout.FoodBadge(index, line, data.foodLines.Count)).GetComponent<QueueBadge>()
                };
                refillLines.Add(refill);
                for (int place = 0; place < BoardLayout.VisiblePiles && taken + place < count; place++)
                    SpawnPile(index, line, taken + place, place);
                RefreshRefill(refill);
            }
        }

        private void SpawnLostSquad(Squad squad, int islandIndex)
        {
            SquadView view = AddSquad(squad);
            for (int i = 0; i < view.Ants.Length; i++)
            {
                view.Ants[i] = SpawnAnt(squad.Type.AntPrefab, BoardLayout.InLostSquad(islandIndex, i), settings.standScale);
                view.Ants[i].Jump();
            }

            helpSigns.Add(squad, Spawn(settings.helpSign, BoardLayout.HelpSign(islandIndex)).gameObject);
        }

        private void SpawnFrog(int bridge)
        {
            BridgeView view = bridges[bridge];
            view.Frog = Spawn(settings.frog.gameObject, BoardLayout.BridgeMarker(bridge)).GetComponent<Frog>();
            view.Frog.Setup();
            view.FrogWish = SpawnMarker(settings.frogWish, BoardLayout.FrogWish(bridge)).gameObject;

            GameObject prefab = rules.FrogFood(bridge).Prefab;
            Transform food = SpawnMarker(prefab, BoardLayout.FrogWish(bridge) - boardCamera.transform.forward); // in front of the bubble
            food.rotation = prefab.transform.rotation;
            food.localScale *= settings.nextFoodScale;
            view.FrogWishFood = food.gameObject;
        }

        private PileView SpawnPile(int islandIndex, int line, int pile, int place)
        {
            FoodType type = PilesOf(islandIndex, line)[pile];
            var view = new PileView(type.NeedsTwoSquads ? 1 : BoardLayout.SquadSize);
            for (int i = 0; i < view.Foods.Length; i++)
                view.Foods[i] = Spawn(type.Prefab, FoodPosition(islandIndex, line, pile, place, i)).gameObject;
            if (type.NeedsTwoSquads) SpawnNeededSign(view, type, islandIndex, line);
            piles.Add(PileKey(islandIndex, line, pile), view);
            return view;
        }

        // A little ant and "x2" next to a huge food: this color, two squads.
        private void SpawnNeededSign(PileView view, FoodType type, int islandIndex, int line)
        {
            Vector3 center = BoardLayout.HugeFood(islandIndex, line, level.Islands[islandIndex].foodLines.Count);
            view.NeededBadge = SpawnMarker(queueBadge.gameObject, BoardLayout.NeededBadge(center)).gameObject;
            view.NeededBadge.GetComponent<QueueBadge>().SetNeeded(type.SquadsNeeded);
            view.NeededAnt = SpawnAnt(type.Carrier.AntPrefab, BoardLayout.NeededAnt(center), settings.nextAntScale).gameObject;
        }

        private List<FoodType> PilesOf(int islandIndex, int line) => level.Islands[islandIndex].foodLines[line].piles;

        // Place 0 is the front row of the island.
        private Vector3 FoodPosition(int islandIndex, int line, int pile, int place, int food)
        {
            List<FoodType> types = PilesOf(islandIndex, line);
            int rows = Mathf.Min(types.Count, BoardLayout.VisiblePiles);
            int lineCount = level.Islands[islandIndex].foodLines.Count;
            Vector3 position = types[pile].NeedsTwoSquads
                ? BoardLayout.HugeFood(islandIndex, line, lineCount)
                : BoardLayout.FoodPile(islandIndex, line, lineCount, place, rows, food);
            return position + Vector3.up * types[pile].HalfHeight;
        }

        // ---------- Food that grows back ----------

        private RefillLine FindRefill(Haul haul)
        {
            foreach (RefillLine refill in refillLines)
                if (refill.Island == haul.Island && refill.Line == haul.Line) return refill;
            return null;
        }

        private void RefreshRefill(RefillLine refill)
        {
            List<FoodType> types = PilesOf(refill.Island, refill.Line);
            int next = refill.Front + BoardLayout.VisiblePiles;
            int waiting = types.Count - next;
            refill.Badge.gameObject.SetActive(waiting > 0);
            if (refill.NextFood != null) pool.Release(refill.NextFood);
            refill.NextFood = null;
            if (waiting <= 0) return;

            refill.Badge.SetCount(waiting);
            int lineCount = level.Islands[refill.Island].foodLines.Count;
            Transform food = SpawnMarker(types[next].Prefab, BoardLayout.NextFood(refill.Island, refill.Line, lineCount));
            food.rotation = types[next].Prefab.transform.rotation;
            food.localScale *= settings.nextFoodScale;
            refill.NextFood = food.gameObject;
        }

        // The front pile is gone: move the next one up and grow a new one behind it.
        private IEnumerator Refill(RefillLine refill)
        {
            refill.Front++;
            int back = refill.Front + BoardLayout.VisiblePiles - 1;
            if (piles.TryGetValue(PileKey(refill.Island, refill.Line, refill.Front), out PileView front))
            {
                front.IsMoving = true;
                for (int i = 0; i < front.Foods.Length; i++)
                {
                    Vector3 target = FoodPosition(refill.Island, refill.Line, refill.Front, 0, i);
                    Tween.Position(front.Foods[i].transform, new TweenSettings<Vector3>(target, settings.foodMove));
                }
            }

            RefreshRefill(refill);
            if (back < PilesOf(refill.Island, refill.Line).Count)
            {
                PileView grown = SpawnPile(refill.Island, refill.Line, back, BoardLayout.VisiblePiles - 1);
                for (int i = 0; i < grown.Foods.Length; i++)
                {
                    Transform food = grown.Foods[i].transform;
                    TweenSettings grow = settings.foodGrow;
                    grow.startDelay += i * settings.foodGrowInterval;
                    Tween.Scale(food, new TweenSettings<Vector3>(Vector3.zero, food.localScale, grow));
                }
            }

            if (front == null) yield break;
            yield return new WaitForSeconds(settings.foodMove.duration);
            front.IsMoving = false;
        }

        // Squads that want piles of the same line set off one after another.
        private IEnumerator WaitForTurn(Haul haul)
        {
            RefillLine refill = FindRefill(haul);
            if (refill == null) yield break;
            while (refill.NextToLeave != haul.Pile || Time.time < refill.NextLeaveTime) yield return null;
            refill.NextToLeave++;
            refill.NextLeaveTime = Time.time + settings.foodMove.duration + BoardLayout.SquadSize * settings.antInterval;
        }

        private bool IsAtFront(Haul haul)
        {
            RefillLine refill = FindRefill(haul);
            return refill == null || (refill.Front == haul.Pile && !piles[PileKey(haul.Island, haul.Line, haul.Pile)].IsMoving);
        }

        private void OnPickedUp(Haul haul)
        {
            PileView pile = piles[PileKey(haul.Island, haul.Line, haul.Pile)];
            pile.FoodLeft--;
            SoundMade?.Invoke(SoundId.PickUp);
            RefillLine refill = FindRefill(haul);
            if (pile.FoodLeft == 0 && refill != null) StartCoroutine(Refill(refill));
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
            if (step == null) return TryGetGoldenHint(out point) || TryGetQueenHint(out point);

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

        // The first golden squad waits: point at the next bridge it can build.
        private bool TryGetGoldenHint(out Vector3 point)
        {
            point = default;
            if (!isTeachingGolden || rules.IsWon) return false;
            int slot = rules.FindGolden();
            int bridge = rules.ReachableIslands;
            if (slot < 0 || bridge >= rules.BridgeCount || !rules.CanBuild(slot, bridge)) return false;
            point = rules.SquadInSlot(slot) == selected ? bridges[bridge].Marker.position : BoardLayout.SlotTapPoint(slot);
            return true;
        }

        // All food is home but the queen cannot cross yet: point at the next tap that builds the missing bridge.
        private bool TryGetQueenHint(out Vector3 point)
        {
            point = default;
            if (queen == null || rules.IsWon || isStuck || deliveredFood < totalFood) return false;

            if (FindBuilderSlot() >= 0)
            {
                point = bridges[rules.ReachableIslands].Marker.position;
                return true;
            }

            for (int i = 0; i < rules.SlotCount; i++)
            {
                if (rules.SquadInSlot(i) == null) continue;
                point = BoardLayout.SlotTapPoint(i);
                return true;
            }

            for (int i = 0; i < rules.LaneCount; i++)
            {
                if (rules.SquadsInLane(i) == 0) continue;
                point = BoardLayout.LaneTapPoint(i);
                return true;
            }

            return false;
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
            if (rules == null || rules.IsWon || isStuck) return;

            Ray ray = boardCamera.ScreenPointToRay(screenPoint);
            for (int i = 0; i < bridges.Count; i++)
            {
                if (bridges[i].Marker.gameObject.activeSelf && BoardLayout.IsNear(ray, bridges[i].Marker.position, MarkerRadius))
                {
                    TryBuild(i);
                    return;
                }

                if (bridges[i].Frog != null && BoardLayout.IsNear(ray, bridges[i].Frog.transform.position, MarkerRadius))
                {
                    bridges[i].Frog.Bounce();
                    SoundMade?.Invoke(SoundId.NotAllowed);
                    return;
                }

                if (bridges[i].RecallMarker.gameObject.activeSelf && BoardLayout.IsNear(ray, bridges[i].RecallMarker.position, RecallRadius))
                {
                    RequestRecall(i);
                    return;
                }

                if (bridges[i].LockMarker.gameObject.activeSelf && BoardLayout.IsNear(ray, bridges[i].LockMarker.position, RecallRadius))
                {
                    Shake(bridges[i].LockMarker);
                    SoundMade?.Invoke(SoundId.NotAllowed);
                    return;
                }
            }

            if (rules.HasGoldenSquad && BoardLayout.IsOnExtraSlot(ray))
            {
                TrySelect(rules.SlotCount - 1);
                return;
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
            SoundMade?.Invoke(SoundId.Dispatch);
            slotUsers[slot] = squad;
            Act(squad, WalkToSlot(squad, slot));
            for (int place = 0; place < VisibleSquads(lane); place++)
            {
                Squad next = rules.SquadInLane(lane, place);
                if (!squads.TryGetValue(next, out SquadView view)) view = SpawnBelowScreen(next, lane, place);
                if (view.IsHidden && !IsHidden(next, place))
                {
                    view.IsHidden = false;
                    Act(view, Reveal(view, next));
                }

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
            SoundMade?.Invoke(SoundId.Select);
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
            SoundMade?.Invoke(SoundId.Dispatch);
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
            if (FindFreeSlot() < 0 && !rules.CanSwap(bridge)) ShakeSlots();
            else
            {
                bridges[bridge].RecallRequested = true;
                SoundMade?.Invoke(SoundId.Tap);
            }
        }

        private void Recall(int bridge)
        {
            bridges[bridge].RecallRequested = false;
            int slot = FindFreeSlot();
            bool isSwap = slot < 0 && rules.CanSwap(bridge);
            if (isSwap) slot = rules.FindGolden();
            else if (slot < 0 || !rules.CanRecall(bridge, slot))
            {
                ShakeSlots();
                return;
            }

            SquadView squad = squads[rules.SquadInBridge(bridge)];
            SquadView golden = isSwap ? squads[rules.SquadInSlot(slot)] : null;
            if (isSwap) Select(null);
            Remember();
            if (isSwap) rules.Swap(bridge);
            else rules.Recall(bridge, slot);
            SoundMade?.Invoke(SoundId.Recall);
            bridges[bridge].IsReady = false;
            bridges[bridge].IsClear = false;
            slotUsers[slot] = squad;
            ReserveBridges(bridge);
            Act(squad, LeaveBridge(squad, bridge, slot));
            if (isSwap)
            {
                ReserveBridges(bridge);
                Act(golden, BecomeBridge(golden, bridge));
            }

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
            foreach (Transform tray in slotTrays) Shake(tray);
            SoundMade?.Invoke(SoundId.NotAllowed);
        }

        private void Shake(Transform target)
        {
            Tween.CompleteAll(onTarget: target);
            Tween.ShakeLocalPosition(target, settings.notAllowed);
        }

        // ---------- Showing the result of a move ----------

        private void ShowResult()
        {
            // Rescues come first: a rescued squad may already have been sent to its food.
            foreach (Rescue rescue in rules.Rescues)
            {
                ReserveBridges(rescue.Island + 1);
                SquadView squad = squads[rescue.Squad];
                slotUsers[rescue.Slot] = squad;
                Act(squad, WalkFromIsland(squad, rescue));
            }

            foreach (Haul haul in rules.Hauls)
            {
                if (selected != null && (haul.Squad == selected || haul.Helper == selected)) Select(null);
                ReserveBridges(haul.Island + 1);
                SquadView squad = squads[haul.Squad];
                if (haul.Helper == null)
                {
                    Act(squad, CarryHome(squad, haul));
                    continue;
                }

                ReserveBridges(haul.Island + 1);
                var crew = new List<Ant>();
                SquadView helper = squads[haul.Helper];
                Act(squad, JoinCrew(squad, haul, crew));
                Act(helper, JoinCrew(helper, haul, crew));
            }

            // A bridge that just got stuck cannot be recalled anymore, even if the player already asked for it.
            for (int i = 0; i < bridges.Count; i++)
                if (rules.IsGlued(i)) bridges[i].RecallRequested = false;

            RefreshMarkers();
            FinishIfWon();
            if (rules.IsWon || rules.CanStillCarry()) return;
            isStuck = true;
            stuckReport = StartCoroutine(ReportStuck());
        }

        // Lets every ant finish first, so the player can see why nothing works anymore.
        private IEnumerator ReportStuck()
        {
            int carriedFood = totalFood - rules.TripsLeft * BoardLayout.SquadSize;
            while (deliveredFood < carriedFood || IsAnySquadActing()) yield return null;
            yield return new WaitForSeconds(settings.stuckDelay);
            Stuck?.Invoke(deliveredFood, totalFood);
        }

        private bool IsAnySquadActing()
        {
            foreach (SquadView squad in squads.Values)
                if (squad.IsActing) return true;
            return false;
        }

        private void RefreshMarkers()
        {
            for (int i = 0; i < bridges.Count; i++)
            {
                bool isBuilt = rules.SquadInBridge(i) != null;
                bridges[i].Marker.gameObject.SetActive(!isBuilt && rules.CanReachBridge(i) && bridges[i].Frog == null);
                if (queenPlan != null) queenPlan.ShowBridge(i, isBuilt);
                bridges[i].RecallMarker.gameObject.SetActive(isBuilt && bridges[i].IsReady && rules.CanReachBridge(i) && !rules.IsWon && !rules.IsGlued(i));
                bridges[i].LockMarker.gameObject.SetActive(rules.IsGlued(i));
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
                if (!rules.IsWon && !isStuck && bridges[i].RecallRequested && bridges[i].IsReady && bridges[i].Crossing == 0) Recall(i);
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

        // The boxes fly off and the real ants stand there.
        private IEnumerator Reveal(SquadView view, Squad squad)
        {
            SoundMade?.Invoke(SoundId.Reveal);
            var boxes = new Transform[view.Ants.Length];
            for (int i = 0; i < boxes.Length; i++)
            {
                Vector3 ground = view.Ants[i].transform.position;
                pool.Release(view.Ants[i].gameObject);
                view.Ants[i] = SpawnAnt(squad.Type.AntPrefab, ground, settings.standScale);

                boxes[i] = Spawn(settings.mysteryBox, ground + Vector3.up * settings.standScale);
                boxes[i].localScale *= settings.standScale;
                Tween.Position(boxes[i], new TweenSettings<Vector3>(boxes[i].position + new Vector3(0f, 1f, 1f) * settings.boxFlyHeight, settings.boxFly));
                Tween.Scale(boxes[i], new TweenSettings<Vector3>(Vector3.zero, settings.boxFly));
            }

            StartCoroutine(RemoveBoxes(boxes)); // the squad does not wait for them
            yield break;
        }

        private IEnumerator RemoveBoxes(Transform[] boxes)
        {
            yield return new WaitForSeconds(settings.boxFly.duration);
            foreach (Transform box in boxes) pool.Release(box.gameObject);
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
            SoundMade?.Invoke(SoundId.Bridge);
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

        // A lost squad leaves its island as soon as the bridges are ready.
        private IEnumerator WalkFromIsland(SquadView squad, Rescue rescue)
        {
            int bridgeCount = rescue.Island + 1;
            yield return WaitForBridges(bridgeCount);

            SoundMade?.Invoke(SoundId.Rescue);
            pool.Release(helpSigns[rescue.Squad]);
            helpSigns.Remove(rescue.Squad);
            for (int i = 0; i < squad.Ants.Length; i++)
            {
                path.Clear();
                BoardLayout.AddWayBack(path, bridgeCount);
                squad.Ants[i].Walk(path, i * settings.antInterval);
            }

            yield return WaitForArrival(squad);
            for (int i = 0; i < squad.Ants.Length; i++) FinishCrossing(bridgeCount);
            yield return WalkToSlot(squad, rescue.Slot);
        }

        private IEnumerator CarryHome(SquadView squad, Haul haul)
        {
            yield return WaitForBridges(haul.Island + 1);
            yield return WaitForTurn(haul);

            LeaveSlot(squad);
            for (int i = 0; i < squad.Ants.Length; i++) StartCoroutine(CarryOne(squad.Ants[i], haul, i));
        }

        private IEnumerator CarryOne(Ant ant, Haul haul, int order)
        {
            int bridgeCount = haul.Island + 1;
            int place = FindRefill(haul) == null ? haul.Pile : 0;
            path.Clear();
            BoardLayout.AddWayOut(path, bridgeCount);
            Vector3 foodPosition = FoodPosition(haul.Island, haul.Line, haul.Pile, place, order);
            path.Add(new Vector3(foodPosition.x, BoardLayout.GrassHeight, foodPosition.z - PickUpDistance));
            ant.Walk(path, order * settings.antInterval);
            while (ant.IsWalking) yield return null;

            while (!IsAtFront(haul)) yield return null;
            GameObject food = piles[PileKey(haul.Island, haul.Line, haul.Pile)].Foods[order];
            ant.PickUp(food.transform);
            OnPickedUp(haul);
            bool isForFrog = haul.FrogBridge >= 0;
            if (isForFrog) yield return FeedFrog(ant, food, haul.FrogBridge, order);
            path.Clear();
            BoardLayout.AddWayBack(path, bridgeCount);
            ant.Walk(path, isForFrog ? 0f : settings.pickUp.duration);
            while (ant.IsWalking) yield return null;
            FinishCrossing(bridgeCount);
            if (PilesOf(haul.Island, haul.Line)[haul.Pile].GluesBridges) SpreadHoney(bridgeCount);

            path.Clear();
            BoardLayout.AddWayHome(path);
            ant.Walk(path, 0f);
            while (ant.IsWalking) yield return null;

            ant.Shrink();
            while (!ant.IsGone) yield return null;
            pool.Release(ant.gameObject);
            if (isForFrog) yield break; // the frog has the food already
            pool.Release(food);
            Deliver(1);
        }

        // One ant brings its food to the frog. The last one makes it leave.
        private IEnumerator FeedFrog(Ant ant, GameObject food, int bridge, int order)
        {
            Frog frog = bridges[bridge].Frog;
            path.Clear();
            path.Add(BoardLayout.FrogFront(bridge, order) + Vector3.back * 2.2f); // the free middle of the island first
            path.Add(BoardLayout.FrogFront(bridge, order));
            ant.Walk(path, settings.pickUp.duration);
            while (ant.IsWalking) yield return null;

            Transform item = ant.PutDown(transform);
            Tween.Position(item, new TweenSettings<Vector3>(BoardLayout.FrogMouth(bridge), settings.feed));
            Tween.Scale(item, new TweenSettings<Vector3>(item.localScale * 0.3f, settings.feed));
            yield return new WaitForSeconds(settings.feed.duration);
            pool.Release(food);
            frog.Bounce();
            SoundMade?.Invoke(SoundId.Eat);
            CountFood(1);
            if (++bridges[bridge].FrogMeals == BoardLayout.SquadSize) StartCoroutine(FrogLeaves(bridge));
        }

        private IEnumerator FrogLeaves(int bridge)
        {
            BridgeView view = bridges[bridge];
            pool.Release(view.FrogWish);
            pool.Release(view.FrogWishFood);
            yield return new WaitForSeconds(settings.feed.duration);
            SoundMade?.Invoke(SoundId.Frog);
            view.Frog.Leave();
            while (!view.Frog.IsGone) yield return null;
            pool.Release(view.Frog.gameObject);
            view.Frog = null;
            RefreshMarkers();
        }

        private void Deliver(int food)
        {
            Tween.CompleteAll(onTarget: house);
            Tween.PunchScale(house, settings.houseBounce);
            SoundMade?.Invoke(SoundId.Deliver);
            CountFood(food);
        }

        private void CountFood(int food)
        {
            deliveredFood += food;
            ReportProgress(false);
            FinishIfWon();
        }

        // The queen's trip counts like one more pile, so the bar is not full before she is home.
        private void ReportProgress(bool isQueenHome)
        {
            int queenShare = level.QueenMoves ? BoardLayout.SquadSize : 0;
            FoodDelivered?.Invoke(deliveredFood + (isQueenHome ? queenShare : 0), totalFood + queenShare);
            if (queen != null && !isQueenHome && deliveredFood == totalFood) queen.Jump(); // it is her turn
        }

        // Called after the last food and after each move, because the queen may still wait for a bridge.
        private void FinishIfWon()
        {
            if (isFinishing || !rules.IsWon || deliveredFood < totalFood) return;
            isFinishing = true;
            UndoAvailableChanged?.Invoke(false);
            StartCoroutine(Finish());
        }

        private IEnumerator Finish()
        {
            if (queen != null) yield return MoveQueen();
            yield return new WaitForSeconds(settings.winDelay);
            LevelCompleted?.Invoke();
        }

        private IEnumerator MoveQueen()
        {
            yield return WaitForBridges(rules.BridgeCount);

            SoundMade?.Invoke(SoundId.Rescue);
            for (int i = 0; i < rules.SlotCount; i++)
            {
                if (rules.SquadInSlot(i) == null) continue;
                foreach (Ant ant in squads[rules.SquadInSlot(i)].Ants)
                    if (!ant.IsWalking) ant.Jump();
            }

            pool.Release(queenPlan.gameObject);
            path.Clear();
            BoardLayout.AddQueensWay(path, rules.BridgeCount);
            queen.Walk(path, 0f);
            while (queen.IsWalking) yield return null;
            queen.Shrink();
            while (!queen.IsGone) yield return null;

            Tween.PunchScale(queenHome, settings.houseBounce);
            SoundMade?.Invoke(SoundId.Deliver);
            ReportProgress(true);
        }

        // ---------- Huge food ----------

        // Both squads walk to the food on their own. The last ant to join starts the lift.
        private IEnumerator JoinCrew(SquadView squad, Haul haul, List<Ant> crew)
        {
            yield return WaitForBridges(haul.Island + 1);
            if (squad == squads[haul.Squad]) yield return WaitForTurn(haul);

            LeaveSlot(squad);
            Vector3 center = HugeFoodCenter(haul);
            int first = squad == squads[haul.Squad] ? 0 : BoardLayout.SquadSize;
            for (int i = 0; i < squad.Ants.Length; i++)
            {
                Vector3 place = BoardLayout.AroundHugeFood(first + i);
                path.Clear();
                BoardLayout.AddWayOut(path, haul.Island + 1);
                if (place.z > 0f) path.Add(center + new Vector3(Mathf.Sign(place.x) * BoardLayout.HugeFoodSide, 0f, 0f)); // around it, not through it
                path.Add(center + place);
                squad.Ants[i].Walk(path, i * settings.antInterval);
            }

            yield return WaitForArrival(squad);
            crew.AddRange(squad.Ants);
            if (crew.Count == 2 * BoardLayout.SquadSize) StartCoroutine(CarryTogether(crew, haul));
        }

        private Vector3 HugeFoodCenter(Haul haul)
        {
            FoodType type = PilesOf(haul.Island, haul.Line)[haul.Pile];
            return FoodPosition(haul.Island, haul.Line, haul.Pile, 0, 0) + Vector3.down * type.HalfHeight;
        }

        private IEnumerator CarryTogether(List<Ant> crew, Haul haul)
        {
            while (!IsAtFront(haul)) yield return null;

            int bridgeCount = haul.Island + 1;
            Vector3 center = HugeFoodCenter(haul);
            PileView pile = piles[PileKey(haul.Island, haul.Line, haul.Pile)];
            Transform food = pile.Foods[0].transform;
            Vector3 aboveAnts = Vector3.up * (settings.liftHeight + PilesOf(haul.Island, haul.Line)[haul.Pile].HalfHeight);
            pool.Release(pile.NeededBadge);
            pool.Release(pile.NeededAnt);

            Tween.Position(food, new TweenSettings<Vector3>(center + aboveAnts, settings.lift));
            for (int i = 0; i < crew.Count; i++) WalkTo(crew[i], center + BoardLayout.UnderHugeFood(i), 0f);
            yield return new WaitForSeconds(settings.lift.duration);
            foreach (Ant ant in crew)
                while (ant.IsWalking) yield return null;
            foreach (Ant ant in crew) ant.RaiseArms();
            OnPickedUp(haul);

            for (int i = 0; i < crew.Count; i++)
            {
                path.Clear();
                BoardLayout.AddWayBack(path, bridgeCount, BoardLayout.UnderHugeFood(i));
                crew[i].Walk(path, 0f);
            }

            yield return HoldAbove(food, crew, aboveAnts);
            for (int i = 0; i < crew.Count; i++) FinishCrossing(bridgeCount);

            for (int i = 0; i < crew.Count; i++)
            {
                path.Clear();
                BoardLayout.AddWayHome(path);
                for (int j = 0; j < path.Count; j++) path[j] += BoardLayout.UnderHugeFood(i) + Vector3.forward * 0.6f; // keeps the front row off the trays
                crew[i].Walk(path, 0f);
            }

            yield return HoldAbove(food, crew, aboveAnts);
            foreach (Ant ant in crew) ant.Shrink();
            Vector3 size = food.localScale;
            Vector3 top = food.position;
            float antSize = crew[0].transform.localScale.x;
            while (!crew[0].IsGone)
            {
                float left = crew[0].transform.localScale.x / antSize;
                food.localScale = size * left;
                food.position = top + Vector3.down * (aboveAnts.y * (1f - left));
                yield return null;
            }

            pool.Release(food.gameObject);
            foreach (Ant ant in crew) pool.Release(ant.gameObject);
            Deliver(crew.Count);
        }

        // Keeps the food over the middle of the crew until everybody has arrived.
        private static IEnumerator HoldAbove(Transform food, List<Ant> crew, Vector3 aboveAnts)
        {
            bool isWalking = true;
            while (isWalking)
            {
                yield return null;
                isWalking = false;
                Vector3 sum = Vector3.zero;
                foreach (Ant ant in crew)
                {
                    sum += ant.transform.position;
                    isWalking |= ant.IsWalking;
                }

                food.position = sum / crew.Count + aboveAnts;
            }
        }

        // ---------- Honey ----------

        private Transform SpawnHoney(int bridge)
        {
            bridges[bridge].HasHoney = true;
            return Spawn(honey, BoardLayout.Honey(bridge));
        }

        private void SpreadHoney(int bridgeCount)
        {
            for (int i = 0; i < bridgeCount; i++)
            {
                if (bridges[i].HasHoney) continue;
                Transform drop = SpawnHoney(i);
                Tween.Scale(drop, new TweenSettings<Vector3>(Vector3.zero, drop.localScale, settings.honeySpread));
                SoundMade?.Invoke(SoundId.Honey);
            }
        }
    }
}
