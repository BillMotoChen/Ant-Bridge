using System.Collections.Generic;

namespace AntBridge
{
    /// <summary>One group of 6 ants.</summary>
    public class Squad
    {
        public readonly AntType Type;
        /// <summary>Hides its color until it is at the front of its lane.</summary>
        public readonly bool IsMystery;

        public Squad(AntType type, bool isMystery = false)
        {
            Type = type;
            IsMystery = isMystery;
        }
    }

    /// <summary>A squad left its slot to carry one pile of food home. Huge food needs a second squad, the helper.</summary>
    public readonly struct Haul
    {
        public readonly Squad Squad, Helper;
        public readonly int Island, Line, Pile;
        /// <summary>The frog that gets this food sits at this bridge. -1 when the food goes home.</summary>
        public readonly int FrogBridge;

        public Haul(Squad squad, Squad helper, int island, int line, int pile, int frogBridge)
        {
            FrogBridge = frogBridge;
            Squad = squad;
            Helper = helper;
            Island = island;
            Line = line;
            Pile = pile;
        }
    }

    /// <summary>A lost squad was reached by bridges and walks to a slot on the shore.</summary>
    public readonly struct Rescue
    {
        public readonly Squad Squad;
        public readonly int Island, Slot;

        public Rescue(Squad squad, int island, int slot)
        {
            Squad = squad;
            Island = island;
            Slot = slot;
        }
    }

    /// <summary>
    /// The rules of the puzzle, with no graphics. Results are decided at once; LevelBoard then shows them.
    /// Island 0 is the first island. Bridge i connects island i to the land before it.
    /// </summary>
    public class BoardRules
    {
        private readonly LevelData level;
        private readonly Squad[][] lanes;
        private readonly int[] laneFront;
        private Squad[] slots; // the golden squad brings one more
        private readonly Squad[] bridges;
        private readonly bool[] glued; // honey was carried over this bridge
        private readonly Squad[] lost; // the lost squad on each island, null when there is none or it was rescued
        private readonly FoodType[] frogs; // what the frog at each bridge wants, null when there is none or it left
        private readonly List<AntType> colors; // shared by all copies, gives each color a number
        private Squad golden; // null until the player asks for it
        private readonly int[][] lineFront; // [island][line] = index of the front pile that is still there

        /// <summary>Food trips started by the last action, in order.</summary>
        public readonly List<Haul> Hauls = new();

        /// <summary>Lost squads that joined a slot during the last action.</summary>
        public readonly List<Rescue> Rescues = new();

        /// <summary>How many squads are still needed to bring everything away. Huge food counts twice.</summary>
        public int TripsLeft { get; private set; }
        /// <summary>All food is home. The queen also needs every bridge at the same time.</summary>
        public bool IsWon => TripsLeft == 0 && (!level.QueenMoves || ReachableIslands == bridges.Length);
        public int SlotCount => slots.Length;
        public bool HasGoldenSquad => golden != null;
        public int BridgeCount => bridges.Length;
        public int LaneCount => lanes.Length;

        public BoardRules(LevelData level)
        {
            this.level = level;
            colors = new List<AntType>();
            slots = new Squad[level.SlotCount];
            bridges = new Squad[level.BridgeCount];
            glued = new bool[level.BridgeCount];
            laneFront = new int[level.Lanes.Count];
            lanes = new Squad[level.Lanes.Count][];
            for (int i = 0; i < lanes.Length; i++)
            {
                List<AntType> squads = level.Lanes[i].squads;
                lanes[i] = new Squad[squads.Count];
                for (int j = 0; j < squads.Count; j++) lanes[i][j] = new Squad(squads[j], level.Lanes[i].mysterySquads.Contains(j));
            }

            frogs = new FoodType[level.BridgeCount];
            for (int i = 0; i < frogs.Length; i++) frogs[i] = level.Islands[i].frogFood;

            lost = new Squad[level.Islands.Count];
            lineFront = new int[level.Islands.Count][];
            for (int i = 0; i < lineFront.Length; i++)
            {
                if (level.Islands[i].lostSquad != null) lost[i] = new Squad(level.Islands[i].lostSquad);
                List<LevelData.FoodLine> lines = level.Islands[i].foodLines;
                lineFront[i] = new int[lines.Count];
                foreach (LevelData.FoodLine line in lines)
                    foreach (FoodType food in line.piles) TripsLeft += food.SquadsNeeded;
            }
        }

        /// <summary>Copies another state, so a move can be undone.</summary>
        public BoardRules(BoardRules other)
        {
            level = other.level;
            colors = other.colors;
            lanes = other.lanes; // never changes during a level
            laneFront = (int[])other.laneFront.Clone();
            slots = (Squad[])other.slots.Clone();
            bridges = (Squad[])other.bridges.Clone();
            glued = (bool[])other.glued.Clone();
            lost = (Squad[])other.lost.Clone();
            frogs = (FoodType[])other.frogs.Clone();
            lineFront = new int[other.lineFront.Length][];
            for (int i = 0; i < lineFront.Length; i++) lineFront[i] = (int[])other.lineFront[i].Clone();
            golden = other.golden;
            TripsLeft = other.TripsLeft;
        }

        public Squad SquadInSlot(int slot) => slots[slot];
        public Squad SquadInBridge(int bridge) => bridges[bridge];
        public bool IsGlued(int bridge) => glued[bridge];
        public Squad LostSquad(int island) => lost[island];
        /// <summary>What the frog at this bridge wants. Null when no frog is in the way.</summary>
        public FoodType FrogFood(int bridge) => frogs[bridge];
        public bool IsPileTaken(int island, int line, int pile) => pile < lineFront[island][line];
        public int SquadsInLane(int lane) => lanes[lane].Length - laneFront[lane];

        /// <summary>Squad waiting in a lane. Place 0 is the front.</summary>
        public Squad SquadInLane(int lane, int place) => lanes[lane][laneFront[lane] + place];

        /// <summary>How many islands can be reached from the shore right now.</summary>
        public int ReachableIslands
        {
            get
            {
                int count = 0;
                while (count < bridges.Length && bridges[count] != null) count++;
                return count;
            }
        }

        public bool CanDispatch(int lane, int slot) => SquadsInLane(lane) > 0 && slots[slot] == null;
        public bool CanReachBridge(int bridge) => bridge <= ReachableIslands;
        public bool CanBuild(int slot, int bridge) => slots[slot] != null && bridges[bridge] == null && frogs[bridge] == null && CanReachBridge(bridge);
        public bool CanRecall(int bridge, int slot) => bridges[bridge] != null && !glued[bridge] && slots[slot] == null && CanReachBridge(bridge);

        /// <summary>No slot is free, but the golden squad can lie down in this bridge and give its own slot to the ants there.</summary>
        public bool CanSwap(int bridge) => FindGolden() >= 0 && bridges[bridge] != null && !glued[bridge] && CanReachBridge(bridge);

        /// <summary>The slot where the golden squad waits, or -1.</summary>
        public int FindGolden() => golden != null ? System.Array.IndexOf(slots, golden) : -1;

        /// <summary>A golden squad comes to help and brings its own slot, which stays when it leaves.</summary>
        public void AddGoldenSquad(AntType type)
        {
            golden = new Squad(type);
            System.Array.Resize(ref slots, slots.Length + 1);
            slots[^1] = golden;
            Hauls.Clear();
            Rescues.Clear();
        }

        /// <summary>The golden squad takes the place of a bridge, whose ants go to its slot.</summary>
        public void Swap(int bridge)
        {
            slots[FindGolden()] = bridges[bridge];
            bridges[bridge] = golden;
            StartHauls();
        }

        /// <summary>Sends the front squad of a lane to an empty slot.</summary>
        public void Dispatch(int lane, int slot)
        {
            slots[slot] = lanes[lane][laneFront[lane]++];
            StartHauls();
        }

        /// <summary>Turns the squad in a slot into a bridge.</summary>
        public void Build(int slot, int bridge)
        {
            bridges[bridge] = slots[slot];
            slots[slot] = null;
            StartHauls();
        }

        /// <summary>Takes a bridge apart; its squad goes back to an empty slot.</summary>
        public void Recall(int bridge, int slot)
        {
            slots[slot] = bridges[bridge];
            bridges[bridge] = null;
            StartHauls();
        }

        /// <summary>
        /// False when no order of moves can bring home any more food (or let the queen cross), so the player is stuck.
        /// Until a squad gets food only the ants move around (no honey, no new food, no fed frog), which leaves few cases to try.
        /// </summary>
        public bool CanStillCarry()
        {
            var seen = new HashSet<long> { Key() };
            var open = new Queue<BoardRules>();
            open.Enqueue(this);
            while (open.Count > 0)
            {
                foreach (BoardRules next in open.Dequeue().NextStates())
                {
                    if (next.TripsLeft < TripsLeft || next.IsWon) return true;
                    if (seen.Add(next.Key())) open.Enqueue(next);
                }
            }

            return false;
        }

        private IEnumerable<BoardRules> NextStates()
        {
            int free = System.Array.IndexOf(slots, null); // it does not matter which free slot is used
            for (int lane = 0; free >= 0 && lane < lanes.Length; lane++)
            {
                if (!CanDispatch(lane, free)) continue;
                var next = new BoardRules(this);
                next.Dispatch(lane, free);
                yield return next;
            }

            for (int bridge = 0; bridge < bridges.Length; bridge++)
            {
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    if (!CanBuild(slot, bridge) || HasSameColorBefore(slot)) continue;
                    var next = new BoardRules(this);
                    next.Build(slot, bridge);
                    yield return next;
                }

                if (free < 0 ? !CanSwap(bridge) : !CanRecall(bridge, free)) continue;
                var opened = new BoardRules(this);
                if (free < 0) opened.Swap(bridge);
                else opened.Recall(bridge, free);
                yield return opened;
            }
        }

        private bool HasSameColorBefore(int slot)
        {
            for (int i = 0; i < slot; i++)
                if (slots[i] != null && slots[i].Type == slots[slot].Type) return true;
            return false;
        }

        // One number for everything except the food: how far each lane is, the colors in slots and bridges, and who is still lost.
        private long Key()
        {
            long key = 0;
            foreach (int front in laneFront) key = key * 64 + front;

            // Which slot a squad stands in does not matter, so only count each color. 3 bits are enough
            // for 4 slots, and 18 bits for an empty slot, 4 colors and the golden squad.
            long slotColors = 0;
            foreach (Squad squad in slots) slotColors += 1L << (3 * ColorNumber(squad));
            key = key * (1L << 18) + slotColors;
            foreach (Squad squad in bridges) key = key * 8 + ColorNumber(squad);
            foreach (Squad squad in lost) key = key * 2 + (squad != null ? 1 : 0);
            return key;
        }

        private int ColorNumber(Squad squad)
        {
            if (squad == null) return 0;
            int index = colors.IndexOf(squad.Type);
            if (index < 0)
            {
                index = colors.Count;
                colors.Add(squad.Type);
            }

            return index + 1;
        }

        // Every waiting squad that can reach food of its own color goes to get it. Taking a pile
        // can free the one behind it, so keep looking until nobody moves. Lost squads take the slots that are left.
        private void StartHauls()
        {
            Hauls.Clear();
            Rescues.Clear();
            bool moved = true;
            while (moved)
            {
                moved = false;
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    if (slots[slot] != null && TryTakePile(slot)) moved = true;
                }

                if (!moved) moved = TryRescue();
            }
        }

        private bool TryRescue()
        {
            int free = System.Array.IndexOf(slots, null);
            int reachable = ReachableIslands;
            for (int island = 0; free >= 0 && island < reachable; island++)
            {
                if (lost[island] == null) continue;
                Rescues.Add(new Rescue(lost[island], island, free));
                slots[free] = lost[island];
                lost[island] = null;
                return true;
            }

            return false;
        }

        private bool TryTakePile(int slot)
        {
            Squad squad = slots[slot];
            int reachable = ReachableIslands;
            for (int island = 0; island < reachable; island++)
            {
                List<LevelData.FoodLine> lines = level.Islands[island].foodLines;
                for (int line = 0; line < lines.Count; line++)
                {
                    int front = lineFront[island][line];
                    if (front >= lines[line].piles.Count || lines[line].piles[front].Carrier != squad.Type) continue;

                    FoodType food = lines[line].piles[front];
                    int helper = food.NeedsTwoSquads ? FindHelper(slot) : -1;
                    if (food.NeedsTwoSquads && helper < 0) continue;

                    Hauls.Add(new Haul(squad, helper >= 0 ? slots[helper] : null, island, line, front, FeedFrog(food)));
                    slots[slot] = null;
                    if (helper >= 0) slots[helper] = null;
                    lineFront[island][line]++;
                    TripsLeft -= food.SquadsNeeded;
                    for (int i = 0; food.GluesBridges && i <= island; i++) glued[i] = true;
                    return true;
                }
            }

            return false;
        }

        // The first frog that wants this food gets it and leaves. Its bridge, or -1.
        private int FeedFrog(FoodType food)
        {
            int bridge = System.Array.IndexOf(frogs, food);
            if (bridge >= 0) frogs[bridge] = null;
            return bridge;
        }

        // Another waiting squad of the same color.
        private int FindHelper(int slot)
        {
            for (int i = 0; i < slots.Length; i++)
                if (i != slot && slots[i] != null && slots[i].Type == slots[slot].Type) return i;
            return -1;
        }
    }
}
