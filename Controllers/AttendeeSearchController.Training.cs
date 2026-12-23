using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRAttendMvc.Models;
using System.Globalization;
using System.Text;

namespace QRAttendMvc.Controllers
{
    public partial class AttendeeSearchController
    {
        private bool IsTrainingInquiry => HttpContext.Session.GetString("EVENT_KBN") is "10" or "11";

        private record TrainingPersonKey(bool IsEmployee, string Id, string? UnlinkedEvent = null);

        private async Task<List<AttendeeSearchRow>> SearchTrainingAsync(
            string? companyKana, string? companyName, string? nameKana, string? name, string? id,
            string? birthDate, string? filter, string? primeOffice, string? includeSecond,
            string? participantType, string? sort, string? dir, string? rosterFilter)
        {
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
            var eventKbn = HttpContext.Session.GetString("EVENT_KBN");
            if (string.IsNullOrWhiteSpace(kaisaiCd)) return [];

            var events = _db.KaisaiEvents.AsNoTracking().Where(e => e.EventKbn == eventKbn);
            var current = await events.FirstOrDefaultAsync(e => e.KaisaiCd == kaisaiCd);
            if (current == null) return [];

            var groupCd = current.GroupCd?.Trim();
            var linked = new List<Gt01KaisaiEvent> { current };
            if (!string.IsNullOrEmpty(groupCd))
                linked.AddRange(await events.Where(e => e.KaisaiCd != current.KaisaiCd &&
                    e.GroupCd != null && e.GroupCd.Trim() == groupCd).ToListAsync());
            var ordered = linked.OrderBy(e => TrainingDate(e.KaisaiYmd))
                .ThenBy(e => e.StartTime?.Trim().Replace(":", "").PadLeft(4, '0'), StringComparer.Ordinal)
                .ThenBy(e => e.KaisaiCd, StringComparer.Ordinal).ToList();
            var first = ordered[0];
            var second = ordered.ElementAtOrDefault(1);
            var codes = ordered.Select(e => e.KaisaiCd).ToArray();

            var includeWorkers = participantType != "employee";
            var includeEmployees = participantType != "worker" && string.IsNullOrWhiteSpace(companyKana) && string.IsNullOrWhiteSpace(birthDate);
            var birthKey = NormalizeBirthDateToYmd8(birthDate);
            if (!string.IsNullOrWhiteSpace(birthDate) && birthKey == null) return [];
            var combinedFilter = filter == "5";
            var masterFilter = filter == "4";
            var includeRoster = rosterFilter == "listed";
            var excludeRoster = rosterFilter == "unlisted";
            var includeRosterWithoutHistory = combinedFilter || (includeRoster && filter is not ("2" or "3" or "4"));
            var roster = new Dictionary<TrainingPersonKey, Gt02EventParticipant>();
            if (combinedFilter || includeRoster || excludeRoster)
            {
                var rosterEntries = await _db.EventParticipants.AsNoTracking()
                    .Where(p => codes.Contains(p.KaisaiCd) && (p.TrainingKbn == "01" || p.TrainingKbn == "02"))
                    .ToListAsync();
                foreach (var entry in rosterEntries.OrderBy(p => p.KaisaiCd.Trim() == first.KaisaiCd.Trim() ? 0 : 1))
                {
                    var trainingId = entry.TrainingId.Trim().ToUpperInvariant();
                    if (trainingId.Length > 0)
                        roster.TryAdd(new TrainingPersonKey(entry.TrainingKbn.Trim() == "02", trainingId), entry);
                }
            }

            var records = await _db.EntryExitLogs.AsNoTracking().Where(r => codes.Contains(r.KaisaiCd)).ToListAsync();

            TrainingPersonKey Key(Tt02EntryExit row)
            {
                var employee = row.Type?.Trim() == "3";
                var original = row.EmployeeCd.Trim();
                var regular = row.TempEmployeeCd?.Trim();
                if (employee) return new(true, (string.IsNullOrEmpty(regular) ? original : regular).ToUpperInvariant());
                if (!string.IsNullOrEmpty(regular)) return new(false, regular.ToUpperInvariant());
                var type = row.Type?.Trim();
                var isRegular = type == "1" || (type != "5" && original.Length == 10 && original.All(c => c is >= '0' and <= '9'));
                return new(false, original.ToUpperInvariant(), isRegular ? null : row.KaisaiCd.Trim());
            }

            var histories = records.GroupBy(Key).ToDictionary(g => g.Key, g => g.GroupBy(r => r.KaisaiCd.Trim())
                .ToDictionary(day => day.Key, day => day.OrderBy(r => combinedFilter && string.IsNullOrWhiteSpace(r.EntryTime) ? 1 : 0)
                    .ThenBy(r => r.EmployeeCd.Trim().Equals(g.Key.Id, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                    .ThenBy(r => r.EmployeeCd, StringComparer.Ordinal).First()));
            var people = histories.Keys.ToHashSet();
            if (includeRosterWithoutHistory)
                people.UnionWith(roster.Keys);

            var employees = includeEmployees ? await _db.JsEmployees.AsNoTracking().ToListAsync() : [];
            var employeeById = employees.ToDictionary(e => e.SyainNo.Trim(), StringComparer.OrdinalIgnoreCase);
            var workers = includeWorkers && masterFilter ? await _db.Employees.AsNoTracking().ToListAsync() : [];
            var today = DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var activeWorkers = workers.Where(w => string.CompareOrdinal(w.RetireYmd?.Trim(), today) >= 0)
                .ToLookup(w => w.EmployeeCd.Trim(), StringComparer.OrdinalIgnoreCase);
            var rosterWorkers = workers;
            if (includeWorkers && includeRosterWithoutHistory)
            {
                var rosterWorkerIds = roster.Keys.Where(p => !p.IsEmployee && !histories.ContainsKey(p))
                    .Select(p => p.Id).ToArray();
                if (rosterWorkerIds.Length > 0)
                    rosterWorkers = await _db.Employees.AsNoTracking()
                        .Where(w => rosterWorkerIds.Contains(w.EmployeeCd)).ToListAsync();
            }
            var rosterWorkersById = rosterWorkers.ToLookup(w => w.EmployeeCd.Trim(), StringComparer.OrdinalIgnoreCase);
            if (masterFilter)
            {
                people.UnionWith(employees.Select(e => new TrainingPersonKey(true, e.SyainNo.Trim().ToUpperInvariant())));
                people.UnionWith(activeWorkers.Select(g => new TrainingPersonKey(false, g.Key.ToUpperInvariant())));
            }

            var companies = includeWorkers ? await _db.Cooperates.AsNoTracking().ToListAsync() : [];
            var companyById = companies.ToDictionary(c => c.CooperateCd.Trim(), StringComparer.OrdinalIgnoreCase);
            var primaryOnly = includeWorkers && (string.IsNullOrWhiteSpace(primeOffice)
                ? !IsIncludeSecondChecked(includeSecond)
                : primeOffice != "9");
            var primary = primaryOnly
                ? (await _db.Database.SqlQueryRaw<string>("SELECT DISTINCT COOPERATE_CD1 AS [Value] FROM dbo.GM05_COOPERATE_SUBCONTRACT WHERE COOPERATE_CD1 IS NOT NULL AND COOPERATE_CD1 <> '2'").ToListAsync())
                    .Select(c => c.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase)
                : null;

            bool MatchesWorker(AttendeeSearchRow row, string? rawBirth) =>
                (primary == null || (companyById.ContainsKey(row.CooperateCd) && primary.Contains(row.CooperateCd))) &&
                Matches(row.CompanyNameKana, companyKana) && Matches(row.CompanyName, companyName) &&
                Matches(row.WorkerNameKana, nameKana, true) && Matches(row.WorkerName, name, true) &&
                StartsWith(row.WorkerId, id) && (birthKey == null || NormalizeBirthDateToYmd8(rawBirth) == birthKey);

            bool MatchesHistory(Tt02EntryExit? row)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.EntryTime)) return false;
                var exited = !string.IsNullOrWhiteSpace(row.ExitTime);
                return filter switch { "2" => exited, "3" => !exited, _ => true };
            }

            var rows = new List<AttendeeSearchRow>();
            foreach (var person in people)
            {
                if (person.IsEmployee ? !includeEmployees : !includeWorkers) continue;
                roster.TryGetValue(person, out var rosterEntry);
                if ((includeRoster && rosterEntry == null) || (excludeRoster && rosterEntry != null)) continue;
                var allowMissingHistory = includeRosterWithoutHistory && rosterEntry != null;

                histories.TryGetValue(person, out var history);
                var r1 = history?.GetValueOrDefault(first.KaisaiCd.Trim());
                var r2 = second == null ? null : history?.GetValueOrDefault(second.KaisaiCd.Trim());
                if (!masterFilter && !allowMissingHistory && !MatchesHistory(r1) && !MatchesHistory(r2)) continue;

                AttendeeSearchRow? result;
                if (person.IsEmployee)
                {
                    employeeById.TryGetValue(person.Id, out var employee);
                    if (masterFilter && employee == null) continue;
                    var record = new[] { r1, r2 }.FirstOrDefault(r => r != null &&
                        (masterFilter || allowMissingHistory || MatchesHistory(r)) &&
                        StartsWith(r.EmployeeCd.Trim(), id));
                    if (history != null && record == null) continue;
                    result = new AttendeeSearchRow
                    {
                        ParticipantType = "]‹Æˆõ",
                        WorkerId = record?.EmployeeCd.Trim() ?? employee?.SyainNo.Trim() ?? person.Id,
                        CompanyName = employee?.BusyoName ?? "",
                        WorkerName = FullName(employee?.FamilyName ?? record?.FamilyName ?? rosterEntry?.FamilyName,
                            employee?.FirstName ?? record?.FirstName ?? rosterEntry?.FirstName),
                        WorkerNameKana = FullName(employee?.FamilyNameKana ?? record?.FamilyNameKana, employee?.FirstNameKana ?? record?.FirstNameKana)
                    };
                    if (!StartsWith(result.WorkerId, id) || !Matches(result.CompanyName, companyName) ||
                        !Matches(result.WorkerName, name, true) || !Matches(result.WorkerNameKana, nameKana, true)) continue;
                }
                else
                {
                    AttendeeSearchRow Worker(string workerId, string? cooperateCd, string? family, string? given, string? familyKana,
                        string? givenKana, string? birth, string? retire, string? rosterCompanyName = null)
                    {
                        var companyCode = cooperateCd?.Trim() ?? "";
                        companyById.TryGetValue(companyCode, out var company);
                        return new AttendeeSearchRow
                        {
                            ParticipantType = "ì‹Æˆõ", WorkerId = workerId, CooperateCd = companyCode,
                            CompanyName = company?.CompanyName ?? rosterCompanyName ?? "", CompanyNameKana = company?.CompanyNameKana ?? "",
                            WorkerName = FullName(family, given), WorkerNameKana = FullName(familyKana, givenKana),
                            BirthDate = FormatTrainingDate(birth), ExcludeDate = FormatTrainingDate(retire)
                        };
                    }

                    result = null;
                    foreach (var record in new[] { r1, r2 })
                    {
                        if (record == null || (!masterFilter && !allowMissingHistory && !MatchesHistory(record))) continue;
                        var candidate = Worker(record.EmployeeCd.Trim(), record.CooperateCd, record.FamilyName, record.FirstName,
                            record.FamilyNameKana, record.FirstNameKana, record.BirthYmd, null);
                        if (MatchesWorker(candidate, record.BirthYmd)) { result = candidate; break; }
                    }
                    if (result == null && masterFilter && person.UnlinkedEvent == null && history == null)
                    {
                        foreach (var worker in activeWorkers[person.Id].OrderBy(w => w.CooperateCd, StringComparer.Ordinal))
                        {
                            var candidate = Worker(worker.EmployeeCd.Trim(), worker.CooperateCd, worker.FamilyName, worker.FirstName,
                                worker.FamilyNameKana, worker.FirstNameKana, worker.BirthYmd, worker.RetireYmd);
                            if (MatchesWorker(candidate, worker.BirthYmd)) { result = candidate; break; }
                        }
                    }
                    if (result == null && allowMissingHistory && history == null && rosterEntry != null)
                    {
                        var cooperateCd = rosterEntry.CooperateCd?.Trim();
                        var worker = rosterWorkersById[person.Id].FirstOrDefault(w =>
                            string.Equals(w.CooperateCd.Trim(), cooperateCd, StringComparison.OrdinalIgnoreCase));
                        var candidate = Worker(person.Id, cooperateCd, rosterEntry.FamilyName ?? worker?.FamilyName,
                            rosterEntry.FirstName ?? worker?.FirstName, worker?.FamilyNameKana, worker?.FirstNameKana,
                            worker?.BirthYmd, worker?.RetireYmd, rosterEntry.CompanyName);
                        if (MatchesWorker(candidate, worker?.BirthYmd)) result = candidate;
                    }
                    if (result == null) continue;
                }

                result.AttendanceDate1 = FormatTrainingDate(first.KaisaiYmd);
                result.AttendanceDate2 = FormatTrainingDate(second?.KaisaiYmd);
                result.LastInTime = FormatTrainingTime(r1?.EntryTime);
                result.LastOutTime = FormatTrainingTime(r1?.ExitTime);
                result.EntryTime2 = FormatTrainingTime(r2?.EntryTime);
                result.ExitTime2 = FormatTrainingTime(r2?.ExitTime);
                rows.Add(result);
                if (rows.Count > SearchResultLimit)
                    return rows;
            }

            var column = AttendeeSearchRow.TrainingColumns.FirstOrDefault(c =>
                string.Equals(c.Key, sort, StringComparison.OrdinalIgnoreCase)).Value ?? (r => r.WorkerId);
            var sorted = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase)
                ? rows.OrderByDescending(column, StringComparer.CurrentCulture)
                : rows.OrderBy(column, StringComparer.CurrentCulture);
            return sorted.ThenBy(r => r.WorkerId, StringComparer.Ordinal).ThenBy(r => r.ParticipantType, StringComparer.Ordinal).ToList();
        }

        private static string FullName(string? family, string? given) => $"{family?.Trim()} {given?.Trim()}".Trim();
        private static string? TrainingDate(string? value) => NormalizeBirthDateToYmd8(value);
        private static string? FormatTrainingDate(string? value) => TrainingDate(value) is { } ymd
            ? $"{ymd[..4]}/{ymd[4..6]}/{ymd[6..]}" : null;
        private static string? FormatTrainingTime(string? value) => value?.Trim() is { Length: 4 } hm
            ? $"{hm[..2]}:{hm[2..]}" : value?.Trim();

        private static bool StartsWith(string value, string? term) => string.IsNullOrWhiteSpace(term) ||
            value.StartsWith(term.Trim().Normalize(NormalizationForm.FormKC), StringComparison.OrdinalIgnoreCase);

        private static bool Matches(string? value, string? term, bool ignoreSpaces = false)
        {
            if (string.IsNullOrWhiteSpace(term)) return true;
            string Normalize(string s)
            {
                s = s.Trim().Normalize(NormalizationForm.FormKC);
                return ignoreSpaces ? string.Concat(s.Where(c => !char.IsWhiteSpace(c))) : s;
            }
            return Normalize(value ?? "").Contains(Normalize(term), StringComparison.OrdinalIgnoreCase);
        }

        private FileResult ExportTraining(IEnumerable<AttendeeSearchRow> rows)
        {
            var columns = AttendeeSearchRow.TrainingColumns;
            var csv = new StringBuilder();
            csv.AppendLine(string.Join(",", columns.Select(c => c.Header)));
            foreach (var row in rows)
                csv.AppendLine(string.Join(",", columns.Select(c => EscapeTrainingCsv(c.Value(row)))));

            var utf8 = new UTF8Encoding(true);
            return File(utf8.GetPreamble().Concat(utf8.GetBytes(csv.ToString())).ToArray(),
                "text/csv", $"attendee_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }

        private static string EscapeTrainingCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            var leading = value.TrimStart();
            if (value[0] is '\t' or '\r' or '\n' || (leading.Length > 0 && leading[0] is '=' or '+' or '-' or '@'))
                value = "'" + value;
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}
