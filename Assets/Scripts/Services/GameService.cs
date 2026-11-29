using Godot;
using TinyTailsCafe.Assets.Scripts.Definitions;
using TinyTailsCafe.Assets.Scripts.Domain.Characters;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;
using TinyTailsCafe.Assets.Scripts.Domain.Session;
using TinyTailsCafe.Assets.Scripts.Entities.Areas;
using TinyTailsCafe.Assets.Scripts.Entities.Characters;
using TinyTailsCafe.Assets.Scripts.Entities.Dishes;
using TinyTailsCafe.Assets.Scripts.Interfaces;

namespace TinyTailsCafe.Assets.Scripts.Services
{
    /// <summary>
    /// Godot adapter giữ GameSession. Không đăng ký autoload trong project.godot:
    /// gắn script này vào node game khi dựng scene sau này.
    /// </summary>
    public partial class GameService : Node
    {
        [Export] 
        private DifficultyConfig? _difficulty;
        [Export] 
        private DayMultiplierConfig? _dayMultipliers;
        [Export] 
        private EventConfig? _events;
        [Export] 
        private UpgradeConfig? _upgrades;
        [Export] 
        private int _seed = 20261127;

        [Export] 
        private Godot.Collections.Array<CustomerSpeciesDefinition> _species = new();
        [Export] 
        private Godot.Collections.Array<DishDefinition> _dishes = new();
        [Export] 
        private Godot.Collections.Array<ProcessingRule> _processingRules = new();

        [Export] 
        private NodePath _areasRoot = new("Areas");
        [Export] 
        private NodePath _tablesRoot = new("Tables");
        [Export] 
        private NodePath _waitersRoot = new("Waiters");
        [Export] 
        private NodePath _customersRoot = new("Customers");
        [Export] 
        private NodePath _thievesRoot = new("Thieves");
        [Export] 
        private NodePath _kitchenRoot = new("Kitchen");

        [Export] 
        private AreaGraphDefinition? _customerGraphDefinition;
        [Export] 
        private AreaGraphDefinition? _waiterGraphDefinition;

        private readonly Dictionary<string, AreaEntity> _areas = new(StringComparer.Ordinal);
        private readonly Dictionary<string, TableEntity> _tables = new(StringComparer.Ordinal);
        private readonly List<WaiterEntity> _waiters = new();
        private readonly List<CustomerEntity> _customers = new();
        private readonly List<StealerEntity> _thieves = new();
        private readonly List<CookingToolEntity> _cookingTools = new();
        private readonly List<PlateEntity> _plates = new();
        private readonly List<DishSpec> _menu = new();
        private readonly List<ProcessingRule> _processingRuleList = new();

        private IDeterministicRandom _random = new SeededRandom(20261127);
        private RecipeBook _recipeBook = new();
        private PathGraph _customerMovementGraph = new();
        private PathGraph _waiterMovementGraph = new();

        [Signal] 
        public delegate void SessionReadyEventHandler(int balance);
        [Signal] 
        public delegate void BalanceChangedEventHandler(int balance);
        [Signal] 
        public delegate void StageCompletedEventHandler(int stageIndex, bool passed);
        [Signal] 
        public delegate void GameOutcomeChangedEventHandler(int outcome);
        [Signal] 
        public delegate void OrderServedEventHandler(string ticketId);
        [Signal] 
        public delegate void ProcessedIngredientsChangedEventHandler(string outputId);

        public GameSession? Game { get; private set; }
        public IReadOnlyList<DishSpec> Menu => _menu;
        public RecipeBook Recipes => _recipeBook;

        public override void _Ready()
        {
            base._Ready();
            BuildSession();
            BuildKitchenData();
            RegisterSceneEntities();

            if (Game is not null)
            {
                EmitSignal(SignalName.SessionReady, Money.ToCoins(Game.Wallet.Balance));
            }
        }

        public override void _Process(double delta)
        {
            base._Process(delta);
            if (Game is null)
            {
                return;
            }

            Game.Tick(delta);

            foreach (CustomerEntity customer in _customers.ToList())
            {
                customer.Tick(delta);
            }

            foreach (CookingToolEntity tool in _cookingTools)
            {
                tool.TickProcess(delta);
            }

            foreach (WaiterEntity waiter in _waiters)
            {
                waiter.ApplySpeedMultiplier((double)Game.Upgrades.SpeedMultiplier, (double)Game.Events.WaiterSpeedMultiplier);
                waiter.Tick(delta);
            }
        }

        private void BuildSession()
        {
            DifficultyConfig difficulty = _difficulty ?? new DifficultyConfig();
            DayMultiplierConfig dayConfig = _dayMultipliers ?? new DayMultiplierConfig();
            EventConfig eventConfig = _events ?? new EventConfig();
            UpgradeConfig upgradeConfig = _upgrades ?? new UpgradeConfig();

            RunSettings settings = difficulty.ToRunSettings(dayConfig);
            var events = new EventManager(eventConfig.CreateDirtyGate(), eventConfig.CreateThiefGate(), Math.Max(0, eventConfig.MaxDirtyTables), Math.Max(0, eventConfig.MaxThievesPerDay));

            Game = new GameSession(settings, _seed, upgradeConfig.ToPolicy(), events: events);
            Game.Wallet.BalanceChanged += OnBalanceChanged;
            Game.StageCompleted += OnStageCompleted;
            Game.OutcomeChanged += OnOutcomeChanged;

            // Hai graph riêng: khách đi Entrance -> khu ăn; phục vụ đi Kitchen -> khu ăn.
            _customerMovementGraph = _customerGraphDefinition?.ToPathGraph()
                ?? PathGraph.CreateLinearRoute(new[] { "Entrance", "Indoor", "Outdoor", "Garden" });
            _waiterMovementGraph = _waiterGraphDefinition?.ToPathGraph()
                ?? PathGraph.CreateLinearRoute(new[] { "Kitchen", "Indoor", "Outdoor", "Garden" });
            Game.Dispatch.UseGraph(_waiterMovementGraph);

            _random = new SeededRandom(_seed);
        }

        private void BuildKitchenData()
        {
            _recipeBook = new RecipeBook();
            _menu.Clear();
            _processingRuleList.Clear();

            foreach (DishDefinition dish in _dishes)
            {
                if (dish is null || string.IsNullOrWhiteSpace(dish.DishId))
                {
                    continue;
                }

                _recipeBook.AddOrReplace(dish.DishId, dish.RequiredPairs(), dish.ToSpec());
                _menu.Add(dish.ToSpec());
            }

            foreach (ProcessingRule rule in _processingRules)
            {
                if (rule is not null)
                {
                    _processingRuleList.Add(rule);
                }
            }
        }

        private void RegisterSceneEntities()
        {
            if (Game is null)
            {
                return;
            }

            Node areaRoot = ResolveRoot(_areasRoot);
            foreach (AreaEntity area in Descendants<AreaEntity>(areaRoot))
            {
                string areaId = area.Definition is null || string.IsNullOrWhiteSpace(area.Definition.AreaId) ? area.EntityId : area.Definition.AreaId;
                int maxFurniture = area.Definition?.MaxFurniture ?? 4;
                bool unlockedAtStart = area.Definition?.UnlockedAtStart ?? true;
                Result registered = Game.RegisterArea(
                    areaId,
                    maxFurniture,
                    unlockedAtStart,
                    area.RevenueMultiplier,
                    area.DecorationMultiplier);
                if (registered.Ok)
                {
                    _areas[areaId] = area;
                }
                else
                {
                    GD.PushWarning($"Cannot register area '{areaId}': {registered.Code}");
                }

                foreach (TableEntity table in Descendants<TableEntity>(area))
                {
                    RegisterTable(table, area, areaId);
                }
            }

            foreach (TableEntity table in Descendants<TableEntity>(ResolveRoot(_tablesRoot)))
            {
                if (!_tables.ContainsKey(table.SeatableId))
                {
                    RegisterTable(table, FindAreaOf(table), table.SeatableId);
                }
            }

            foreach (WaiterEntity waiter in Descendants<WaiterEntity>(ResolveRoot(_waitersRoot)))
            {
                waiter.BindMovementGraph(_waiterMovementGraph);
                waiter.EnsureProfile();
                Game.RegisterWaiter(waiter.CharacterId);
                waiter.ApplySpeedMultiplier((double)Game.Upgrades.SpeedMultiplier, (double)Game.Events.WaiterSpeedMultiplier);
                _waiters.Add(waiter);
            }

            foreach (CustomerEntity customer in Descendants<CustomerEntity>(ResolveRoot(_customersRoot)))
            {
                RegisterCustomer(customer);
            }

            foreach (StealerEntity thief in Descendants<StealerEntity>(ResolveRoot(_thievesRoot)))
            {
                thief.BindSession(Game);
                if (!_thieves.Contains(thief))
                {
                    _thieves.Add(thief);
                }
            }

            foreach (CookingToolEntity tool in Descendants<CookingToolEntity>(ResolveRoot(_kitchenRoot)))
            {
                tool.Configure(_processingRuleList);
                if (!_cookingTools.Contains(tool))
                {
                    _cookingTools.Add(tool);
                }
            }

            foreach (PlateEntity plate in Descendants<PlateEntity>(ResolveRoot(_kitchenRoot)))
            {
                if (!_plates.Contains(plate))
                {
                    _plates.Add(plate);
                }
            }
        }

        private void RegisterTable(TableEntity table, IAreaView? area, string areaId)
        {
            if (Game is null)
            {
                return;
            }

            string tableId = string.IsNullOrWhiteSpace(table.TableId) ? table.EntityId : table.TableId;
            table.TableId = tableId;
            Result result = Game.RegisterTable(tableId, areaId);
            if (!result.Ok)
            {
                GD.PushWarning($"Cannot register table '{tableId}': {result.Code}");
                return;
            }

            if (area is not null)
            {
                table.BindArea(area);
            }

            _tables[tableId] = table;
        }

        public void RegisterCustomer(CustomerEntity customer, CustomerSpeciesDefinition? definition = null)
        {
            if (Game is null || customer is null || _customers.Contains(customer))
            {
                return;
            }

            if (!customer.HasProfile && definition is not null)
            {
                customer.Initialize(definition);
            }

            customer.BindSession(Game, _random, _menu);
            customer.BindMovementGraph(_customerMovementGraph);
            _customers.Add(customer);
        }

        public bool TrySeatCustomer(CustomerEntity customer, ISeatable table, int seatIndex)
        {
            if (Game is null)
            {
                return false;
            }

            Result result = Game.TrySeat(customer.CharacterId, table.SeatableId, seatIndex);
            if (!result.Ok)
            {
                return false;
            }

            if (customer.TrySeat(table, seatIndex))
            {
                if (Game.Tables.TryGetValue(table.SeatableId, out TableState? tableState))
                {
                    Result<IReadOnlyList<string>> route = _customerMovementGraph.FindPath(customer.CurrentAreaId, tableState.AreaId);
                    if (route.Ok && route.Value is not null)
                    {
                        customer.SetRoute(route.Value);
                    }
                }

                return true;
            }

            Game.VacateSeat(table.SeatableId, seatIndex);
            return false;
        }

        public bool TryCreateOrder(CustomerEntity customer)
        {
            if (Game is null || !customer.HasProfile || customer.CurrentTableId is null)
            {
                return false;
            }

            if (!customer.TryBuildOrder(out IReadOnlyList<DishSpec> dishes))
            {
                return false;
            }

            Result<OrderTicket> result = Game.CreateOrder(
                customer.CharacterId,
                customer.CurrentTableId,
                customer.Profile.WaitingTimeSeconds,
                dishes,
                customer.Profile.Spec.SpeciesMultiplier);

            if (!result.Ok || result.Value is null)
            {
                return false;
            }

            return customer.BindTicket(result.Value);
        }

        public bool TryServeOrder(CustomerEntity customer)
        {
            if (Game is null || customer.Ticket is null || customer.CurrentTableId is null)
            {
                return false;
            }

            if (!Game.Tables.TryGetValue(customer.CurrentTableId, out TableState? table))
            {
                return false;
            }

            // Species đã lưu trong ticket; area/decoration/dirty được GameSession đọc lại lúc settle.
            Result result = Game.ServeOrder(customer.Ticket.TicketId);

            if (!result.Ok)
            {
                return false;
            }

            customer.BeginEating();
            EmitSignal(SignalName.OrderServed, customer.Ticket.TicketId);
            return true;
        }

        public bool TryUnlockArea(string areaId)
        {
            if (Game is null || !_areas.TryGetValue(areaId, out AreaEntity? area) || area.Definition is null)
            {
                return false;
            }

            Result result = Game.TryUnlockArea(areaId, area.Definition.ToUnlockCondition());
            if (!result.Ok)
            {
                return false;
            }

            area.Unlock();
            return true;
        }

        public bool TryPurchaseFurniture(string areaId, string furnitureId)
        {
            if (Game is null || !_areas.TryGetValue(areaId, out AreaEntity? area))
            {
                return false;
            }

            FurnitureEntity? furniture = area.FindFurniture(furnitureId);
            if (furniture is null)
            {
                return false;
            }

            Result result = Game.TryPurchaseFurniture(areaId, furnitureId, furniture.Price);
            if (!result.Ok)
            {
                return false;
            }

            furniture.Purchase();
            area.RecalculateDecoration();
            Game.UpdateAreaDecoration(areaId, area.DecorationMultiplier);
            return true;
        }

        public bool TryUpgradeTable(string tableId)
        {
            if (Game is null || !_tables.TryGetValue(tableId, out TableEntity? table))
            {
                return false;
            }

            Result result = Game.TryUpgradeTable(tableId);
            if (!result.Ok)
            {
                return false;
            }

            table.SetUpgraded(true);
            return true;
        }

        public bool TryUpgradeSpeed()
        {
            if (Game is null || !Game.TryUpgradeSpeed().Ok)
            {
                return false;
            }

            foreach (WaiterEntity waiter in _waiters)
            {
                waiter.ApplySpeedMultiplier((double)Game.Upgrades.SpeedMultiplier, (double)Game.Events.WaiterSpeedMultiplier);
            }

            return true;
        }

        public bool TryMakeDirty(string tableId)
        {
            if (Game is null)
            {
                return false;
            }

            Result<bool> result = Game.TryMakeDirty(tableId);
            if (!result.Ok)
            {
                return false;
            }

            if (_tables.TryGetValue(tableId, out TableEntity? table))
            {
                table.MakeDirty();
            }

            return true;
        }

        public bool CleanTable(string tableId)
        {
            if (Game is null || !Game.CleanTable(tableId).Ok)
            {
                return false;
            }

            if (_tables.TryGetValue(tableId, out TableEntity? table))
            {
                table.Clean();
            }

            return true;
        }

        public bool TryRollDirtyEvent(double baseProbability) => Game is not null && Game.TryRollDirtyEvent(Money.FromConfig(baseProbability));

        public bool TrySpawnThief(StealerEntity thief)
        {
            if (Game is null || thief is null)
            {
                return false;
            }

            thief.BindSession(Game);
            if (!_thieves.Contains(thief))
            {
                _thieves.Add(thief);
            }

            return thief.TrySpawn();
        }

        public bool TryMoveProcessedIngredient(CookingToolEntity tool, PlateEntity plate)
        {
            if (!tool.TryTakeOutput(out IngredientInstance? output) || output is null)
            {
                return false;
            }

            if (!plate.TryAddIngredient(output))
            {
                return false;
            }

            EmitSignal(SignalName.ProcessedIngredientsChanged, output.DefinitionId);
            return true;
        }

        public bool TryBuildDish(PlateEntity plate, out DishInstance? dish) => plate.TryBuildDish(_recipeBook, out _, out dish, out _);

        public bool MarkDishReady(CustomerEntity customer, DishInstance dish) => customer.Ticket?.MarkReady(dish.Spec.DishId).Ok ?? false;

        public bool TryDispatchWaiter(CustomerEntity customer, out WaiterEntity? waiter)
        {
            waiter = null;
            if (Game is null || customer.CurrentTableId is null || !Game.Tables.TryGetValue(customer.CurrentTableId, out TableState? table) || !_tables.TryGetValue(customer.CurrentTableId, out TableEntity? tableEntity))
            {
                return false;
            }

            WaiterProfile? chosen = Game.Dispatch.SelectBest(_waiters.Select(item => item.Profile), table.AreaId);
            if (chosen is null)
            {
                return false;
            }

            waiter = _waiters.First(item => item.Profile.Id == chosen.Id);
            if (!waiter.TryAssign(tableEntity))
            {
                return false;
            }

            // Đi từ vị trí hiện tại qua bếp lấy món, rồi tới khu vực của bàn.
            Result<IReadOnlyList<string>> route = _waiterMovementGraph.FindRoute(
                new[] { waiter.CurrentAreaId, "Kitchen", table.AreaId });
            if (route.Ok && route.Value is not null)
            {
                waiter.SetRoute(route.Value);
            }

            return true;
        }

        private void OnBalanceChanged(decimal balance) => EmitSignal(SignalName.BalanceChanged, Money.ToCoins(balance));

        private void OnStageCompleted(StageResult result) => EmitSignal(SignalName.StageCompleted, result.Stage.Index, result.Passed);

        private void OnOutcomeChanged(GameOutcome outcome) => EmitSignal(SignalName.GameOutcomeChanged, (int)outcome);

        private Node ResolveRoot(NodePath path)
        {
            if (path is null || string.IsNullOrEmpty(path.ToString()))
            {
                return this;
            }

            return GetNodeOrNull<Node>(path) ?? this;
        }

        private IAreaView? FindAreaOf(TableEntity table)
        {
            if (_areas.TryGetValue(table.AreaId, out AreaEntity? byId))
            {
                return byId;
            }

            return FindFirstAncestor<AreaEntity>(table);
        }

        private static IEnumerable<T> Descendants<T>(Node root) where T : Node
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is T typed)
                {
                    yield return typed;
                }

                foreach (T nested in Descendants<T>(child))
                {
                    yield return nested;
                }
            }
        }

        private static T? FindFirstAncestor<T>(Node node) where T : Node
        {
            Node? current = node.GetParent();
            while (current is not null)
            {
                if (current is T typed)
                {
                    return typed;
                }

                current = current.GetParent();
            }

            return null;
        }
    }
}
