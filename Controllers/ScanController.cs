using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using QRAttendMvc.Models;
using QRAttendMvc.Services;
using System.Data.SqlTypes;
using System.Linq;
using System.Text.RegularExpressions;

namespace QRAttendMvc.Controllers
{
//変更 2026.02.19 Takada 画面入場ログ
    //public class ScanController : Controller
    //{
    public class ScanController(AppDbContext db, IActionLogService logService)
        //追加 2026.02.20 Takada　ビルドエラーが出た為
        : BaseController(logService)
    {
        private readonly AppDbContext _db = db;
        // EventSelectionで確定した開催コード（KAISAI_CD）
        private const string SessionKeyCurrentKaisaiCd = "CurrentKaisaiCd";
        private const string JsEmployeeQrPrefix = "3";
        private const string JsEmployeeEntryType = "3";
        private const string TempQrNotAllowedMessage = "認定職業訓練では仮QRを使用できません。";

        private bool IsTempQrDisallowed(string? prefix)
            => prefix == "2" && HttpContext.Session.GetString("EVENT_KBN") == "10";

        // 作業員ID（GM01_EMPLOYEE.EMPLOYEE_CD）は 10桁固定（数字のみ）
        private static bool IsEmployeeCode(string code)
            => Regex.IsMatch(code ?? "", @"^\d{10}$");

        private string ScreenIdForKind(string kind)
            => (kind ?? "").ToUpper() == "IN" ? "G30" : "G50";

        private string ScreenIdForTempKind(string kind)
            => (kind ?? "").ToUpper() == "IN" ? "G40" : "G60";

        private async Task WriteOperationLogAsync(string screenId, string actionCd, string? kaisaiCd, string? workerCd, Gm01Employee? emp, string? entryTime, string? exitTime, Gm06JsEmployee? jsEmployee = null)
        {
            try
            {
                var opCd = HttpContext.Session.GetString("EMPLOYEE_CD");
                var log = new Tx01Log
                {
                    ScreenId = screenId,
                    ActionCd = actionCd,
                    EventCd = kaisaiCd,
                    EmployeeCd = workerCd,
                    CooperateCd = emp?.CooperateCd,
                    FamilyName = emp?.FamilyName ?? jsEmployee?.FamilyName,
                    FirstName = emp?.FirstName ?? jsEmployee?.FirstName,
                    EntryTime = entryTime,
                    ExitTime = exitTime,
                    UTantoCd = opCd,
                    UTimeStamp = DateTime.Now
                };

                _db.OperationLogs.Add(log);
                await _db.SaveChangesAsync();
            }
            catch
            {
                // ログ記録失敗でも業務処理は止めない
            }
        }

        // 一括入退場登録画面（連続登録）
        [HttpGet]
        public async Task<IActionResult> Batch(string kind = "IN")
        {
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
            ViewBag.CurrentKaisaiCd = kaisaiCd;
            var kindUpper = (kind ?? "IN").ToUpper();
            ViewBag.Kind = kindUpper;

            // イベント情報表示用
            if (!string.IsNullOrEmpty(kaisaiCd))
            {
                var ev = await _db.KaisaiEvents.FirstOrDefaultAsync(x => x.KaisaiCd == kaisaiCd);
                ViewBag.Event = ev; // null の場合もあり得る
            }

            // ログイン表示用（支店-社員）
            ViewBag.LoginDisplay = $"{HttpContext.Session.GetString("BRANCH_CD")}-{HttpContext.Session.GetString("EMPLOYEE_CD")}";

            // 画面表示ログ（ACTION_CD：A01）
            try
            {
                await _logService.ActionLogSaveAsync(
                    screenId: ScreenIdForKind(kindUpper),
                    actionCd: "A01",
                    eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                    employeeCd: null,
                    cooperateCd: null,
                    familyName: null,
                    firstName: null,
                    birthYmd: null,
                    entryTime: null,
                    exitTime: null,
                    reasonCd: null,
                    sCooperateKana: null,
                    sCooperateName: null,
                    sEmployeeKana: null,
                    sEmployeeKanji: null,
                    sBirthYmd: null,
                    sEmployeeCd: null,
                    sSelect: null,
                    tResult: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: null
                );
            }
            catch
            {
                // ログ失敗は無視して画面を返す
            }

            return View();
        }

        // イベント選択画面に戻る（Batch画面から） — ログを残して遷移
        [HttpPost]
        public async Task<IActionResult> BackToEventSelection(string kind)
        {
            var kindUpper = (kind ?? "IN").ToUpper();
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            try
            {
                await _logService.ActionLogSaveAsync(
                    screenId: ScreenIdForKind(kindUpper),
                    actionCd: "A02",
                    eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                    employeeCd: null,
                    cooperateCd: null,
                    familyName: null,
                    firstName: null,
                    birthYmd: null,
                    entryTime: null,
                    exitTime: null,
                    reasonCd: null,
                    sCooperateKana: null,
                    sCooperateName: null,
                    sEmployeeKana: null,
                    sEmployeeKanji: null,
                    sBirthYmd: null,
                    sEmployeeCd: null,
                    sSelect: null,
                    tResult: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: null
                );
            }
            catch
            {
                // ログ失敗は無視
            }

            return RedirectToAction("Index", "EventSelection");
        }

        [HttpPost]
        public async Task<IActionResult> BackToEventSelectionTemp(string kind)
        {
            var kindUpper = (kind ?? "IN").ToUpper();
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            try
            {
                await _logService.ActionLogSaveAsync(
                    screenId: ScreenIdForTempKind(kindUpper),
                    actionCd: "A02",
                    eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                    employeeCd: null,
                    cooperateCd: null,
                    familyName: null,
                    firstName: null,
                    birthYmd: null,
                    entryTime: null,
                    exitTime: null,
                    reasonCd: null,
                    sCooperateKana: null,
                    sCooperateName: null,
                    sEmployeeKana: null,
                    sEmployeeKanji: null,
                    sBirthYmd: null,
                    sEmployeeCd: null,
                    sSelect: null,
                    tResult: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: null
                );
            }
            catch
            {
                // ログ失敗は無視
            }

            return RedirectToAction("Index", "EventSelection");
        }

        public class TempQrLogRequest
        {
            public string? Kind { get; set; }
            public string? WorkerCd { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> TempQrReadLog([FromBody] TempQrLogRequest req)
        {
            var kindUpper = (req?.Kind ?? "IN").ToUpper();
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            try
            {
                await _logService.ActionLogSaveAsync(
                    screenId: ScreenIdForTempKind(kindUpper),
                    actionCd: "A03",
                    eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                    employeeCd: string.IsNullOrWhiteSpace(req?.WorkerCd) ? null : req!.WorkerCd,
                    cooperateCd: null,
                    familyName: null,
                    firstName: null,
                    birthYmd: null,
                    entryTime: null,
                    exitTime: null,
                    reasonCd: null,
                    sCooperateKana: null,
                    sCooperateName: null,
                    sEmployeeKana: null,
                    sEmployeeKanji: null,
                    sBirthYmd: null,
                    sEmployeeCd: null,
                    sSelect: null,
                    tResult: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: null
                );
            }
            catch
            {
                // ログ失敗は無視
            }

            return Ok();
        }

        public class RecordRequest
        {
            public string? Code { get; set; }
            public string? Kind { get; set; }
            // 画面から渡される開催コード（セッションが送れない環境の保険）
            public string? KaisaiCd { get; set; }
            // Lookup 用のQR種別（1:通常、2:仮、3:従業員）
            public string? Prefix { get; set; }
        }

        private async Task<(bool ok, string result, string mark, string message, string? name, string? nameKana)>
            ProcessEntryExitAsync(string workerCd, string kind, string? overrideKaisaiCd, string? qrPrefix, Gm06JsEmployee? jsEmployee,
                Tt02EntryExit? tempQrRow)
        {
            var now = DateTime.Now;
            var hhmm = now.ToString("HHmm");

            // セッションの開催コードを優先。ただし画面から渡されたものがある場合はそれを使えるようにする。
            string? kaisaiCd = !string.IsNullOrWhiteSpace(overrideKaisaiCd)
                ? overrideKaisaiCd
                : HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            if (string.IsNullOrEmpty(kaisaiCd))
            {
                return (false, "NG", "×", "イベントが確定していません。", null, null);
            }

            // 操作者コードをセッションから取得
            var tantoCd = HttpContext.Session.GetString("EMPLOYEE_CD");

            var row = tempQrRow ?? await _db.EntryExitLogs
                .FirstOrDefaultAsync(x => x.KaisaiCd == kaisaiCd && x.EmployeeCd == workerCd);

            var isEducationTempQr = qrPrefix == "2" && HttpContext.Session.GetString("EVENT_KBN") == "11";
            var linkedCd = isEducationTempQr ? row?.TempEmployeeCd?.Trim() : null;
            var isLinkedJsEmployee = row?.Type == JsEmployeeEntryType && !string.IsNullOrEmpty(linkedCd);
            var isJsEmployee = jsEmployee != null || isLinkedJsEmployee;
            if (row != null && (row.Type == JsEmployeeEntryType) != isJsEmployee)
            {
                return (false, "NG", "×", "同じコードの入退場記録が別の区分で登録されています。", null, null);
            }

            if (isEducationTempQr && kind == "IN" && string.IsNullOrEmpty(linkedCd))
                return (false, "NG", "×", "仮QRを臨時画面で正規IDに紐づけてください。", null, null);

            // 作業員マスタ（仮QR の場合はマスタなしでも処理を許可する）
            var masterWorkerCd = string.IsNullOrEmpty(linkedCd) ? workerCd : linkedCd;
            var emp = !isJsEmployee ? await _db.Employees.FirstOrDefaultAsync(x => x.EmployeeCd == masterWorkerCd) : null;
            var familyName = emp?.FamilyName ?? jsEmployee?.FamilyName ?? (isLinkedJsEmployee ? row?.FamilyName : null);
            var firstName = emp?.FirstName ?? jsEmployee?.FirstName ?? (isLinkedJsEmployee ? row?.FirstName : null);
            var familyNameKana = emp?.FamilyNameKana ?? jsEmployee?.FamilyNameKana;
            var firstNameKana = emp?.FirstNameKana ?? jsEmployee?.FirstNameKana;

            string ResolveDisplayName(Tt02EntryExit? entryRow)
            {
                if (emp != null) return emp.DisplayName;
                var name = string.Join(" ", new[] { familyName ?? entryRow?.FamilyName, firstName ?? entryRow?.FirstName }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                return string.IsNullOrWhiteSpace(name) ? "-" : name;
            }

            string ResolveDisplayNameKana(Tt02EntryExit? entryRow)
            {
                if (emp != null || jsEmployee != null)
                {
                    var kana = string.Join(" ", new[] { familyNameKana, firstNameKana }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                    return string.IsNullOrWhiteSpace(kana) ? "" : kana;
                }

                var rowKana = string.Join(" ", new[] { entryRow?.FamilyNameKana, entryRow?.FirstNameKana }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                return string.IsNullOrWhiteSpace(rowKana) ? "" : rowKana;
            }

            // 協力会社マスタ（会社名などを補完） — emp が存在する場合のみ取得
            Gm02Cooperate? coop = null;
            if (emp != null && !string.IsNullOrWhiteSpace(emp.CooperateCd))
            {
                coop = await _db.Cooperates.FirstOrDefaultAsync(c => c.CooperateCd == emp.CooperateCd);
            }

            // QR種別から Type を決定（1:通常QR, 3:従業員QR, 5:仮QR, 9:その他）
            string newType;
            if (qrPrefix == "1")
                newType = "1";
            else if (qrPrefix == JsEmployeeQrPrefix)
                newType = JsEmployeeEntryType;
            else if (qrPrefix == "2")
                newType = "5";
            else if (!string.IsNullOrWhiteSpace(workerCd) && workerCd.StartsWith("T"))
                newType = "9";
            else
                newType = "9";

            // 退場で入場なしは受け付けない（既存の仕様）
            if (kind == "OUT" && (row == null || string.IsNullOrWhiteSpace(row.EntryTime)))
            {
                await _logService.ActionLogSaveAsync(
                    screenId: ScreenIdForKind(kind),
                    actionCd: "A04",
                    eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                    employeeCd: workerCd,
                    cooperateCd: emp?.CooperateCd,
                    familyName: familyName,
                    firstName: firstName,
                    birthYmd: emp?.BirthYmd,
                    entryTime: null,
                    exitTime: null,
                    reasonCd: null,
                    sCooperateKana: null,
                    sCooperateName: null,
                    sEmployeeKana: null,
                    sEmployeeKanji: null,
                    sBirthYmd: null,
                    sEmployeeCd: null,
                    sSelect: null,
                    tResult: "T04",
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: null
                );
                var display = ResolveDisplayName(row);
                return (false, "WARN", "△", "入場記録がないため退場登録できません。", display, ResolveDisplayNameKana(row));
            }

            // 新規レコード作成時は可能な限りマスタ情報で埋める（IN の場合のみ）
            if (row == null)
            {
                row = new Tt02EntryExit{
                    KaisaiCd = kaisaiCd,
                    EmployeeCd = workerCd,
                    CooperateCd = emp?.CooperateCd,
                    CompanyName = coop?.CompanyName ?? null,
                    FamilyName = familyName,
                    FirstName = firstName,
                    FamilyNameKana = familyNameKana,
                    FirstNameKana = firstNameKana,
                    BirthYmd = emp?.BirthYmd ?? null,
                    // 必要に応じて Type を設定してください（現状は null）
                    Type = newType,
                    // 一括画面ではNULL
                    ActionCd = "OK",
                    // TENSO 関連は現時点では未転送としておく
                    TensoFlg = null,
                    TensoYmdTime = null,
                    UTantoCd = tantoCd,
                    UTimeStamp = now
                };
                _db.EntryExitLogs.Add(row);
            }
            else
            {
                // 既存レコードについて不足カラムを補完（マスタにある場合のみ上書きしない方針）
                if (emp != null)
                {
                    if (string.IsNullOrWhiteSpace(row.CooperateCd) && !string.IsNullOrWhiteSpace(emp.CooperateCd))
                        row.CooperateCd = emp.CooperateCd;
                    if (string.IsNullOrWhiteSpace(row.CompanyName) && !string.IsNullOrWhiteSpace(coop?.CompanyName))
                        row.CompanyName = coop!.CompanyName;
                    if (string.IsNullOrWhiteSpace(row.FamilyName) && !string.IsNullOrWhiteSpace(emp.FamilyName))
                        row.FamilyName = emp.FamilyName;
                    if (string.IsNullOrWhiteSpace(row.FirstName) && !string.IsNullOrWhiteSpace(emp.FirstName))
                        row.FirstName = emp.FirstName;
                    if (string.IsNullOrWhiteSpace(row.FamilyNameKana) && !string.IsNullOrWhiteSpace(emp.FamilyNameKana))
                        row.FamilyNameKana = emp.FamilyNameKana;
                    if (string.IsNullOrWhiteSpace(row.FirstNameKana) && !string.IsNullOrWhiteSpace(emp.FirstNameKana))
                        row.FirstNameKana = emp.FirstNameKana;
                    if (string.IsNullOrWhiteSpace(row.BirthYmd) && !string.IsNullOrWhiteSpace(emp.BirthYmd))
                        row.BirthYmd = emp.BirthYmd;
                }

                // Type が未設定なら補完（既存方針に合わせ上書きは行わない）
                if (string.IsNullOrWhiteSpace(row.Type) && !string.IsNullOrWhiteSpace(newType))
                    row.Type = newType;
                
                if (string.IsNullOrWhiteSpace(row.ActionCd))
                    row.ActionCd = "OK";

                // 更新時は常にU_TANTO_CDとU_TIME_STAMPを更新
                row.UTantoCd = tantoCd;
                row.UTimeStamp = now;
            }

            var isDuplicateEntry = false;
            if (kind == "IN")
            {
                // 入場は何度でも OK（既存の EntryTime を保持する方針）
                if (string.IsNullOrEmpty(row.EntryTime))
                {
                    row.EntryTime = hhmm;
                    // 明示的に変更フラグを立てる（安全策）
                    _db.Entry(row).Property(r => r.EntryTime).IsModified = true;
                } else {
                    isDuplicateEntry = true;
                }
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(row.EntryTime) && string.Compare(hhmm, row.EntryTime, StringComparison.Ordinal) < 0)
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForKind(kind),
                        actionCd: "A04",
                        eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                        employeeCd: workerCd,
                        cooperateCd: emp?.CooperateCd,
                        familyName: familyName,
                        firstName: firstName,
                        birthYmd: emp?.BirthYmd,
                        entryTime: null,
                        exitTime: null,
                        reasonCd: null,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: "T03",
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                    var display = ResolveDisplayName(row);
                    return (false, "NG", "×", $"退場時刻が入場時刻より前です（入場:{ToHHmm(row.EntryTime)}）", display, ResolveDisplayNameKana(row));
                }

                // 退場時は時間を毎回更新
                row.ExitTime = hhmm;
                // 明示的に変更フラグを立てる（更新が反映されない問題を回避）
                _db.Entry(row).Property(r => r.ExitTime).IsModified = true;
            }

            // DB書き込み（例外を捕まえてエラーメッセージを返す）
            try
            {
                await _db.SaveChangesAsync();

                // 操作ログを保存（失敗しても業務処理は止めない）
                try
                {
                    await WriteOperationLogAsync(ScreenIdForKind(kind), kind == "IN" ? "IN" : "OUT", kaisaiCd, workerCd, emp, row.EntryTime, row.ExitTime, jsEmployee);
                }
                catch
                {
                    // ログ失敗は無視
                }

                // 要求どおりのアクションログ（成功：ACTION_CD=T01）
                try
                {
                    if (kind == "IN")
                    {
                        await _logService.ActionLogSaveAsync(
                            screenId: ScreenIdForKind(kind),
                            actionCd: "A04",
                            eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                            employeeCd: workerCd,
                            cooperateCd: emp?.CooperateCd,
                            familyName: familyName,
                            firstName: firstName,
                            birthYmd: emp?.BirthYmd,
                            entryTime: row.EntryTime,
                            exitTime: null,
                            reasonCd: null,
                            sCooperateKana: null,
                            sCooperateName: null,
                            sEmployeeKana: null,
                            sEmployeeKanji: null,
                            sBirthYmd: null,
                            sEmployeeCd: null,
                            sSelect: null,
                            tResult: "T01",
                            uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                            uTimeStamp: null
                        );
                    }
                    else
                    {
                        await _logService.ActionLogSaveAsync(
                            screenId: ScreenIdForKind(kind),
                            actionCd: "A04",
                            eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                            employeeCd: workerCd,
                            cooperateCd: emp?.CooperateCd,
                            familyName: familyName,
                            firstName: firstName,
                            birthYmd: emp?.BirthYmd,
                            entryTime: null,
                            exitTime: row.ExitTime,
                            reasonCd: null,
                            sCooperateKana: null,
                            sCooperateName: null,
                            sEmployeeKana: null,
                            sEmployeeKanji: null,
                            sBirthYmd: null,
                            sEmployeeCd: null,
                            sSelect: null,
                            tResult: "T01",
                            uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                            uTimeStamp: null
                        );
                    }
                }
                catch
                {
                    // ログ失敗は無視
                }
            }
            //修正 2026.02.20 Takada ；catch (Exception ex)からワーニング除外
            catch (Exception)
            {
                // 追跡ログとして簡潔に返す（詳細はサーバ側ログ参照）
                var display = ResolveDisplayName(row);
                return (false, "NG", "×", "DB書き込みエラーが発生しました。係員に問い合わせてください。", display, ResolveDisplayNameKana(row));
            }
            if (isDuplicateEntry) {
                return (true, "OK", "〇",
                    kind == "IN" ? $"既に入場済みです。({ToHHmm(row.EntryTime)})" : "退場記録OK",
                    ResolveDisplayName(row),
                    ResolveDisplayNameKana(row));
            }
            return (true, "OK", "〇",
                kind == "IN" ? "入場記録OK" : "退場記録OK",
                ResolveDisplayName(row),
                ResolveDisplayNameKana(row));
        }

        // QR または手入力で入退場記録（連続登録） 
        [HttpPost]
        public async Task<IActionResult> Record([FromBody] RecordRequest req)
        {
            var now = DateTime.Now;
            var hhmm = now.ToString("HHmm");

            if (req == null || string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Kind))
            {
                return Json(new { ok = false, message = "パラメータ不正", time = hhmm });
            }

            var kind = (req.Kind ?? "IN").ToUpper().Trim();

            // 受信した Code を柔軟に処理:
            // - カンマ区切りの先頭で通常・仮・従業員QRを判定
            var raw = req.Code.Trim();
            string? overrideKaisaiFromQr = null;
            string workerCd;
            string? qrPrefix = null;

            if (raw.Contains(","))
            {
                var parts = raw.Split(',').Select(p => p.Trim()).ToArray();
                if (parts.Length >= 2 && (parts[0] is "1" or "2" or JsEmployeeQrPrefix))
                {
                    qrPrefix = parts[0];
                    workerCd = parts[1];
                    if (parts[0] == "2" && parts.Length >= 3)
                    {
                        overrideKaisaiFromQr = parts[2];
                    }
                }
                else
                {
                    try
                    {
                        await _logService.ActionLogSaveAsync(
                            screenId: ScreenIdForKind(kind),
                            actionCd: "A04",
                            eventCd: HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd),
                            employeeCd: null,
                            cooperateCd: null,
                            familyName: null,
                            firstName: null,
                            birthYmd: null,
                            entryTime: null,
                            exitTime: null,
                            reasonCd: null,
                            sCooperateKana: null,
                            sCooperateName: null,
                            sEmployeeKana: null,
                            sEmployeeKanji: null,
                            sBirthYmd: null,
                            sEmployeeCd: null,
                            sSelect: null,
                            tResult: "T03",
                            uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                            uTimeStamp: null
                        );
                    }
                    catch
                    {
                        // ログ失敗は無視
                    }

                    return Json(new
                    {
                        ok = false,
                        result = "NG",
                        mark = "×",
                        message = "QRコードが読めません。係員に相談して下さい。（QR形式不正）",
                        code = raw,
                        time = hhmm
                    });
                }
            }
            else
            {
                // カンマ無し: 作業員ID形式不正 — ログ ACTION_CD=T03
                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForKind(kind),
                        actionCd: "A04",
                        eventCd: HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd),
                        employeeCd: null,
                        cooperateCd: null,
                        familyName: null,
                        firstName: null,
                        birthYmd: null,
                        entryTime: null,
                        exitTime: null,
                        reasonCd: null,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: "T03",
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                }
                catch
                {
                    // ログ失敗は無視
                }

                return Json(new
                {
                    ok = false,
                    result = "NG",
                    mark = "×",
                    message = "QRコードが読めません。係員に相談して下さい。（QR形式不正）",
                    code = raw,
                    time = hhmm
                });
            }

            var isJsEmployee = qrPrefix == JsEmployeeQrPrefix;
            var participantType = isJsEmployee ? "従業員" : "作業員";
            Gm06JsEmployee? jsEmployee = null;
            if (isJsEmployee)
            {
                var sessionKaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
                var eventKbn = HttpContext.Session.GetString("EVENT_KBN");
                string? error = null;
                var resultCode = "T03";

                if (eventKbn is not ("10" or "11"))
                    error = "選択されたイベントでは従業員は受付できません。";
                else if (!Regex.IsMatch(workerCd, @"\A[A-Za-z0-9]{5}\z"))
                    error = "社員番号は5桁の英数字で指定してください。";
                else if (string.IsNullOrWhiteSpace(sessionKaisaiCd) ||
                         (!string.IsNullOrWhiteSpace(req.KaisaiCd) && req.KaisaiCd != sessionKaisaiCd))
                    error = "開催イベントが確定していません。イベントを選択し直してください。";
                else
                {
                    var selectedEvent = await _db.KaisaiEvents.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.KaisaiCd == sessionKaisaiCd);
                    var selectedEventKbn = selectedEvent?.EventKbn?.Trim();

                    if (selectedEvent == null)
                        error = "開催イベントが確定していません。イベントを選択し直してください。";
                    else if (selectedEventKbn == "01")
                        error = "選択されたイベントでは従業員は受付できません。";
                    else if (selectedEventKbn != eventKbn)
                        error = "選択されたイベントの区分が起動時の訓練区分と一致しません。";
                    else
                    {
                        jsEmployee = await _db.JsEmployees.AsNoTracking().FirstOrDefaultAsync(x => x.SyainNo == workerCd);
                        if (jsEmployee == null)
                        {
                            error = "社員マスタに登録がありません。";
                            resultCode = "T02";
                        }
                    }
                }

                if (error != null)
                {
                    try
                    {
                        await _logService.ActionLogSaveAsync(
                            screenId: ScreenIdForKind(kind),
                            actionCd: "A04",
                            eventCd: sessionKaisaiCd,
                            employeeCd: Regex.IsMatch(workerCd, @"\A[A-Za-z0-9]{5}\z") ? workerCd : null,
                            tResult: resultCode,
                            uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"));
                    }
                    catch
                    {
                        // ログ失敗は無視
                    }

                    var missingMaster = resultCode == "T02";
                    return Json(new
                    {
                        ok = false,
                        result = missingMaster ? "WARN" : "NG",
                        mark = missingMaster ? "△" : "×",
                        message = error,
                        participantType,
                        code = workerCd,
                        time = hhmm
                    });
                }

                workerCd = jsEmployee!.SyainNo;
            }

            // 作業員ID形式チェック（仮QR・従業員QRは除外）
            if (qrPrefix == "1" && !IsEmployeeCode(workerCd))
            {
                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForKind(kind),
                        actionCd: "A04",
                        eventCd: HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd),
                        employeeCd: null,
                        cooperateCd: null,
                        familyName: null,
                        firstName: null,
                        birthYmd: null,
                        entryTime: null,
                        exitTime: null,
                        reasonCd: null,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: "T03",
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                }
                catch
                {
                    // ログ失敗は無視
                }

                return Json(new
                {
                    ok = false,
                    result = "NG",
                    mark = "×",
                    message = "作業員ID形式が不正です",
                    code = workerCd,
                    time = hhmm
                });
            }

            if (IsTempQrDisallowed(qrPrefix))
            {
                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForKind(kind),
                        actionCd: "A04",
                        eventCd: HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd),
                        tResult: "T03",
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"));
                }
                catch
                {
                    // ログ失敗は無視
                }

                return Json(new
                {
                    ok = false,
                    result = "NG",
                    mark = "×",
                    message = TempQrNotAllowedMessage,
                    participantType,
                    code = workerCd,
                    time = hhmm
                });
            }

            var isEducationTempQr = qrPrefix == "2" && HttpContext.Session.GetString("EVENT_KBN") == "11";

            // 追加: 仮QR (prefix == "2") の場合、QR内イベントがセッションのイベントと一致することを必須にする
            // ただし画面が臨時イベント（KAISAI_CD が 'Z' で始まる）であれば照合をスキップする
            if (qrPrefix == "2")
            {
                var sessionKaisai = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

                var isSessionTemp = !string.IsNullOrWhiteSpace(sessionKaisai) && sessionKaisai.StartsWith("Z");

                if (!isSessionTemp || isEducationTempQr)
                {
                    if (string.IsNullOrWhiteSpace(overrideKaisaiFromQr) || string.IsNullOrWhiteSpace(sessionKaisai)
                        || (!isSessionTemp && !string.Equals(overrideKaisaiFromQr, sessionKaisai))
                        || (isEducationTempQr && (string.IsNullOrWhiteSpace(workerCd)
                            || (!string.IsNullOrWhiteSpace(req.KaisaiCd) && req.KaisaiCd != sessionKaisai))))
                    {
                        try
                        {
                            await _logService.ActionLogSaveAsync(
                                screenId: ScreenIdForKind(kind),
                                actionCd: "A04",
                                eventCd: sessionKaisai,
                                employeeCd: null,
                                cooperateCd: null,
                                familyName: null,
                                firstName: null,
                                birthYmd: null,
                                entryTime: null,
                                exitTime: null,
                                reasonCd: null,
                                sCooperateKana: null,
                                sCooperateName: null,
                                sEmployeeKana: null,
                                sEmployeeKanji: null,
                                sBirthYmd: null,
                                sEmployeeCd: null,
                                sSelect: null,
                                tResult: "T03",
                                uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                                uTimeStamp: null
                            );
                        }
                        catch
                        {
                            // ignore
                        }

                        return Json(new
                        {
                            ok = false,
                            result = "NG",
                            mark = "×",
                            message = "仮QRのイベントが現在のイベントと一致しません。",
                            code = workerCd,
                            time = hhmm
                        });
                    }
                }
            }

            // 教育訓練では、作業員または従業員に紐づけ済みの仮QRを通常入場でも使用できる。
            Tt02EntryExit? tempQrRow = null;
            if (isEducationTempQr)
            {
                var sessionKaisai = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
                tempQrRow = await _db.EntryExitLogs.FirstOrDefaultAsync(x => x.KaisaiCd == sessionKaisai && x.EmployeeCd == workerCd);
            }
            var hasTempQrLink = !string.IsNullOrWhiteSpace(tempQrRow?.TempEmployeeCd);
            if (hasTempQrLink && tempQrRow?.Type == JsEmployeeEntryType)
                participantType = "従業員";

            // 紐づけがない場合は従来どおり通常入場で仮QRを登録しない。
            if (qrPrefix == "2" && kind == "IN" && !hasTempQrLink)
            {
                var sessionKaisai = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
                var existing = await _db.EntryExitLogs.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.KaisaiCd == sessionKaisai && (x.EmployeeCd == workerCd || x.TempEmployeeCd == workerCd));

                if (existing != null && (!string.IsNullOrWhiteSpace(existing.EntryTime) || !string.IsNullOrWhiteSpace(existing.ExitTime)))
                {
                    var empForDisplay = await _db.Employees.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.EmployeeCd == workerCd);

                    string displayName = empForDisplay != null
                        ? empForDisplay.DisplayName
                        : string.Join(" ", new[] { existing.FamilyName, existing.FirstName }
                            .Where(s => !string.IsNullOrWhiteSpace(s)));

                    string displayKana = empForDisplay != null
                        ? string.Join(" ", new[] { empForDisplay.FamilyNameKana, empForDisplay.FirstNameKana }
                            .Where(s => !string.IsNullOrWhiteSpace(s)))
                        : string.Join(" ", new[] { existing.FamilyNameKana, existing.FirstNameKana }
                            .Where(s => !string.IsNullOrWhiteSpace(s)));

                    var message = string.IsNullOrWhiteSpace(existing.EntryTime)
                        ? "既に入退場記録があります。"
                        : $"既に入場済みです。({ToHHmm(existing.EntryTime)})";

                    return Json(new
                    {
                        ok = true,
                        result = "OK",
                        mark = "〇",
                        message = message,
                        code = workerCd,
                        name = string.IsNullOrWhiteSpace(displayName) ? null : displayName,
                        nameKana = string.IsNullOrWhiteSpace(displayKana) ? null : displayKana,
                        time = hhmm
                    });
                }

                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForKind(kind),
                        actionCd: "A04",
                        eventCd: HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd),
                        employeeCd: null,
                        cooperateCd: null,
                        familyName: null,
                        firstName: null,
                        birthYmd: null,
                        entryTime: null,
                        exitTime: null,
                        reasonCd: null,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: "T03",
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                }
                catch
                {
                    // ignore
                }

                return Json(new
                {
                    ok = false,
                    result = "NG",
                    mark = "×",
                    message = "仮QRは入場登録では使用できません。",
                    code = workerCd,
                    time = hhmm
                });
            }

            // 通常QRで作業員マスタ未登録の場合は警告
            if (qrPrefix == "1")
            {
                var empCheck = await _db.Employees.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.EmployeeCd == workerCd);
                if (empCheck == null)
                {
                    try
                    {
                        await _logService.ActionLogSaveAsync(
                            screenId: ScreenIdForKind(kind),
                            actionCd: "A04",
                            eventCd: HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd),
                            employeeCd: workerCd,
                            cooperateCd: null,
                            familyName: null,
                            firstName: null,
                            birthYmd: null,
                            entryTime: null,
                            exitTime: null,
                            reasonCd: null,
                            sCooperateKana: null,
                            sCooperateName: null,
                            sEmployeeKana: null,
                            sEmployeeKanji: null,
                            sBirthYmd: null,
                            sEmployeeCd: null,
                            sSelect: null,
                            tResult: "T02",
                            uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                            uTimeStamp: null
                        );
                    }
                    catch
                    {
                        // ignore
                    }

                    return Json(new
                    {
                        ok = false,
                        result = "WARN",
                        mark = "△",
                        message = "作業員マスタに登録がありません",
                        code = workerCd,
                        time = hhmm
                    });
                }
            }

            // 画面から渡された KaisaiCd（あれば）を優先する
            var effectiveKaisai = !isJsEmployee && !isEducationTempQr && !string.IsNullOrWhiteSpace(req.KaisaiCd) ? req.KaisaiCd : null;

            // 画面から渡された KaisaiCd（あれば）と QR種別（qrPrefix）を処理へ渡す
            var result = await ProcessEntryExitAsync(workerCd, kind, effectiveKaisai, qrPrefix, jsEmployee, tempQrRow);

            return Json(new
            {
                ok = result.ok,
                result = result.result,
                mark = result.mark,
                message = result.message,
                participantType,
                code = workerCd,
                name = result.name,
                nameKana = result.nameKana,
                time = hhmm
            });
        }

        private static string? partsOrFallback(string? workerCd)
        {
            // helper for previous return where original variable 'parts' is out of scope
            return workerCd;
        }

        private async Task<(Gm06JsEmployee? Employee, string? Error)> FindTempJsEmployeeAsync(string employeeCd, string? kaisaiCd)
        {
            var eventKbn = HttpContext.Session.GetString("EVENT_KBN");
            if (eventKbn is not ("10" or "11"))
                return (null, "選択されたイベントでは従業員は受付できません。");

            if (!Regex.IsMatch(employeeCd, @"\A[A-Za-z0-9]{5}\z"))
                return (null, "社員コードは5桁の英数字で指定してください。");

            if (string.IsNullOrWhiteSpace(kaisaiCd) ||
                !await _db.KaisaiEvents.AnyAsync(x => x.KaisaiCd == kaisaiCd && x.EventKbn == eventKbn))
                return (null, "開催イベントを選択し直してください。");

            var employee = await _db.JsEmployees.AsNoTracking().FirstOrDefaultAsync(x => x.SyainNo == employeeCd);
            if (employee == null)
                return (null, "社員マスタに登録がありません。");

            if ((string.IsNullOrWhiteSpace(employee.FamilyName) && string.IsNullOrWhiteSpace(employee.FirstName)) ||
                (string.IsNullOrWhiteSpace(employee.FamilyNameKana) && string.IsNullOrWhiteSpace(employee.FirstNameKana)))
                return (null, "社員マスタの氏名または氏名カナが未登録です。");

            return (employee, null);
        }

        private async Task<IActionResult> LookupJsEmployeeAsync(string employeeCd, Tt02EntryExit? linkedEntry = null)
        {
            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
            var (employee, error) = await FindTempJsEmployeeAsync(employeeCd, kaisaiCd);
            if (employee == null)
                return Json(new { ok = false, message = error });

            var entry = linkedEntry ?? await _db.EntryExitLogs.AsNoTracking().FirstOrDefaultAsync(x =>
                x.KaisaiCd == kaisaiCd && x.EmployeeCd == employee.SyainNo && x.Type == JsEmployeeEntryType &&
                (x.TempEmployeeCd == null || x.TempEmployeeCd == ""));

            return Json(new
            {
                ok = true,
                code = employee.SyainNo,
                tempId = linkedEntry?.EmployeeCd.Trim(),
                departmentCode = employee.BusyoCd?.Trim(),
                departmentName = employee.BusyoName,
                workerFamilyName = employee.FamilyName,
                workerFirstName = employee.FirstName,
                workerFamilyKana = employee.FamilyNameKana,
                workerFirstKana = employee.FirstNameKana,
                entryTime = entry?.EntryTime,
                exitTime = entry?.ExitTime,
                reason = entry?.ActionCd
            });
        }

        /// <summary>
        /// QRで読み取ったコードから名簿／マスタ情報を取得して返す（TempInput 用）
        /// 必要項目が欠けている場合はエラーで返します。
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Lookup([FromBody] RecordRequest req)
        {
            if (IsTempQrDisallowed(req?.Prefix))
                return Json(new { ok = false, message = TempQrNotAllowedMessage });

            if (req == null || string.IsNullOrWhiteSpace(req.Code))
                return Json(new { ok = false, message = "パラメータ不正" });

            var workerCd = req.Code.Trim();

            if (req.Prefix == JsEmployeeQrPrefix)
                return await LookupJsEmployeeAsync(workerCd);

            // 仮QR(prefix == "2")の場合は作業員コード形式チェックをスキップ
            if (req.Prefix != "2" && !IsEmployeeCode(workerCd))
            {
                return Json(new { ok = false, message = "作業員ID形式が不正です" });
            }

            var kaisaiCd = HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);
            if (string.IsNullOrEmpty(kaisaiCd))
            {
                return Json(new { ok = false, message = "イベントが確定していません" });
            }

            // 作業員マスタ（あれば取得）
            var emp = await _db.Employees.FirstOrDefaultAsync(x => x.EmployeeCd == workerCd);

            // 協力会社マスタ（会社名・会社名カナを取得）
            Gm02Cooperate? coop = null;
            if (emp != null && !string.IsNullOrWhiteSpace(emp.CooperateCd))
            {
                coop = await _db.Cooperates.FirstOrDefaultAsync(c => c.CooperateCd == emp.CooperateCd);
            }

            // 当該開催の名簿情報（入退場時刻を取得するため）
            var entry = await _db.EntryExitLogs
                .FirstOrDefaultAsync(e => e.EmployeeCd == workerCd && e.KaisaiCd == kaisaiCd);

            if (req.Prefix == "2" && entry?.Type == JsEmployeeEntryType)
            {
                if (string.IsNullOrWhiteSpace(entry.TempEmployeeCd))
                    return Json(new { ok = false, message = "同じコードが社員の入退場記録に使われています。" });

                return await LookupJsEmployeeAsync(entry.TempEmployeeCd.Trim(), entry);
            }

            // 表示用に、TT02 に TempEmployeeCd があればそれを優先して画面の作業員ID欄に表示できるようにする
            var entryTempEmployeeCd = entry?.TempEmployeeCd;

            // 除外日をフォーマット（YYYYMMDD -> YYYY/MM/DD）- GM01_EMPLOYEEから取得
            string FormatExcludeDate(string? excludeDate)
            {
                if (string.IsNullOrWhiteSpace(excludeDate))
                    return "";
                
                var trimmed = excludeDate.Trim();
                
                // YYYYMMDDフォーマット（8桁）の場合は変換
                if (trimmed.Length == 8 && DateTime.TryParseExact(trimmed, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var dt))
                {
                    return dt.ToString("yyyy/MM/dd");
                }
                
                // 変換できない場合はそのまま返す
                return trimmed;
            }

            // 仮QR の場合は作業員マスタが無くても許容する
            if (emp == null)
            {
                if (req.Prefix == "2")
                {
                    // 既に ENTRY_EXIT に存在すればそれを返す
                    if (entry != null)
                    {
                        Gm02Cooperate? entryCoop = null;
                        if (!string.IsNullOrWhiteSpace(entry.CooperateCd))
                        {
                            entryCoop = await _db.Cooperates.AsNoTracking()
                                .FirstOrDefaultAsync(c => c.CooperateCd == entry.CooperateCd);
                        }

                    return Json(new
                    {
                        ok = true,
                        // code: 表示用の作業員ID（通常はリクエストの workerCd、ただし既存レコードに TempEmployeeCd があればそれを別フィールドで返す）
                        code = workerCd,
                        tempEmployeeCd = entryTempEmployeeCd ?? "",
                        cooperateCd = entry.CooperateCd ?? "",
                        companyKana = entryCoop?.CompanyNameKana ?? "",
                        companyName = entryCoop?.CompanyName ?? (entry.CompanyName ?? ""),
                        workerFamilyKana = entry.FamilyNameKana ?? "",
                        workerFirstKana = entry.FirstNameKana ?? "",
                        workerFamilyName = entry.FamilyName ?? "",
                        workerFirstName = entry.FirstName ?? "",
                        workerKana = $"{entry.FamilyNameKana ?? ""} {entry.FirstNameKana ?? ""}",
                        workerName = (entry.FamilyName ?? "") + (entry.FirstName != null ? (" " + entry.FirstName) : ""),
                        birthYmd = entry.BirthYmd ?? "",
                        excludeDate = "",
                        entryTime = entry.EntryTime ?? "",
                        exitTime = entry.ExitTime ?? "",
                        reason = entry.ActionCd ?? ""
                    });
                    }

                    // それ以外は作業員IDだけ表示できるように最小限の情報を返す
                    return Json(new
                    {
                        ok = true,
                        code = workerCd,
                        cooperateCd = "",
                        companyKana = "",
                        companyName = "",
                        workerFamilyKana = "",
                        workerFirstKana = "",
                        workerFamilyName = "",
                        workerFirstName = "",
                        workerKana = "仮QRコード",
                        workerName = "仮QRコード",
                        birthYmd = "",
                        excludeDate = "",
                        entryTime = "",
                        exitTime = "",
                        reason = ""
                    });
                }

                return Json(new { ok = false, message = "作業員マスタに登録がありません" });
            }

            // 必須項目チェック（マスタベースでチェック）
            if (string.IsNullOrWhiteSpace(emp.CooperateCd)
                || string.IsNullOrWhiteSpace(coop?.CompanyName)
                || (string.IsNullOrWhiteSpace(emp.FamilyName) && string.IsNullOrWhiteSpace(emp.FirstName))
                || string.IsNullOrWhiteSpace(emp.FamilyNameKana)
                || string.IsNullOrWhiteSpace(emp.FirstNameKana))
            {
                return Json(new { ok = false, message = "マスタに必要な項目が不足しています" });
            }

            // 返却：GM01_EMPLOYEE及びGM02_COOPERATEから取得
            // 入退場時刻のみTT02_ENTRY_EXITから取得
            return Json(new
            {
                ok = true,
                code = workerCd,
                // 既存エントリに TempEmployeeCd があれば画面で作業員ID欄に表示できるように返す
                tempEmployeeCd = entryTempEmployeeCd ?? "",
                cooperateCd = emp.CooperateCd,
                companyKana = coop?.CompanyNameKana ?? "",
                companyName = coop?.CompanyName ?? "",
                workerFamilyKana = emp.FamilyNameKana,
                workerFirstKana = emp.FirstNameKana,
                workerFamilyName = emp.FamilyName,
                workerFirstName = emp.FirstName,
                workerKana = $"{emp.FamilyNameKana} {emp.FirstNameKana}",
                workerName = emp.DisplayName,
                birthYmd = emp.BirthYmd,
                excludeDate = FormatExcludeDate(emp.RetireYmd),
                entryTime = entry?.EntryTime ?? "",
                exitTime = entry?.ExitTime ?? "",
                reason = entry?.ActionCd ?? ""
            });
        }

        [HttpGet]
        public async Task<IActionResult> LookupCooperate(string cooperateCd)
        {
            if (string.IsNullOrWhiteSpace(cooperateCd))
                return Json(new { ok = false, message = "協力会社コードが未指定です" });

            var cd = cooperateCd.Trim();
            var coop = await _db.Cooperates.AsNoTracking().FirstOrDefaultAsync(c => c.CooperateCd == cd);
            if (coop == null)
                return Json(new { ok = false, message = "協力会社が見つかりません" });

            return Json(new
            {
                ok = true,
                cooperateCd = coop.CooperateCd,
                companyName = coop.CompanyName ?? "",
                companyKana = coop.CompanyNameKana ?? ""
            });
        }

        public class TempRecordRequest
        {
            public string? CompanyCd { get; set; }
            public string? CompanyKana { get; set; }
            public string? CompanyName { get; set; }
            public string? WorkerName { get; set; }
            public string? WorkerKana { get; set; }
            public string? Kind { get; set; }
            public string? EntryRecord { get; set; }
            public string? ExitRecord { get; set; }
            public string? BirthDate { get; set; }
            public string? ExcludeDate { get; set; }
            public string? Reason { get; set; }
            public string? KaisaiCd { get; set; }
            public string? WorkerCd { get; set; }
            public string? JsEmployeeCd { get; set; }
            // 仮作業員ID（画面の仮作業員ID）
            public string? TempEmployeeCd { get; set; }
            public string? QrPrefix { get; set; }
            public string? TempQrKaisaiCd { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> TempInput(string kind)
        {
            var kaisaiCd = HttpContext.Session.GetString("CurrentKaisaiCd");
            var kindUpper = (kind ?? "").ToUpper();

            if (string.IsNullOrEmpty(kaisaiCd))
            {
                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForTempKind(kindUpper),
                        actionCd: "A02",
                        eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                        employeeCd: null,
                        cooperateCd: null,
                        familyName: null,
                        firstName: null,
                        birthYmd: null,
                        entryTime: null,
                        exitTime: null,
                        reasonCd: null,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: null,
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                }
                catch { }

                TempData["Error"] = "イベントが確定していません。";
                return RedirectToAction("Index", "EventSelection");
            }

            var ev = await _db.KaisaiEvents.FirstOrDefaultAsync(x => x.KaisaiCd == kaisaiCd);

            if (ev == null)
            {
                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForTempKind(kindUpper),
                        actionCd: "A02",
                        eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                        employeeCd: null,
                        cooperateCd: null,
                        familyName: null,
                        firstName: null,
                        birthYmd: null,
                        entryTime: null,
                        exitTime: null,
                        reasonCd: null,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: null,
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                }
                catch { }

                TempData["Error"] = "イベント情報が取得できません。";
                return RedirectToAction("Index", "EventSelection");
            }

            ViewBag.Event = ev;
            ViewBag.CurrentKaisaiCd = kaisaiCd;
            ViewBag.LoginDisplay = $"{HttpContext.Session.GetString("BRANCH_CD")}-{HttpContext.Session.GetString("EMPLOYEE_CD")}";

            kind = kindUpper;
            if (kind != "IN" && kind != "OUT")
            {
                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForTempKind(kindUpper),
                        actionCd: "A02",
                        eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                        employeeCd: null,
                        cooperateCd: null,
                        familyName: null,
                        firstName: null,
                        birthYmd: null,
                        entryTime: null,
                        exitTime: null,
                        reasonCd: null,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: null,
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                }
                catch { }

                return RedirectToAction("Index", "EventSelection");
            }

            ViewBag.Kind = kind;
            ViewBag.ModeLabel = kind == "IN" ? "入場" : "退場";
            ViewBag.Title = "入退場登録（臨時対応窓口）";

            try
            {
                await _logService.ActionLogSaveAsync(
                    screenId: ScreenIdForTempKind(kindUpper),
                    actionCd: "A01",
                    eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                    employeeCd: null,
                    cooperateCd: null,
                    familyName: null,
                    firstName: null,
                    birthYmd: null,
                    entryTime: null,
                    exitTime: null,
                    reasonCd: null,
                    sCooperateKana: null,
                    sCooperateName: null,
                    sEmployeeKana: null,
                    sEmployeeKanji: null,
                    sBirthYmd: null,
                    sEmployeeCd: null,
                    sSelect: null,
                    tResult: null,
                    uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                    uTimeStamp: null
                );
            }
            catch
            {
                // ログ失敗は無視
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> TempRecord([FromBody] TempRecordRequest req)
        {
            var now = DateTime.Now;
            var hhmm = now.ToString("HHmm");

            if (req == null)
                return Json(new { ok = false, message = "必須項目が未入力です", time = hhmm });

            if (IsTempQrDisallowed(req.QrPrefix))
                return Json(new { ok = false, message = TempQrNotAllowedMessage, time = hhmm });

            var isJsEmployee = !string.IsNullOrWhiteSpace(req.JsEmployeeCd);
            var suppliedWorkerCd = req.WorkerCd?.Trim();
            var suppliedTempWorkerCd = req.TempEmployeeCd?.Trim();
            var hasTempId = !string.IsNullOrEmpty(suppliedTempWorkerCd);
            var hasWorkerId = !string.IsNullOrEmpty(suppliedWorkerCd) || hasTempId;
            var linkJsEmployee = isJsEmployee && hasTempId;
            var kind = (req.Kind ?? "IN").ToUpper();

            if (isJsEmployee && !string.IsNullOrEmpty(suppliedWorkerCd))
                return Json(new { ok = false, message = "社員と作業員は同時に登録できません。", time = hhmm });

            if (linkJsEmployee && (HttpContext.Session.GetString("EVENT_KBN") != "11" || kind is not ("IN" or "OUT") || req.QrPrefix != "2"))
                return Json(new { ok = false, message = "社員に紐づいた仮QRは教育訓練の臨時入退場でのみ使用できます。", time = hhmm });

            if (string.IsNullOrWhiteSpace(req.WorkerName) || string.IsNullOrWhiteSpace(req.WorkerKana) ||
                string.IsNullOrWhiteSpace(req.Reason) ||
                (!isJsEmployee && (!hasWorkerId || string.IsNullOrWhiteSpace(req.CompanyCd) || req.QrPrefix == JsEmployeeQrPrefix)))
            {
                var message = isJsEmployee
                    ? "社員コード・氏名・氏名カナ・事由は必須です。"
                    : "作業員ID・協力会社コード・氏名・氏名カナ・事由は必須です。";
                return Json(new { ok = false, message, time = hhmm });
            }

            string? birthYmd = null;
            if (!isJsEmployee && !string.IsNullOrWhiteSpace(req.BirthDate))
            {
                if (!DateTime.TryParse(req.BirthDate, out var birthDateValue))
                    return Json(new { ok = false, message = "生年月日が不正です", time = hhmm });

                birthYmd = birthDateValue.ToString("yyyyMMdd");
            }

            var kaisaiCd = !string.IsNullOrWhiteSpace(req.KaisaiCd)
                ? req.KaisaiCd
                : HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd);

            if (string.IsNullOrWhiteSpace(kaisaiCd))
            {
                return Json(new { ok = false, message = "イベントが確定していません", time = hhmm });
            }

            if (linkJsEmployee && (string.IsNullOrWhiteSpace(req.TempQrKaisaiCd) ||
                (!kaisaiCd.StartsWith("Z", StringComparison.Ordinal) && req.TempQrKaisaiCd.Trim() != kaisaiCd)))
                return Json(new { ok = false, message = "仮QRの開催コードを確認してください。", time = hhmm });

            Gm06JsEmployee? jsEmployee = null;
            if (isJsEmployee)
            {
                if (kaisaiCd != HttpContext.Session.GetString(SessionKeyCurrentKaisaiCd))
                    return Json(new { ok = false, message = "開催イベントを選択し直してください。", time = hhmm });

                var (employee, error) = await FindTempJsEmployeeAsync(req.JsEmployeeCd!.Trim(), kaisaiCd);
                if (employee == null)
                    return Json(new { ok = false, message = error, time = hhmm });

                jsEmployee = employee;
                req.CompanyCd = null;
                req.CompanyName = null;
            }

            var tantoCd = HttpContext.Session.GetString("EMPLOYEE_CD");
            var regularCd = jsEmployee?.SyainNo.Trim() ?? suppliedWorkerCd;
            var workerCd = hasTempId ? suppliedTempWorkerCd! : (regularCd ?? "");
            var linkedCd = hasTempId && !string.IsNullOrEmpty(regularCd) ? regularCd : null;

            string familyName = req.WorkerName?.Trim() ?? "";
            string firstName = "";
            if (!string.IsNullOrWhiteSpace(req.WorkerName))
            {
                var parts = req.WorkerName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    familyName = parts[0];
                    firstName = string.Join(' ', parts.Skip(1));
                }
            }

            string familyKana = "";
            string firstKana = "";
            if (!string.IsNullOrWhiteSpace(req.WorkerKana))
            {
                var parts = req.WorkerKana.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    familyKana = parts[0];
                    firstKana = string.Join(' ', parts.Skip(1));
                }
                else
                {
                    familyKana = req.WorkerKana.Trim();
                }
            }

            if (jsEmployee != null)
            {
                familyName = jsEmployee.FamilyName?.Trim() ?? "";
                firstName = jsEmployee.FirstName?.Trim() ?? "";
                familyKana = jsEmployee.FamilyNameKana?.Trim() ?? "";
                firstKana = jsEmployee.FirstNameKana?.Trim() ?? "";
            }

            string? entryTime = null;
            string? exitTime = null;

            if (kind == "IN")
            {
                entryTime = !string.IsNullOrWhiteSpace(req.EntryRecord) ? NormalizeTime(req.EntryRecord) : hhmm;
            }
            else if (kind == "OUT")
            {
                entryTime = !string.IsNullOrWhiteSpace(req.EntryRecord) ? NormalizeTime(req.EntryRecord) : null;
                exitTime = !string.IsNullOrWhiteSpace(req.ExitRecord) ? NormalizeTime(req.ExitRecord) : hhmm;
            }

            var row = await _db.EntryExitLogs.FirstOrDefaultAsync(e => e.KaisaiCd == kaisaiCd && e.EmployeeCd == workerCd);
            if (row != null && (row.Type == JsEmployeeEntryType) != isJsEmployee)
                return Json(new { ok = false, message = "同じコードの入退場記録が別の区分で登録されています。", time = hhmm });

            if (isJsEmployee && !linkJsEmployee && !string.IsNullOrWhiteSpace(row?.TempEmployeeCd))
                return Json(new { ok = false, message = "同じコードが別の社員の仮IDに使用されています。", time = hhmm });

            if (linkJsEmployee && kind == "OUT")
            {
                if (row == null || string.IsNullOrWhiteSpace(row.EntryTime) ||
                    !string.Equals(row.TempEmployeeCd?.Trim(), regularCd, StringComparison.OrdinalIgnoreCase))
                    return Json(new { ok = false, message = "この仮IDと社員コードの入場記録がないため退場登録できません。", time = hhmm });
            }
            else if (linkJsEmployee)
            {
                if (string.Equals(workerCd, regularCd, StringComparison.OrdinalIgnoreCase) ||
                    (row != null && !string.Equals(row.TempEmployeeCd?.Trim(), regularCd, StringComparison.OrdinalIgnoreCase)) ||
                    await _db.JsEmployees.AnyAsync(e => e.SyainNo == workerCd))
                    return Json(new { ok = false, message = "この仮IDは社員コードまたは別の社員の記録に使用されています。", time = hhmm });

                if (await _db.EntryExitLogs.AnyAsync(e => e.KaisaiCd == kaisaiCd && e.Type == JsEmployeeEntryType &&
                    e.EmployeeCd != workerCd && (e.EmployeeCd == regularCd || e.TempEmployeeCd == regularCd)))
                    return Json(new { ok = false, message = "この社員は同じ開催で別のIDで登録されています。", time = hhmm });
            }

            var typeVal = isJsEmployee ? JsEmployeeEntryType : req.QrPrefix switch
            {
                "1" => "1",
                "2" => "5",
                _ => "9"
            };

            if (kind == "IN")
            {
                if (row != null && !string.IsNullOrWhiteSpace(row.ExitTime)
                    && !string.IsNullOrWhiteSpace(entryTime)
                    && string.Compare(entryTime, row.ExitTime, StringComparison.Ordinal) > 0)
                {
                    var displayName = string.Join(" ", new[] { familyName, firstName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    return Json(new { ok = false, message = $"{workerCd} {displayName} 入場時刻が退場時刻よりも後です（退場：{ToHHmm(row.ExitTime)}）" });
                }

                if (row == null)
                {
                    row = new Tt02EntryExit
                    {
                        KaisaiCd = kaisaiCd,
                        EmployeeCd = workerCd,
                        TempEmployeeCd = linkedCd,
                        CooperateCd = req.CompanyCd,
                        CompanyName = req.CompanyName,
                        FamilyName = familyName,
                        FirstName = firstName,
                        FamilyNameKana = string.IsNullOrWhiteSpace(familyKana) ? null : familyKana,
                        FirstNameKana = string.IsNullOrWhiteSpace(firstKana) ? null : firstKana,
                        BirthYmd = birthYmd,
                        Type = typeVal,
                        EntryTime = entryTime,
                        ExitTime = exitTime,
                        ActionCd = string.IsNullOrWhiteSpace(req.Reason) ? null : req.Reason,
                        TensoFlg = null,
                        TensoYmdTime = null,
                        UTantoCd = tantoCd,
                        UTimeStamp = now
                    };
                    _db.EntryExitLogs.Add(row);
                }
                else
                {
                    // 入場登録時は画面の入場記録で常に更新
                    row.EntryTime = entryTime;
                    _db.Entry(row).Property(r => r.EntryTime).IsModified = true;

                    if (string.IsNullOrWhiteSpace(row.CooperateCd) && !string.IsNullOrWhiteSpace(req.CompanyCd))
                        row.CooperateCd = req.CompanyCd;
                    if (string.IsNullOrWhiteSpace(row.CompanyName) && !string.IsNullOrWhiteSpace(req.CompanyName))
                        row.CompanyName = req.CompanyName;
                    if (string.IsNullOrWhiteSpace(row.FamilyName) && !string.IsNullOrWhiteSpace(familyName))
                        row.FamilyName = familyName;
                    if (string.IsNullOrWhiteSpace(row.FirstName) && !string.IsNullOrWhiteSpace(firstName))
                        row.FirstName = firstName;
                    if (string.IsNullOrWhiteSpace(row.FamilyNameKana) && !string.IsNullOrWhiteSpace(familyKana))
                        row.FamilyNameKana = familyKana;
                    if (string.IsNullOrWhiteSpace(row.FirstNameKana) && !string.IsNullOrWhiteSpace(firstKana))
                        row.FirstNameKana = firstKana;
                    if (string.IsNullOrWhiteSpace(row.BirthYmd) && !string.IsNullOrWhiteSpace(birthYmd))
                        row.BirthYmd = birthYmd;
                    if (linkedCd != null)
                        row.TempEmployeeCd = linkedCd;
                    if (!string.IsNullOrWhiteSpace(req.Reason))
                        row.ActionCd = req.Reason;

                    row.UTantoCd = tantoCd;
                    row.UTimeStamp = now;
                }
            }
            else
            {
                if (isJsEmployee && string.IsNullOrWhiteSpace(entryTime))
                    entryTime = row?.EntryTime;
                if (string.IsNullOrWhiteSpace(entryTime))
                {
                    var displayName = string.Join(" ", new[] { familyName, firstName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    return Json(new { ok = false, message = $"{workerCd} {displayName} 入場時刻が登録されていないため退場登録できません。" });
                }

                if (!string.IsNullOrWhiteSpace(exitTime) && string.Compare(exitTime, entryTime, StringComparison.Ordinal) < 0)
                {
                    var displayName = string.Join(" ", new[] { familyName, firstName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    return Json(new { ok = false, message = $"{workerCd} {displayName} 退場時刻が入場時刻より前です（入場:{ToHHmm(entryTime)}）" });
                }

                if (row == null)
                {
                    row = new Tt02EntryExit
                    {
                        KaisaiCd = kaisaiCd,
                        EmployeeCd = workerCd,
                        CooperateCd = req.CompanyCd,
                        CompanyName = req.CompanyName,
                        FamilyName = familyName,
                        FirstName = firstName,
                        FamilyNameKana = string.IsNullOrWhiteSpace(familyKana) ? null : familyKana,
                        FirstNameKana = string.IsNullOrWhiteSpace(firstKana) ? null : firstKana,
                        BirthYmd = birthYmd,
                        Type = typeVal,
                        EntryTime = entryTime,
                        ExitTime = exitTime,
                        ActionCd = string.IsNullOrWhiteSpace(req.Reason) ? null : req.Reason,
                        TensoFlg = null,
                        TensoYmdTime = null,
                        UTantoCd = tantoCd,
                        UTimeStamp = now
                    };
                    _db.EntryExitLogs.Add(row);
                } else {
                    // 退場登録時は画面の入場記録で常に更新
                    row.EntryTime = entryTime;
                    _db.Entry(row).Property(r => r.EntryTime).IsModified = true;

                    row.ExitTime = exitTime;
                    _db.Entry(row).Property(r => r.ExitTime).IsModified = true;

                    if (string.IsNullOrWhiteSpace(row.CooperateCd) && !string.IsNullOrWhiteSpace(req.CompanyCd))
                        row.CooperateCd = req.CompanyCd;
                    if (string.IsNullOrWhiteSpace(row.CompanyName) && !string.IsNullOrWhiteSpace(req.CompanyName))
                        row.CompanyName = req.CompanyName;
                    if (string.IsNullOrWhiteSpace(row.FamilyName) && !string.IsNullOrWhiteSpace(familyName))
                        row.FamilyName = familyName;
                    if (string.IsNullOrWhiteSpace(row.FirstName) && !string.IsNullOrWhiteSpace(firstName))
                        row.FirstName = firstName;
                    if (string.IsNullOrWhiteSpace(row.FamilyNameKana) && !string.IsNullOrWhiteSpace(familyKana))
                        row.FamilyNameKana = familyKana;
                    if (string.IsNullOrWhiteSpace(row.FirstNameKana) && !string.IsNullOrWhiteSpace(firstKana))
                        row.FirstNameKana = firstKana;
                    if (string.IsNullOrWhiteSpace(row.BirthYmd) && !string.IsNullOrWhiteSpace(birthYmd))
                        row.BirthYmd = birthYmd;
                    if (!string.IsNullOrWhiteSpace(req.Reason))
                        row.ActionCd = req.Reason;

                    row.UTantoCd = tantoCd;
                    row.UTimeStamp = now;
                }
            }

            try
            {
                await _db.SaveChangesAsync();

                try
                {
                    await WriteOperationLogAsync(ScreenIdForTempKind(kind), kind == "IN" ? "IN" : "OUT", kaisaiCd, workerCd, null, row.EntryTime, row.ExitTime, jsEmployee);
                }
                catch { }

                try
                {
                    await _logService.ActionLogSaveAsync(
                        screenId: ScreenIdForTempKind(kind),
                        actionCd: "A04",
                        eventCd: string.IsNullOrWhiteSpace(kaisaiCd) ? null : kaisaiCd,
                        employeeCd: workerCd,
                        cooperateCd: req.CompanyCd,
                        familyName: familyName,
                        firstName: firstName,
                        birthYmd: birthYmd,
                        entryTime: row.EntryTime,
                        exitTime: row.ExitTime,
                        reasonCd: req.Reason,
                        sCooperateKana: null,
                        sCooperateName: null,
                        sEmployeeKana: null,
                        sEmployeeKanji: null,
                        sBirthYmd: null,
                        sEmployeeCd: null,
                        sSelect: null,
                        tResult: "T01",
                        uTantoCd: HttpContext.Session.GetString("EMPLOYEE_CD"),
                        uTimeStamp: null
                    );
                }
                catch { }
                var displayName = string.Join(" ", new[] { familyName, firstName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                return Json(new { ok = true, message = kind == "IN" ? $"{workerCd} {displayName} 入場登録しました" : $"{workerCd} {displayName} 退場登録しました", time = kind == "IN" ? row.EntryTime ?? hhmm : row.ExitTime ?? hhmm, code = workerCd });
            }
            catch (Exception)
            {
                return Json(new { ok = false, message = "DB書き込みエラーが発生しました。係員に問い合わせてください。", time = hhmm });
            }
        }

        static string ToHHmm(string? entryTime)
        {
            if (string.IsNullOrWhiteSpace(entryTime)) return "";

            entryTime = entryTime.Trim();

            // 念のため4桁未満でも動くようにゼロ埋め（"930" → "0930"）
            entryTime = entryTime.PadLeft(4, '0');

            return $"{entryTime.Substring(0, 2)}:{entryTime.Substring(2, 2)}";
        }

        private static string NormalizeTime(string? time)
        {
            if (string.IsNullOrWhiteSpace(time))
                return "";

            time = time.Trim().Replace(":", "");

            if (time.Length > 4)
                time = time.Substring(0, 4);
            while (time.Length < 4)
            {
                time = "0" + time;
            }

            return time;
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            await base.OnActionExecutionAsync(context, next).ConfigureAwait(false);
        }
    }
}