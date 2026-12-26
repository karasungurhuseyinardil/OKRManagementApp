using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OkrManagement.Common.Enum;
using OkrManagement.Common.Measures;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Seed
{
    /// <summary>
    /// Fills the database with four fictional demo companies, each with its own
    /// org chart and a cascade of OKRs over the previous, current and next
    /// period. The content comes from Seed/DemoData/demo-data.json, which
    /// tools/demo-data/generate.py writes; docs/demo-data.md lists the people.
    ///
    /// Only adds: a company whose name is already taken, or any of whose
    /// e-mail addresses is, is left out. Running it again therefore does nothing,
    /// except that demo key results stored before key results could be measured
    /// are given their values (see <see cref="MeasureExistingAsync"/>).
    /// </summary>
    public static class DemoDataSeeder
    {
        private const string ResourceName = "OkrManagement.DataAccess.Seed.DemoData.demo-data.json";

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        /// <param name="context">An unscoped context: it writes rows of several companies.</param>
        /// <param name="password">The password every demo account gets (Seed:DemoPassword).</param>
        /// <param name="now">The present, for progress that fits how far the current period has run.</param>
        /// <returns>The names of the companies added.</returns>
        public static async Task<IReadOnlyList<string>> SeedAsync(
            OkrManagementContext context, string? password, DateTime? now = null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Seed:DemoPassword is not set. The demo accounts take their password from it " +
                    "(environment variable Seed__DemoPassword); no demo data was added.");
            }

            var data = Load();
            var today = now ?? DateTime.UtcNow;

            var periods = await ResolvePeriodsAsync(context);
            if (periods.Count == 0)
            {
                return [];
            }

            var roles = await context.Roles
                .Where(r => r.Name == AppRoles.Manager || r.Name == AppRoles.User)
                .ToDictionaryAsync(r => r.Name, r => r.Id);

            if (roles.Count < 2)
            {
                throw new InvalidOperationException("The Manager and User roles must exist before demo data is added.");
            }

            var passwordHash = PasswordHasher.Hash(password);
            var added = new List<string>();

            for (var index = 0; index < data.Companies.Count; index++)
            {
                var company = data.Companies[index];

                if (!await IsFreeAsync(context, company))
                {
                    continue;
                }

                var seed = new CompanySeed(context, company, periods, roles, passwordHash, today, 1000 + index);

                await using (var transaction = await context.Database.BeginTransactionAsync())
                {
                    await seed.WriteAsync();
                    await transaction.CommitAsync();
                }

                context.ChangeTracker.Clear();
                added.Add(company.Name);
            }

            return added;
        }

        /// <summary>
        /// Gives the key results of demo companies added by an earlier version the
        /// start, target and unit the file has for them. Progress stays what it
        /// was; the current value is read back from it.
        /// </summary>
        /// <returns>How many key results were filled in.</returns>
        public static async Task<int> MeasureExistingAsync(OkrManagementContext context)
        {
            var filled = 0;

            foreach (var company in Load().Companies)
            {
                var emails = company.People.ToDictionary(p => p.Key, p => p.Email);

                // The numbers are part of the title, so owner and title name one
                // measure even where a key result returns in another period.
                var measures = company.Periods.Values
                    .SelectMany(p => p.Objectives)
                    .SelectMany(o => o.KeyResults.Select(kr => (Key: (emails[o.OwnerKey], kr.Title), KeyResult: kr)))
                    .GroupBy(x => x.Key)
                    .ToDictionary(g => g.Key, g => g.First().KeyResult);

                var addresses = emails.Values.ToList();
                var plain = await context.KeyResults
                    .IgnoreQueryFilters()
                    .Include(kr => kr.Owner)
                    .Where(kr => kr.TargetValue == null && addresses.Contains(kr.Owner.EmailAddress))
                    .ToListAsync();

                foreach (var keyResult in plain)
                {
                    if (!measures.TryGetValue((keyResult.Owner.EmailAddress, keyResult.Title), out var source))
                    {
                        continue;
                    }

                    var progress = keyResult.Progress ?? 0;
                    SetMeasure(keyResult, source, source.ValueShowing(progress));
                    filled++;
                }

                await context.SaveChangesAsync();
                context.ChangeTracker.Clear();
            }

            return filled;
        }

        private static void SetMeasure(KeyResult keyResult, DemoKeyResult source, decimal current)
        {
            keyResult.StartValue = source.Base;
            keyResult.TargetValue = source.Goal;
            keyResult.CurrentValue = current;
            keyResult.Unit = source.Unit;
        }

        private static DemoData Load()
        {
            using var stream = typeof(DemoDataSeeder).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"The embedded resource {ResourceName} is missing.");

            return JsonSerializer.Deserialize<DemoData>(stream, JsonOptions)
                ?? throw new InvalidOperationException("The demo data is empty.");
        }

        /// <summary>
        /// The current period and the ones right before and after it. A side with
        /// no period is left out, and so is its demo content.
        /// </summary>
        private static async Task<Dictionary<string, Period>> ResolvePeriodsAsync(OkrManagementContext context)
        {
            var all = await context.Periods.Where(p => p.IsActive).OrderBy(p => p.StartDate).ToListAsync();
            var current = all.FirstOrDefault(p => p.IsCurrent);

            var resolved = new Dictionary<string, Period>();
            if (current is null)
            {
                return resolved;
            }

            resolved["current"] = current;

            var previous = all.LastOrDefault(p => p.EndDate < current.StartDate);
            if (previous is not null)
            {
                resolved["previous"] = previous;
            }

            var next = all.FirstOrDefault(p => p.StartDate > current.EndDate);
            if (next is not null)
            {
                resolved["next"] = next;
            }

            return resolved;
        }

        private static async Task<bool> IsFreeAsync(OkrManagementContext context, DemoCompany company)
        {
            var normalized = SearchNormalizer.Normalize(company.Name);
            if (await context.Companies.IgnoreQueryFilters().AnyAsync(c => c.NormalizedName == normalized))
            {
                return false;
            }

            var emails = company.People.Select(p => p.Email).ToList();
            return !await context.Users.IgnoreQueryFilters().AnyAsync(u => emails.Contains(u.EmailAddress));
        }

        /// <summary>Writes one company and keeps the keys of the file mapped to its rows.</summary>
        private sealed class CompanySeed
        {
            private readonly OkrManagementContext _context;
            private readonly DemoCompany _company;
            private readonly Dictionary<string, Period> _periods;
            private readonly Dictionary<string, int> _roles;
            private readonly string _passwordHash;
            private readonly DateTime _today;
            private readonly Random _random;

            private readonly Dictionary<string, User> _users = [];

            public CompanySeed(
                OkrManagementContext context, DemoCompany company, Dictionary<string, Period> periods,
                Dictionary<string, int> roles, string passwordHash, DateTime today, int seed)
            {
                _context = context;
                _company = company;
                _periods = periods;
                _roles = roles;
                _passwordHash = passwordHash;
                _today = today;
                _random = new Random(seed);
            }

            public async Task WriteAsync()
            {
                var created = _today.AddDays(-180);

                var company = new Company
                {
                    Name = _company.Name,
                    NormalizedName = SearchNormalizer.Normalize(_company.Name),
                    IsActive = true,
                    CreatedDate = created,
                    UpdatedDate = created
                };
                _context.Companies.Add(company);
                await _context.SaveChangesAsync();

                var departments = _company.Departments.ToDictionary(d => d.Key, d => new Department
                {
                    CompanyId = company.Id,
                    Name = d.Name,
                    NormalizedName = SearchNormalizer.Normalize(d.Name),
                    IsActive = true,
                    CreatedDate = created,
                    UpdatedDate = created
                });
                _context.Departments.AddRange(departments.Values);
                await _context.SaveChangesAsync();

                foreach (var person in _company.People)
                {
                    _users[person.Key] = new User
                    {
                        CompanyId = company.Id,
                        FirstName = person.FirstName,
                        LastName = person.LastName,
                        EmailAddress = person.Email,
                        NormalizedSearch = SearchNormalizer.Combine(person.FirstName, person.LastName, person.Email),
                        PasswordHash = _passwordHash,
                        MustChangePassword = false,
                        DepartmentID = person.DepartmentKey is null ? null : departments[person.DepartmentKey].Id,
                        StartWorkDate = DateTime.SpecifyKind(
                            DateTime.ParseExact(person.StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                            DateTimeKind.Utc),
                        IsActive = true,
                        CreatedDate = created,
                        UpdatedDate = created
                    };
                }

                // The CEO is inserted first and the rest by depth, so a manager
                // always has an id before the people reporting to them.
                foreach (var person in _company.People)
                {
                    if (person.ManagerKey is not null)
                    {
                        _users[person.Key].Manager = _users[person.ManagerKey];
                    }
                }
                _context.Users.AddRange(_users.Values);
                await _context.SaveChangesAsync();

                _context.UserRoles.AddRange(_company.People.Select(p => new UserRole
                {
                    UserId = _users[p.Key].Id,
                    RoleId = _roles[p.Role == AppRoles.Manager ? AppRoles.Manager : AppRoles.User],
                    IsActive = true
                }));

                foreach (var department in _company.Departments)
                {
                    departments[department.Key].DepartmentManagerID = _users[department.HeadKey].Id;
                }
                await _context.SaveChangesAsync();

                foreach (var (name, content) in _company.Periods)
                {
                    if (_periods.TryGetValue(name, out var period))
                    {
                        await WritePeriodAsync(company.Id, period, name, content);
                    }
                }
            }

            private async Task WritePeriodAsync(int companyId, Period period, string name, DemoPeriod content)
            {
                var start = DateTime.SpecifyKind(period.StartDate, DateTimeKind.Utc);
                var end = DateTime.SpecifyKind(period.EndDate, DateTimeKind.Utc);
                var created = start.AddDays(3);
                var elapsed = Elapsed(start, end);

                // Progress first, in memory, the way ProgressRollupService derives it:
                // key results someone took on follow those objectives, objectives
                // follow their key results, company objectives their linked ones.
                var leaf = new Dictionary<string, int>();
                foreach (var keyResult in content.Objectives.SelectMany(o => o.KeyResults))
                {
                    // Counted in whole units, so progress is what the value makes it.
                    leaf[keyResult.Key] = keyResult.ProgressOf(
                        keyResult.ValueNear(LeafProgress(keyResult.Profile, name, elapsed)));
                }
                var rollup = new Rollup(content.Objectives, leaf);

                var companyObjectives = content.CompanyObjectives.ToDictionary(c => c.Key, c => new CompanyObjective
                {
                    CompanyId = companyId,
                    PeriodId = period.Id,
                    Title = c.Title,
                    Weight = c.Weight,
                    IsActive = true,
                    CreatedDate = created,
                    UpdatedDate = created
                });

                foreach (var (key, companyObjective) in companyObjectives)
                {
                    var linked = content.Objectives
                        .Where(o => o.CompanyObjectiveKey == key && !o.Cancelled)
                        .ToList();

                    var progress = 0;
                    if (linked.Count > 0)
                    {
                        var totalWeight = linked.Sum(o => o.Weight);
                        progress = totalWeight > 0
                            ? (int)Math.Round(linked.Sum(o => (double)rollup.Objective(o.Key) * o.Weight) / totalWeight)
                            : (int)Math.Round(linked.Average(o => (double)rollup.Objective(o.Key)));
                    }

                    companyObjective.Progress = progress;
                    companyObjective.StatusId = progress >= 100 ? (int)OkrStatus.Tamamlandi : (int)OkrStatus.DevamEdiyor;
                }
                _context.CompanyObjectives.AddRange(companyObjectives.Values);

                var objectives = content.Objectives.ToDictionary(o => o.Key, o =>
                {
                    var progress = rollup.Objective(o.Key);
                    return new OkrObjective
                    {
                        CompanyId = companyId,
                        PeriodId = period.Id,
                        Title = o.Title,
                        Weight = o.Weight,
                        Progress = progress,
                        StatusId = o.Cancelled
                            ? (int)OkrStatus.Vazgecildi
                            : progress >= 100 ? (int)OkrStatus.Tamamlandi : (int)OkrStatus.DevamEdiyor,
                        IsActive = true,
                        CreatedDate = created,
                        UpdatedDate = created
                    };
                });
                _context.OkrObjectives.AddRange(objectives.Values);
                await _context.SaveChangesAsync();

                var keyResults = new Dictionary<string, KeyResult>();
                var histories = new List<(KeyResult KeyResult, DemoKeyResult Source, int Progress, int OwnerId)>();

                foreach (var objective in content.Objectives)
                {
                    var owner = _users[objective.OwnerKey];

                    _context.OkrObjectiveUsers.Add(new OkrObjectiveUser
                    {
                        OkrObjectiveId = objectives[objective.Key].Id,
                        UserId = owner.Id,
                        IsActive = true
                    });

                    if (objective.CompanyObjectiveKey is not null)
                    {
                        _context.CompanyObjectiveOkrObjectives.Add(new CompanyObjectiveOkrObjective
                        {
                            CompanyObjectiveId = companyObjectives[objective.CompanyObjectiveKey].Id,
                            ObjectiveId = objectives[objective.Key].Id,
                            IsActive = true
                        });
                    }

                    foreach (var source in objective.KeyResults)
                    {
                        var progress = rollup.KeyResult(source.Key);
                        var keyResult = new KeyResult
                        {
                            Title = source.Title,
                            OwnerId = owner.Id,
                            OkrObjectiveId = objectives[objective.Key].Id,
                            Weight = Math.Max(source.Weight, 1),
                            TargetDate = end,
                            Progress = progress,
                            IsActive = true,
                            CreatedDate = created,
                            UpdatedDate = created
                        };
                        SetMeasure(keyResult, source, source.ValueShowing(progress));
                        keyResults[source.Key] = keyResult;
                        _context.KeyResults.Add(keyResult);

                        if (source.Profile is not null && progress > 0)
                        {
                            histories.Add((keyResult, source, progress, owner.Id));
                        }
                    }
                }
                await _context.SaveChangesAsync();

                // Who took on whose key result: the cascade from one level to the next.
                foreach (var objective in content.Objectives.Where(o => o.ParentKrKey is not null))
                {
                    _context.KeyResultOkrObjectives.Add(new KeyResultOkrObjective
                    {
                        KeyResultId = keyResults[objective.ParentKrKey!].Id,
                        ObjectiveId = objectives[objective.Key].Id,
                        IsActive = true
                    });
                }

                var lastUpdate = _today < end ? _today : end;
                foreach (var (keyResult, source, progress, ownerId) in histories)
                {
                    keyResult.UpdatedDate = AddHistory(keyResult, source, progress, ownerId, created, lastUpdate);
                }
                await _context.SaveChangesAsync();
            }

            /// <summary>
            /// A few check-ins that climb to the key result's progress, each noting
            /// the measured value at the time. Returns when the last one was made.
            /// </summary>
            private DateTime AddHistory(
                KeyResult keyResult, DemoKeyResult source, int progress, int ownerId, DateTime from, DateTime to)
            {
                var steps = progress >= 100 ? 3 : 1 + _random.Next(3);
                var rates = Enumerable.Range(0, steps - 1)
                    .Select(_ => _random.Next(5, Math.Max(progress, 6)))
                    .Append(progress)
                    .OrderBy(r => r)
                    .ToList();

                var span = Math.Max((to - from).TotalDays, 1);
                var previous = 0;
                var date = from;

                for (var i = 0; i < rates.Count; i++)
                {
                    var isLast = i == rates.Count - 1;
                    var value = isLast ? keyResult.CurrentValue!.Value : source.ValueNear(rates[i]);
                    var rate = isLast ? progress : Math.Clamp(source.ProgressOf(value), previous, progress);
                    date = from.AddDays(span * (i + 1) / (rates.Count + 0.5)).AddHours(_random.Next(8, 18));
                    if (date > to)
                    {
                        date = to;
                    }

                    _context.KeyResultTransactions.Add(new KeyResultTransaction
                    {
                        KeyResultId = keyResult.Id,
                        Content = Note(source, value),
                        Value = value,
                        StartingRate = previous,
                        EndingRate = rate,
                        UpdatedByUserId = ownerId,
                        UpdatedDate = date
                    });
                    previous = rate;
                }

                return date;
            }

            private static string Note(DemoKeyResult source, decimal value)
            {
                // The API runs with invariant globalization, so no tr-TR culture:
                // invariant groups with ',' and a '.' point, which Turkish swaps.
                var text = Math.Round(value, source.Decimals)
                    .ToString("N" + source.Decimals, CultureInfo.InvariantCulture);
                if (source.Lang == "tr")
                {
                    text = string.Concat(text.Select(c => c switch { ',' => '.', '.' => ',', _ => c }));
                }

                return source.Note.Replace("{v}", text);
            }

            /// <summary>How far through the period today is, from 0 to 1.</summary>
            private double Elapsed(DateTime start, DateTime end)
            {
                if (_today <= start)
                {
                    return 0;
                }

                if (_today >= end)
                {
                    return 1;
                }

                return (_today - start).TotalDays / Math.Max((end - start).TotalDays, 1);
            }

            /// <summary>
            /// Progress that lands the key result in the health its profile names:
            /// health compares progress with the share of the period gone by.
            /// </summary>
            private int LeafProgress(string? profile, string period, double elapsed)
            {
                if (profile is null || profile == "notStarted" || period == "next")
                {
                    return 0;
                }

                if (profile == "completed")
                {
                    return 100;
                }

                double value;
                if (period == "previous")
                {
                    value = profile switch
                    {
                        "onTrack" => _random.Next(80, 96),
                        "atRisk" => _random.Next(60, 76),
                        _ => _random.Next(35, 56)
                    };
                }
                else
                {
                    var expected = elapsed * 100;
                    value = profile switch
                    {
                        "onTrack" => expected + _random.Next(-5, 9),
                        "atRisk" => expected - _random.Next(12, 23),
                        _ => expected - _random.Next(30, 46)
                    };
                }

                return (int)Math.Clamp(Math.Round(value), 3, 97);
            }
        }

        /// <summary>The progress of each objective and key result, derived as the app derives it.</summary>
        private sealed class Rollup
        {
            private readonly Dictionary<string, DemoObjective> _objectives;
            private readonly Dictionary<string, List<DemoObjective>> _takers;
            private readonly Dictionary<string, int> _leaf;
            private readonly Dictionary<string, int> _objectiveProgress = [];
            private readonly Dictionary<string, int> _keyResultProgress = [];

            public Rollup(IReadOnlyList<DemoObjective> objectives, Dictionary<string, int> leaf)
            {
                _objectives = objectives.ToDictionary(o => o.Key);
                _takers = objectives
                    .Where(o => o.ParentKrKey is not null && !o.Cancelled)
                    .GroupBy(o => o.ParentKrKey!)
                    .ToDictionary(g => g.Key, g => g.ToList());
                _leaf = leaf;
            }

            public int Objective(string key)
            {
                if (_objectiveProgress.TryGetValue(key, out var known))
                {
                    return known;
                }

                var keyResults = _objectives[key].KeyResults;
                var progress = 0;
                if (keyResults.Count > 0)
                {
                    var totalWeight = keyResults.Sum(kr => Math.Max(kr.Weight, 1));
                    progress = (int)Math.Round(
                        keyResults.Sum(kr => (double)KeyResult(kr.Key) * Math.Max(kr.Weight, 1)) / totalWeight);
                }

                return _objectiveProgress[key] = progress;
            }

            public int KeyResult(string key)
            {
                if (_keyResultProgress.TryGetValue(key, out var known))
                {
                    return known;
                }

                var progress = _takers.TryGetValue(key, out var takers)
                    ? (int)Math.Round(takers.Average(o => (double)Objective(o.Key)))
                    : _leaf.GetValueOrDefault(key);

                return _keyResultProgress[key] = progress;
            }
        }

        private sealed record DemoData(int Version, List<DemoCompany> Companies);

        private sealed record DemoCompany(
            string Name, string Domain, List<DemoDepartment> Departments, List<DemoPerson> People,
            Dictionary<string, DemoPeriod> Periods);

        private sealed record DemoDepartment(string Key, string Name, string HeadKey);

        private sealed record DemoPerson(
            string Key, string FirstName, string LastName, string Email, string? DepartmentKey,
            string? ManagerKey, string Role, string StartDate);

        private sealed record DemoPeriod(List<DemoCompanyObjective> CompanyObjectives, List<DemoObjective> Objectives);

        private sealed record DemoCompanyObjective(string Key, string Title, int Weight);

        private sealed record DemoObjective(
            string Key, string OwnerKey, string Title, int Weight, string? CompanyObjectiveKey,
            string? ParentKrKey, bool Cancelled, List<DemoKeyResult> KeyResults);

        private sealed record DemoKeyResult(
            string Key, string Title, int Weight, string? Profile, string Note, decimal Base, decimal Goal,
            int Decimals, string Lang)
        {
            /// <summary>What the note writes around its value: "Güncel değer: {v} gün (…" counts "gün".</summary>
            public string? Unit
            {
                get
                {
                    var from = Note.IndexOf(": ", StringComparison.Ordinal) + 2;
                    var to = Note.IndexOf(" (", StringComparison.Ordinal);
                    var unit = Note[from..to].Replace("{v}", string.Empty).Trim();

                    return unit.Length == 0 ? null : unit;
                }
            }

            public int ProgressOf(decimal value) => KeyResultMeasure.ProgressOf(Base, Goal, value);

            /// <summary>
            /// The value closest to a progress, in the steps this measure is counted
            /// in. Only a finished one lands on the goal.
            /// </summary>
            public decimal ValueNear(int progress)
            {
                var value = KeyResultMeasure.ValueAt(Base, Goal, progress, Decimals);
                if (progress >= 100 || value != Goal)
                {
                    return value;
                }

                var step = 1m;
                for (var i = 0; i < Decimals; i++)
                {
                    step /= 10;
                }

                return Goal > Base ? Goal - step : Goal + step;
            }

            /// <summary>A value that reads as exactly this progress, with as few decimals as that takes.</summary>
            public decimal ValueShowing(int progress)
            {
                for (var decimals = Decimals; decimals < KeyResultMeasure.Decimals; decimals++)
                {
                    var value = KeyResultMeasure.ValueAt(Base, Goal, progress, decimals);
                    if (ProgressOf(value) == progress)
                    {
                        return value;
                    }
                }

                return KeyResultMeasure.ValueAt(Base, Goal, progress);
            }
        }
    }
}
