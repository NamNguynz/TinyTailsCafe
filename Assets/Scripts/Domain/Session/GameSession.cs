using TinyTailsCafe.Assets.Scripts.Domain.Characters;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>Thông số trộm đã convert từ EventConfig.</summary>
    public sealed record ThiefRules(int BaseHp, decimal StealRate, decimal BaseSpeed);

    /// <summary>
    /// Quản lý toàn bộ trạng thái của trò chơi. Mọi thay đổi tiền/state có transaction:
    /// validate -> trừ/tiền -> mutate -> (adapter phát signal). Entity Node không tự ý đổi tiền.
    /// </summary>
    public sealed class GameSession
    {
        private readonly Dictionary<string, TableState> _tables = new(StringComparer.Ordinal);
        private readonly Dictionary<string, AreaState> _areas = new(StringComparer.Ordinal);
        private readonly Dictionary<string, OrderTicket> _tickets = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ThiefRuntime> _thieves = new(StringComparer.Ordinal);
        private readonly List<WaiterProfile> _waiters = new();
        private GameOutcome _lastOutcome = GameOutcome.Undecided;
        public RunSettings Settings { get; }
        public RunPlan Plan { get; }
        public Wallet Wallet { get; }
        public DayManager Day { get; }
        public StageRevenueTracker Tracker { get; }
        public UpgradePolicy Upgrades { get; }
        public ProfitCalculator Calculator { get; }
        public EventManager Events { get; }
        public DispatchService Dispatch { get; }
        public IReadOnlyDictionary<string, TableState> Tables => _tables;
        public IReadOnlyDictionary<string, AreaState> Areas => _areas;
        public IReadOnlyDictionary<string, OrderTicket> Tickets => _tickets;
        public IReadOnlyCollection<ThiefRuntime> ActiveThieves => _thieves.Values;
        public IReadOnlyList<WaiterProfile> Waiters => _waiters;
        public decimal TotalRevenue => Tracker.TotalRevenue;
        public event Action<StageResult>? StageCompleted;
        public event Action<GameOutcome>? OutcomeChanged;
        public event Action<decimal>? RevenueChanged;

        public GameSession(RunSettings settings, int seed, UpgradePolicy? upgrades = null, ProfitCalculator? calculator = null, EventManager? events = null)
        {
            Settings = settings;
            Plan = new RunPlan(seed, settings);
            Wallet = new Wallet(settings.InitialCapital);
            Day = new DayManager(settings);
            Tracker = new StageRevenueTracker(Plan);
            Upgrades = upgrades ?? new UpgradePolicy();
            Calculator = calculator ?? new ProfitCalculator();
            Events = events ?? new EventManager();
            Dispatch = new DispatchService();

            if (Plan.IsSuFURDay(Day.CurrentDay))
            {
                Events.BeginSuFUR();
            }
        }

        public Result RegisterArea(string areaId, int maxFurniture = 4, bool unlockedAtStart = false, decimal revenueMultiplier = 1m, decimal decorationMultiplier = 1m)
        {
            if (string.IsNullOrWhiteSpace(areaId) || _areas.ContainsKey(areaId))
            {
                return Result.Failure("DUPLICATE_AREA");
            }

            _areas[areaId] = new AreaState(areaId, maxFurniture, unlockedAtStart, revenueMultiplier, decorationMultiplier);
            return Result.Success();
        }

        /// <summary>Cập nhật hệ số trang trí hiện tại để lần settle sau dùng giá trị mới.</summary>
        public Result UpdateAreaDecoration(string areaId, decimal decorationMultiplier)
        {
            if (!_areas.TryGetValue(areaId, out AreaState? area))
            {
                return Result.Failure("AREA_NOT_FOUND");
            }

            area.SetDecorationMultiplier(decorationMultiplier);
            return Result.Success();
        }

        public Result RegisterTable(string tableId, string areaId)
        {
            if (!_areas.ContainsKey(areaId) || _tables.ContainsKey(tableId))
            {
                return Result.Failure("INVALID_TABLE_REGISTRATION");
            }

            _tables[tableId] = new TableState(tableId, areaId);
            return Result.Success();
        }

        public Result RegisterWaiter(string waiterId)
        {
            if (_waiters.Any(waiter => waiter.Id == waiterId))
            {
                return Result.Failure("DUPLICATE_WAITER");
            }

            _waiters.Add(new WaiterProfile(waiterId));
            return Result.Success();
        }

        public Result TryUnlockArea(string areaId, UnlockCondition condition)
        {
            if (!_areas.TryGetValue(areaId, out AreaState? area))
            {
                return Result.Failure("AREA_NOT_FOUND");
            }

            if (area.IsUnlocked)
            {
                return Result.Failure("ALREADY_UNLOCKED");
            }

            IEnumerable<string> unlocked = _areas.Where(pair => pair.Value.IsUnlocked).Select(pair => pair.Key);
            if (!condition.IsSatisfiedBy(Day.CurrentDay, unlocked, Wallet.Balance))
            {
                return Result.Failure("UNLOCK_CONDITION_NOT_MET");
            }

            if (!Wallet.TrySpend(condition.Price))
            {
                return Result.Failure("INSUFFICIENT_FUNDS");
            }

            area.Unlock();
            return Result.Success();
        }

        public Result TryPurchaseFurniture(string areaId, string furnitureId, decimal price)
        {
            if (!_areas.TryGetValue(areaId, out AreaState? area))
            {
                return Result.Failure("AREA_NOT_FOUND");
            }

            if (!area.IsUnlocked || !area.CanPurchase(furnitureId))
            {
                return Result.Failure("FURNITURE_UNAVAILABLE");
            }

            if (!Wallet.TrySpend(price))
            {
                return Result.Failure("INSUFFICIENT_FUNDS");
            }

            area.Purchase(furnitureId);
            return Result.Success();
        }

        public Result TryUpgradeTable(string tableId)
        {
            if (!_tables.TryGetValue(tableId, out TableState? table))
            {
                return Result.Failure("TABLE_NOT_FOUND");
            }

            Result policy = Upgrades.CanUpgradeTable(tableId);
            if (!policy.Ok)
            {
                return policy;
            }

            if (!Wallet.TrySpend(Upgrades.TableUpgradePrice))
            {
                return Result.Failure("INSUFFICIENT_FUNDS");
            }

            Upgrades.RegisterTableUpgrade(tableId);
            table.Upgrade();
            return Result.Success();
        }

        public Result TryUpgradeSpeed()
        {
            Result policy = Upgrades.CanUpgradeSpeed();
            if (!policy.Ok)
            {
                return policy;
            }

            if (!Wallet.TrySpend(Upgrades.SpeedUpgradePrice))
            {
                return Result.Failure("INSUFFICIENT_FUNDS");
            }

            Upgrades.RegisterSpeedUpgrade();
            return Result.Success();
        }

        public Result<bool> TryMakeDirty(string tableId)
        {
            Result<bool> result = Events.MakeDirty(tableId);
            if (!result.Ok || !_tables.TryGetValue(tableId, out TableState? table))
            {
                return result.Ok ? Result<bool>.Failure("TABLE_NOT_FOUND") : Result<bool>.Failure(result.Code);
            }

            table.MakeDirty();
            return result;
        }

        public Result CleanTable(string tableId)
        {
            Result result = Events.Clean(tableId);
            if (!result.Ok || !_tables.TryGetValue(tableId, out TableState? table))
            {
                return result.Ok ? Result.Failure("TABLE_NOT_FOUND") : result;
            }

            table.Clean();
            return Result.Success();
        }

        public bool TryRollDirtyEvent(decimal baseProbability) => Events.TryRollDirty(baseProbability, Settings.DifficultyMultiplier, Day.DayMultiplier);

        public Result TrySeat(string customerId, string tableId, int seatIndex)
        {
            if (!_tables.TryGetValue(tableId, out TableState? table))
            {
                return Result.Failure("TABLE_NOT_FOUND");
            }

            return table.TrySeat(seatIndex) ? Result.Success() : Result.Failure("SEAT_UNAVAILABLE");
        }

        public Result VacateSeat(string tableId, int seatIndex)
        {
            if (!_tables.TryGetValue(tableId, out TableState? table))
            {
                return Result.Failure("TABLE_NOT_FOUND");
            }

            table.Vacate(seatIndex);
            return Result.Success();
        }

        public Result<OrderTicket> CreateOrder( string customerId, string tableId, double waitingTimeSeconds, IEnumerable<DishSpec> dishes, decimal speciesMultiplier = 1m)
        {
            if (!_tables.ContainsKey(tableId))
            {
                return Result<OrderTicket>.Failure("TABLE_NOT_FOUND");
            }

            var ticket = new OrderTicket(customerId, tableId, waitingTimeSeconds, speciesMultiplier);
            foreach (DishSpec dish in dishes)
            {
                Result added = ticket.AddDish(dish);
                if (!added.Ok)
                {
                    return Result<OrderTicket>.Failure(added.Code);
                }
            }

            _tickets[ticket.TicketId] = ticket;
            return Result<OrderTicket>.Success(ticket);
        }

        /// <summary>
        /// Tạo context hiện tại từ AreaState. Dirty được thêm khi settle/tick ăn;
        /// lúc Serve thì OrderTicket tự chụp dirty theo tham số riêng để làm audit.
        /// </summary>
        private MultiplierSet BuildCurrentContext(OrderTicket ticket, bool includeDirty = true)
        {
            decimal areaMultiplier = 1m;
            decimal decorationMultiplier = 1m;
            bool dirty = false;

            if (_tables.TryGetValue(ticket.TableId, out TableState? table))
            {
                dirty = table.IsDirty;
                if (_areas.TryGetValue(table.AreaId, out AreaState? area))
                {
                    areaMultiplier = area.RevenueMultiplier;
                    decorationMultiplier = area.DecorationMultiplier;
                }
            }

            MultiplierSet context = Calculator.BuildContext(ticket.SpeciesMultiplier, areaMultiplier, decorationMultiplier);
            if (includeDirty)
            {
                context.Set(MultiplierKeys.Dirty, dirty && Settings.DirtyProfitMultiplier > 0m ? Settings.DirtyProfitMultiplier : 1m);
            }

            return context;
        }

        /// <summary>Serve chỉ khóa tip/thời gian ăn; tiền được tính khi ăn xong.</summary>
        public Result ServeOrder(string ticketId)
        {
            if (!_tickets.TryGetValue(ticketId, out OrderTicket? ticket)
                || !_tables.TryGetValue(ticket.TableId, out TableState? table))
            {
                return Result.Failure("ORDER_NOT_FOUND");
            }

            return ticket.Serve(BuildCurrentContext(ticket, includeDirty: false), new OrderRules(Settings.TipMultiplier, Settings.TipTimeRatio), Calculator, table.IsDirty, Settings.DirtyProfitMultiplier, Events.EatingTimeMultiplier);
        }

        /// <summary>Cộng tiền khi khách ăn xong, dùng hệ số hiện tại của species/area/decoration/dirty.</summary>
        public Result SettleEatenOrders()
        {
            foreach (OrderTicket ticket in _tickets.Values.ToList())
            {
                if (!ticket.IsSent || !ticket.IsFinishedEating)
                {
                    continue;
                }

                decimal profit = ticket.Settle(BuildCurrentContext(ticket), Calculator);
                if (profit > 0m)
                {
                    Result recorded = Tracker.RecordProfit(profit);
                    if (!recorded.Ok)
                    {
                        return recorded;
                    }

                    RevenueChanged?.Invoke(Tracker.TotalRevenue);
                }

                _tickets.Remove(ticket.TicketId);
            }

            return Result.Success();
        }

        /// <summary>Hủy đơn khi khách rời sớm; không cộng tiền cho đơn này.</summary>
        public Result CancelOrder(string ticketId)
        {
            if (!_tickets.TryGetValue(ticketId, out OrderTicket? ticket))
            {
                return Result.Failure("ORDER_NOT_FOUND");
            }

            Result cancelled = ticket.Cancel();
            if (!cancelled.Ok)
            {
                return cancelled;
            }

            _tickets.Remove(ticketId);
            return Result.Success();
        }

        public Result<ThiefRuntime> SpawnThief(string thiefId, ThiefRules rules, decimal baseProbability)
        {
            if (_thieves.ContainsKey(thiefId))
            {
                return Result<ThiefRuntime>.Failure("DUPLICATE_THIEF");
            }

            if (!Events.TryRollThief(baseProbability, Settings.DifficultyMultiplier, Day.DayMultiplier))
            {
                return Result<ThiefRuntime>.Failure("THIEF_NOT_SPAWNED");
            }

            // Tiền bị "giữ" lúc bắt đầu trộm; trả lại nếu bị đánh bại, giữ lại nếu trốn thoát.
            ThiefRuntime thief = ThiefRuntime.Spawn(thiefId, rules.BaseHp, Settings.DifficultyMultiplier, Day.DayMultiplier, Wallet.Snapshot(), rules.StealRate, rules.BaseSpeed);
            Wallet.TrySpend(thief.StolenSnapshot);
            _thieves[thiefId] = thief;
            return Result<ThiefRuntime>.Success(thief);
        }

        public Result ResolveThief(string thiefId, bool defeated)
        {
            if (!_thieves.TryGetValue(thiefId, out ThiefRuntime? thief))
            {
                return Result.Failure("THIEF_NOT_FOUND");
            }

            if (defeated)
            {
                if (!thief.IsDefeated)
                {
                    return Result.Failure("THIEF_NOT_DEFEATED");
                }

                Wallet.Add(thief.StolenSnapshot);
                _thieves.Remove(thiefId);
                return Result.Success();
            }

            // Entity đã gọi Runtime.Escape() trước khi báo về Session; ở đây chỉ chốt sổ.
            if (thief.State.Current != ThiefState.Escaped)
            {
                Result escaped = thief.Escape();
                if (!escaped.Ok)
                {
                    return escaped;
                }
            }

            _thieves.Remove(thiefId);
            return Result.Success();
        }

        /// <summary>Trả về outcome nếu đã thắng/thua, ngược lại Undecided.</summary>
        public GameOutcome Tick(double deltaSeconds)
        {
            foreach (OrderTicket ticket in _tickets.Values.ToList())
            {
                if (ticket.IsSent)
                {
                    ticket.TickEating(deltaSeconds, BuildCurrentContext(ticket), Calculator);
                }
                else
                {
                    ticket.TickWait(deltaSeconds);
                }
            }

            SettleEatenOrders();

            bool newDay = Day.Tick(deltaSeconds);
            Events.Tick(deltaSeconds);

            bool sufurToday = Plan.IsSuFURDay(Day.CurrentDay);
            if (sufurToday && !Events.IsSuFURActive)
            {
                Events.BeginSuFUR();
            }
            else if (!sufurToday && Events.IsSuFURActive)
            {
                Events.EndSuFUR();
            }

            if (newDay)
            {
                Events.StartDay();
                StageResult? stage = Tracker.CompleteDay(Day.CurrentDay - 1);
                if (stage is not null)
                {
                    StageCompleted?.Invoke(stage);
                    if (!stage.Passed)
                    {
                        return PublishOutcome(Tracker.Outcome);
                    }
                }

                if (Day.IsPastLastDay(Settings.TotalDays))
                {
                    return PublishOutcome(Tracker.EvaluateFinal());
                }
            }

            return PublishOutcome(Tracker.Outcome);
        }

        private GameOutcome PublishOutcome(GameOutcome outcome)
        {
            if (outcome == _lastOutcome)
            {
                return outcome;
            }

            _lastOutcome = outcome;
            OutcomeChanged?.Invoke(outcome);
            return outcome;
        }
    }
}
