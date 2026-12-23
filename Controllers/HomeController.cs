using Microsoft.AspNetCore.Mvc;

/*　追加 2026.02.19 Takada strat*/
using QRAttendMvc.Services;
using System;
using System.Threading.Tasks;
/*　追加 2026.02.19 Takada end  */


namespace QRAttendMvc.Controllers
{
    public class HomeController : BaseController
    {
        private const string SessionKeyEventKbn = "EVENT_KBN";

        public HomeController(IActionLogService logService) : base(logService)
        {
        }

        public IActionResult Index()
        {
            var session = HttpContext.Session;
            if (!string.IsNullOrEmpty(session.GetString("BRANCH_CD")) &&
                !string.IsNullOrEmpty(session.GetString("EMPLOYEE_CD")))
            {
                var query = Request.Query;
                var eventKbn = session.GetString(SessionKeyEventKbn);
                if (query.ContainsKey("p1") || query.ContainsKey("p2") || query.ContainsKey("p3"))
                {
                    eventKbn = query["p3"].ToString();
                    if (string.IsNullOrEmpty(query["p1"].ToString()) ||
                        string.IsNullOrEmpty(query["p2"].ToString()) ||
                        string.IsNullOrEmpty(eventKbn))
                    {
                        return BadRequest("起動時はURLパラメータ(p1/p2/p3)をすべて指定してください。");
                    }

                    if (eventKbn is not ("01" or "10" or "11"))
                    {
                        return BadRequest("URLパラメータ(p3)が不正です。イベント区分は01、10、11のいずれかを指定してください。");
                    }

                    session.SetString(SessionKeyEventKbn, eventKbn);
                }
                else if (eventKbn == null)
                {
                    return BadRequest("起動時はURLパラメータ(p1/p2/p3)をすべて指定してください。");
                }

                ViewData["Subtitle"] = eventKbn switch
                {
                    "01" => "安全衛生教育・安全大会",
                    "10" => "訓練受講（認定職業訓練）",
                    "11" => "訓練受講（教育訓練）",
                    _ => "訓練受講"
                };
            }

            return View(); // Views/Home/Index.cshtml
        }

        [HttpGet]
        public IActionResult SessionTimeout()
        {
            HttpContext.Session.Clear();
            return View();
        }

        // ② 「イベント選択」押下ログ（フル項目、無いものはnull）
        public async Task<IActionResult> GoEventSelection()
        {
            await _logService.ActionLogSaveAsync(
                screenId: "G10",
                actionCd: "A02",
                eventCd: null,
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
                uTimeStamp: DateTime.Now
              );

            return RedirectToAction("Index", "EventSelection");
        }
    }
}
