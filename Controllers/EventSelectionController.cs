using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using QRAttendMvc.Models;
using QRAttendMvc.Services;
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace QRAttendMvc.Controllers
{
    public class EventSelectionController : BaseController
    {
        private readonly AppDbContext _db;

        private const string SessionKeyCurrentKaisaiCd = "CurrentKaisaiCd";
        private const string SessionKeyEventKbn = "EVENT_KBN";

        /* 追加 2026.02.16 Takada */
        private const string SessionKeyEventDate = "SelectedEventDate";
        private const string SessionKeyKubun = "SelectedKubun";
        private const string SessionKeyKyoten = "SelectedKyoten";
        private const string SessionKeyPlace = "SelectedPlace";
        private const string SessionKeyStartTime = "SelectedStartTime";
        private const string SessionKeyEndTime = "SelectedEndTime";
        private const string SessionKeyUketsuke = "SelectedUketsuke";

        public EventSelectionController(IActionLogService logService, AppDbContext db)
                : base(logService)
        {
            _db = db;
        }

        private IQueryable<Gt01KaisaiEvent> GetSelectableEvents()
        {
            var branchCd = HttpContext.Session.GetString("BRANCH_CD");
            var eventKbn = HttpContext.Session.GetString(SessionKeyEventKbn);

            if (eventKbn is not ("01" or "10" or "11"))
                return _db.KaisaiEvents.Where(e => false);

            var events = _db.KaisaiEvents.Where(e => e.EventKbn == eventKbn && e.KaisaiYmd != null);
            return eventKbn == "01" ? events.Where(e => e.BranchCd == branchCd) : events;
        }

        private void ClearCurrentEvent()
        {
            var session = HttpContext.Session;
            session.Remove(SessionKeyCurrentKaisaiCd);
            session.Remove(SessionKeyEventDate);
            session.Remove(SessionKeyKubun);
            session.Remove(SessionKeyKyoten);
            session.Remove(SessionKeyPlace);
            session.Remove(SessionKeyStartTime);
            session.Remove(SessionKeyEndTime);
            session.Remove(SessionKeyUketsuke);
        }

        /// <summary>
        /// A03（選択）ログ：EVENT_CD には必ず KaisaiCd（開催コード）を入れる
        /// </summary>
        private async Task WriteSelectLogAsync(string? kaisaiCd)
        {
            await _logService.ActionLogSaveAsync(
                screenId: "G20",
                actionCd: "A03",
                eventCd: null,
                uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                uTimeStamp: DateTime.Now
            );
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userBranch = HttpContext.Session.GetString("BRANCH_CD") ?? string.Empty;
            var empCd = HttpContext.Session.GetString("EMPLOYEE_CD") ?? string.Empty;

            ViewBag.LoginText = (!string.IsNullOrEmpty(userBranch) && !string.IsNullOrEmpty(empCd))
                ? $"{userBranch}-{empCd}"
                : "XXXXXX-YYYYY";

            var today = DateTime.Today;
            var isTraining = HttpContext.Session.GetString(SessionKeyEventKbn) is "10" or "11";
            ViewBag.IsTraining = isTraining;

            var selectableEvents = GetSelectableEvents();
            var orderedEvents = isTraining
                ? selectableEvents.OrderBy(e => e.KaisaiCd)
                : selectableEvents.OrderBy(e => e.EventCd).ThenBy(e => e.StartTime);
            var events = (await orderedEvents.ToListAsync())
                .Where(e => TryParseKaisaiDate(e.KaisaiYmd!, out var d) && d.Date == today)
                .ToList();

            var currentKaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
            if (!events.Any(e => e.KaisaiCd == currentKaisaiCd))
                ClearCurrentEvent();

            // 0件
            if (events.Count == 0)
            {
                ViewData["BusinessMessage"] =
                    "本日、該当する開催イベントがありません。\n" +
                    (isTraining
                        ? "開催日・起動時のイベント区分・イベント登録状況をご確認ください。"
                        : "支店コード・開催日・起動時のイベント区分・イベント登録状況をご確認ください。");
                ViewBag.PreloadedEvents = Array.Empty<object>();

                // A01（画面アクセス）：未確定なので EVENT_CD=null
                await _logService.ActionLogSaveAsync(
                    screenId: "G20",
                    actionCd: "A01",
                    eventCd: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: DateTime.Now
                );

                return View();
            }

            Gt01KaisaiEvent? defaultEv = events[0];
            if (!isTraining)
            {
                var todayKey = today.ToString("yyyyMMdd");
                var latestTargetToday = await _db.TargetEvents
                    .Where(x => x.BranchCd == userBranch
                             && x.SelectYmdTime != null
                             && x.SelectYmdTime.Substring(0, 8) == todayKey)
                    .OrderByDescending(x => x.SelectYmdTime)
                    .FirstOrDefaultAsync();

                var kaisaiCd = latestTargetToday?.KaisaiCd?.Trim();
                defaultEv = string.IsNullOrWhiteSpace(kaisaiCd)
                    ? null
                    : events.FirstOrDefault(e => (e.KaisaiCd ?? "").Trim() == kaisaiCd);
            }

            // 1件なら自動確定
            if (events.Count == 1)
            {
                await SetCurrentEventAsync(events[0]);

                // A01：EVENT_CD=KaisaiCd
                await _logService.ActionLogSaveAsync(
                    screenId: "G20",
                    actionCd: "A01",
                    eventCd: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: DateTime.Now
                );

                ViewBag.AutoSelected = true;
                ViewBag.Selected = ToDetailVm(events[0]);
                ViewBag.PreloadedEvents = Array.Empty<object>();
                return View();
            }

            // 複数件：JSに渡す
            ViewBag.AutoSelected = false;
            ViewBag.PreloadedEvents = events.Select(e => new
            {
                e.KaisaiCd,    // ※保持（ログ用・将来拡張用）
                e.EventCd,
                e.EventName,
                StartTime = FormatHm(e.StartTime),
                StartTimeRaw = e.StartTime,
                ReceptTime = FormatHm(e.ReceptTime),
                EndTime = FormatHm(e.EndTime),
                KaisaiYmd = (TryParseKaisaiDate(e.KaisaiYmd ?? "", out var d) ? d.ToString("yyyy/MM/dd") : ""),
                e.BranchCd,
                BranchName = e.BranchName ?? "",
                Location = e.Location ?? "",
                e.Nendo,
                e.TrKbn,
                e.QrKbn
            }).ToList();

            // defaultEv があれば「確定状態」にする
            if (defaultEv != null)
            {
                await SetCurrentEventAsync(defaultEv);
                ViewBag.DefaultKaisaiCd = isTraining ? defaultEv.KaisaiCd : (defaultEv.EventCd ?? "").Trim();
                if (isTraining)
                    ViewBag.Selected = ToDetailVm(defaultEv);

                // A01：EVENT_CD=KaisaiCd
                await _logService.ActionLogSaveAsync(
                    screenId: "G20",
                    actionCd: "A01",
                    eventCd: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: DateTime.Now
                );
            }
            else
            {
                ViewBag.DefaultKaisaiCd = "";

                // A01：未確定なので EVENT_CD=null
                await _logService.ActionLogSaveAsync(
                    screenId: "G20",
                    actionCd: "A01",
                    eventCd: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: DateTime.Now
                );
            }

            return View();
        }

        /// <summary>区分一覧（EventCd + EventName）</summary>
        [HttpGet]
        public IActionResult GetDivisions()
        {
            var today = DateTime.Today;

            var list = GetSelectableEvents()
                .AsEnumerable()
                .Where(e => TryParseKaisaiDate(e.KaisaiYmd!, out var d) && d.Date == today)
                .Select(e => new { divisionCode = e.EventCd, divisionName = e.EventName })
                .Distinct()
                .OrderBy(x => x.divisionCode)
                .ToList();

            return Json(list);
        }

        /// <summary>
        /// 開始時刻一覧（区分で絞り込み）
        /// ※仕様変更により「ここでA03ログ」は出さない（KaisaiCdが確定しない可能性があるため）
        /// </summary>
        [HttpGet]
        public IActionResult GetStartTimes(string divisionCode)
        {
            var today = DateTime.Today;

            var times = GetSelectableEvents()
                .Where(e => e.EventCd == divisionCode)
                .AsEnumerable()
                .Where(e => TryParseKaisaiDate(e.KaisaiYmd!, out var d) && d.Date == today)
                .Select(e => e.StartTime)
                .Where(x => x != null && x != "")
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            return Json(times.Select(FormatHm));
        }

        /// <summary>
        /// 区分＋開始時刻でイベント確定（一意前提）
        /// A03ログ：EVENT_CD=確定した ev.KaisaiCd を入れる
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Decide(string? divisionCode, string? startTime, string? kaisaiCd)
        {
            var today = DateTime.Today;
            var candidates = GetSelectableEvents();
            if (HttpContext.Session.GetString(SessionKeyEventKbn) is "10" or "11")
            {
                if (string.IsNullOrWhiteSpace(kaisaiCd))
                    return NotFound("該当するイベントが存在しません。");

                candidates = candidates.Where(e => e.KaisaiCd == kaisaiCd);
            }
            else
            {
                var st = NormalizeHm(startTime);
                candidates = candidates.Where(e => e.EventCd == divisionCode && (e.StartTime ?? "") == st);
            }

            var ev = (await candidates.ToListAsync())
                .FirstOrDefault(e => TryParseKaisaiDate(e.KaisaiYmd!, out var d) && d.Date == today);

            if (ev == null)
                return NotFound("該当するイベントが存在しません。");

            await SetCurrentEventAsync(ev);

            // ★A03：EVENT_CD=KaisaiCd
            await WriteSelectLogAsync(ev.KaisaiCd);

            return Json(ToDetailVm(ev));
        }

        [HttpPost]
        public async Task<IActionResult> GoToBatch(string mode)
        {
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            if (string.IsNullOrEmpty(kaisaiCd) || !await GetSelectableEvents().AnyAsync(e => e.KaisaiCd == kaisaiCd))
            {
                TempData["Error"] = "イベントが確定していません。";
                return RedirectToAction("Index");
            }

            // ★追加：ボタン押下ログ（A02）
            await _logService.ActionLogSaveAsync(
                screenId: "G20",
                actionCd: "A02",
                eventCd: null,
                uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                uTimeStamp: DateTime.Now
            );

            return RedirectToAction("Batch", "Scan", new { kind = mode });
        }

        [HttpPost]
        public async Task<IActionResult> GoToTemp(string kind)
        {
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            if (string.IsNullOrEmpty(kaisaiCd) || !await GetSelectableEvents().AnyAsync(e => e.KaisaiCd == kaisaiCd))
            {
                TempData["Error"] = "イベントが確定していません。";
                return RedirectToAction("Index");
            }

            // ★追加：ボタン押下ログ（A02）
            await _logService.ActionLogSaveAsync(
                screenId: "G20",
                actionCd: "A02",
                eventCd: null,
                uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                uTimeStamp: DateTime.Now
            );

            return RedirectToAction("TempInput", "Scan", new { kind = kind });
        }

        [HttpPost]
        public async Task<IActionResult> GoToAttendeeSearch()
        {
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            await _logService.ActionLogSaveAsync(
                screenId: "G20",
                actionCd: "A02",
                eventCd: null,
                uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                uTimeStamp: DateTime.Now
            );

            return RedirectToAction("Index", "AttendeeSearch");
        }

        [HttpPost]
        public async Task<IActionResult> GoToHome()
        {
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            await _logService.ActionLogSaveAsync(
                screenId: "G20",
                actionCd: "A02",
                eventCd: null,
                uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                uTimeStamp: DateTime.Now
            );

            return RedirectToAction("Index", "Home");
        }

        private async Task SetCurrentEventAsync(Gt01KaisaiEvent ev)
        {
            // セッションには「開催コード（KaisaiCd）」を保持（※名前は CurrentKaisaiCd のまま）
            HttpContext.Session.SetString(SessionKeyCurrentKaisaiCd, ev.KaisaiCd ?? "");

            // 表示用イベント情報
            HttpContext.Session.SetString(SessionKeyEventDate,
                (TryParseKaisaiDate(ev.KaisaiYmd ?? "", out var d) ? d.ToString("yyyy/MM/dd") : ""));

            HttpContext.Session.SetString(SessionKeyKubun, $"{ev.EventCd} {ev.EventName}".Trim());
            HttpContext.Session.SetString(SessionKeyKyoten, $"{ev.BranchCd} {ev.BranchName}".Trim());
            HttpContext.Session.SetString(SessionKeyPlace, ev.Location ?? "");

            HttpContext.Session.SetString(SessionKeyStartTime, FormatHm(ev.StartTime));
            HttpContext.Session.SetString(SessionKeyEndTime, FormatHm(ev.EndTime));
            HttpContext.Session.SetString(SessionKeyUketsuke, FormatHm(ev.ReceptTime));

            // TT01_TARGET_EVENT 更新（支店＋開催コード）
            var te = await _db.TargetEvents
                .FirstOrDefaultAsync(x => x.BranchCd == ev.BranchCd && x.KaisaiCd == ev.KaisaiCd);

            if (te == null)
            {
                te = new TargetEvent
                {
                    BranchCd = ev.BranchCd ?? "",
                    KaisaiCd = ev.KaisaiCd ?? "",
                    SelectYmdTime = DateTime.Now.ToString("yyyyMMdd-HHmmss")
                };
                _db.TargetEvents.Add(te);
            }
            else
            {
                te.SelectYmdTime = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            }

            await _db.SaveChangesAsync();
        }

        private static object ToDetailVm(Gt01KaisaiEvent ev)
        {
            return new
            {
                // 画面表示用：eventCode=区分(EventCd)
                eventCode = ev.EventCd,
                eventName = ev.EventName ?? "",
                fiscalYear = ev.Nendo,
                branchCd = ev.BranchCd,
                branchName = ev.BranchName ?? "",
                kaisaiYmd = (TryParseKaisaiDate(ev.KaisaiYmd ?? "", out var d) ? d.ToString("yyyy/MM/dd") : ""),
                location = ev.Location ?? "",
                receptTime = FormatHm(ev.ReceptTime),
                startTime = FormatHm(ev.StartTime),
                endTime = FormatHm(ev.EndTime),
                trKbn = ev.TrKbn,
                qrKbn = ev.QrKbn
            };
        }

        private static bool TryParseKaisaiDate(string ymd, out DateTime date)
        {
            date = default;
            if (string.IsNullOrWhiteSpace(ymd)) return false;
            ymd = ymd.Trim();

            var formats = new[]
            {
                "yyyy/M/d", "yyyy/MM/dd", "yyyy/M/dd", "yyyy/MM/d",
                "yyyy-M-d", "yyyy-MM-dd", "yyyy-M-dd", "yyyy-MM-d"
            };

            if (DateTime.TryParseExact(ymd, formats, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date)) return true;

            return DateTime.TryParse(ymd, CultureInfo.GetCultureInfo("ja-JP"),
                DateTimeStyles.None, out date);
        }

        private static string FormatHm(string? hhmm)
        {
            if (string.IsNullOrWhiteSpace(hhmm)) return string.Empty;
            var s = hhmm.Trim();
            if (s.Length == 4)
                return $"{s.Substring(0, 2)}:{s.Substring(2, 2)}";
            return s;
        }

        private static string NormalizeHm(string? hm)
        {
            if (string.IsNullOrWhiteSpace(hm)) return string.Empty;
            var s = hm.Trim();
            if (s.Contains(":"))
            {
                var parts = s.Split(':');
                if (parts.Length == 2)
                    return parts[0].PadLeft(2, '0') + parts[1].PadLeft(2, '0');
            }
            return s.Length == 4 ? s : string.Empty;
        }

        // -------------------------
        // 臨時イベント作成 API
        // -------------------------
        public class TempEventRequest
        {
            public string? EventName { get; set; }
            public string? Location { get; set; }
            public string? StartTime { get; set; }      // "HH:mm" または "HHmm"
            public string? EndTime { get; set; }        // 同上
            public string? ReceptionTime { get; set; }  // 同上
            public string? EventDate { get; set; }      // 任意: "yyyy/MM/dd" など（未指定ならサーバ日付を使用）
        }

        [HttpPost]
        public async Task<IActionResult> CreateTempEvent([FromBody] TempEventRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.EventName) || string.IsNullOrWhiteSpace(req.Location)
                || string.IsNullOrWhiteSpace(req.StartTime) || string.IsNullOrWhiteSpace(req.EndTime) || string.IsNullOrWhiteSpace(req.ReceptionTime))
                return BadRequest(new { ok = false, message = "必須パラメータが不足しています。（イベント名・受講場所・開始時刻・終了時刻・受付開始時刻が必要です）" });

            var eventKbn = HttpContext.Session.GetString(SessionKeyEventKbn);
            if (eventKbn is not ("01" or "10" or "11"))
            {
                return BadRequest(new { ok = false, message = "イベント区分が未設定または不正です。起動URLから入り直してください。" });
            }

            // イベント日（画面右上の日付）を優先して取得。未指定ならサーバ日付を使用。
            DateTime eventDate;
            if (!string.IsNullOrWhiteSpace(req.EventDate))
            {
                if (!DateTime.TryParse(req.EventDate, CultureInfo.GetCultureInfo("ja-JP"), DateTimeStyles.None, out eventDate))
                {
                    // フォールバック: yyyy/MM/dd 形式を試す
                    if (!DateTime.TryParseExact(req.EventDate, "yyyy/MM/dd", null, DateTimeStyles.None, out eventDate))
                    {
                        eventDate = DateTime.Today;
                    }
                }
            }
            else
            {
                eventDate = DateTime.Today;
            }

            // 年度 (NENDO) の算出：4月始まりと仮定（4月以上なら当年、3月以下なら前年）
            int nendo = (eventDate.Month >= 4) ? eventDate.Year : (eventDate.Year - 1);

            var branchCd = HttpContext.Session.GetString("BRANCH_CD") ?? "";

            // KAISAI_CD 採番: "Z" + NENDO + 5桁連番、同支店＋同年度の既存から採番
            var prefix = "Z" + nendo.ToString();
            // 検索条件: 同支店かつ KAISAI_CD が prefix で始まるもの
            var sameSet = _db.KaisaiEvents
                .Where(e => e.BranchCd == branchCd && e.KaisaiCd != null && e.KaisaiCd.StartsWith(prefix))
                .AsEnumerable();

            int maxSeq = 0;
            foreach (var ev in sameSet)
            {
                var tail = ev.KaisaiCd.Substring(prefix.Length);
                if (int.TryParse(tail, out var val))
                {
                    if (val > maxSeq) maxSeq = val;
                }
            }
            var nextSeq = maxSeq + 1;
            var kaisaiCd = prefix + nextSeq.ToString("D5");

            // EVENT_CD 採番: 9001 から。同支店＋同年度の既存で数値 >=9000 の最大から+1
            var sameEventSet = _db.KaisaiEvents
                .Where(e => e.BranchCd == branchCd && e.Nendo == nendo && !string.IsNullOrEmpty(e.EventCd))
                .AsEnumerable();

            int maxEventCd = 0;
            foreach (var ev in sameEventSet)
            {
                if (int.TryParse(ev.EventCd, out var v) && v >= 9000)
                {
                    if (v > maxEventCd) maxEventCd = v;
                }
            }
            var nextEventCdInt = (maxEventCd >= 9000) ? (maxEventCd + 1) : 9001;
            var eventCd = nextEventCdInt.ToString();

            // 時刻正規化（HHmm）
            var recept = NormalizeHm(req.ReceptionTime);
            var start = NormalizeHm(req.StartTime);
            var end = NormalizeHm(req.EndTime);

            // サーバ側でも必須チェックと簡易整合性チェック
            if (string.IsNullOrWhiteSpace(recept) || string.IsNullOrWhiteSpace(start) || string.IsNullOrWhiteSpace(end))
            {
                return BadRequest(new { ok = false, message = "時刻の形式が不正です。HH:mm または HHmm 形式で入力してください。" });
            }
            if (int.TryParse(start, out var si) && int.TryParse(end, out var ei))
            {
                if (ei < si)
                    return BadRequest(new { ok = false, message = "終了時刻は開始時刻より後の時刻である必要があります。" });
            }
            if (int.TryParse(recept, out var ri) && int.TryParse(start, out var si2))
            {
                if (ri > si2)
                    return BadRequest(new { ok = false, message = "受付開始時刻は開始時刻より前の時刻である必要があります。" });
            }

            var evRow = new Gt01KaisaiEvent
            {
                KaisaiCd = kaisaiCd,
                EventKbn = eventKbn,
                PartnerCd = "101",
                EventCd = eventCd,
                EventName = req.EventName ?? "",
                Nendo = nendo,
                KaisaiYmd = eventDate.ToString("yyyy/MM/dd"),
                BranchCd = branchCd,
                BranchName = null,
                Location = req.Location,
                ReceptTime = string.IsNullOrWhiteSpace(recept) ? null : recept,
                StartTime = string.IsNullOrWhiteSpace(start) ? null : start,
                EndTime = string.IsNullOrWhiteSpace(end) ? null : end,
                TrKbn = "1",
                QrKbn = "1",
                GroupCd = null
            };

            try
            {
                _db.KaisaiEvents.Add(evRow);
                await _db.SaveChangesAsync();

                // 作成直後にセッション・TT01_TARGET_EVENT を更新するため SetCurrentEventAsync を呼ぶ
                await SetCurrentEventAsync(evRow);

                // 戻り値は画面で使いやすい形式（ToDetailVm と同じ構造）
                return Json(new { ok = true, data = ToDetailVm(evRow) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { ok = false, message = "DB書き込みエラーが発生しました。", detail = ex.Message });
            }
        }
    }
}