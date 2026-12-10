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

        public HomeController(IActionLogService logService) : base(logService)
        {
        }

        public IActionResult Index()
        {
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
