using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRAttendMvc.Models;
using QRAttendMvc.Services;
using System.Text;
using System.Text.RegularExpressions;

namespace QRAttendMvc.Controllers
{
    public class JsEmployeeSearchController(IActionLogService logService, AppDbContext db) : BaseController(logService)
    {
        [HttpGet]
        public async Task<IActionResult> Index(string? employeeCd, string? departmentCd, string? departmentName,
            string? employeeNameKana, string? employeeName, bool searched, string? kind)
        {
            var session = HttpContext.Session;
            if (session.GetString("EVENT_KBN") is not ("10" or "11"))
                return NotFound();

            ViewBag.Kind = string.Equals(kind, "OUT", StringComparison.OrdinalIgnoreCase) ? "OUT" : "IN";
            ViewBag.LoginText = $"{session.GetString("BRANCH_CD")}-{session.GetString("EMPLOYEE_CD")}";
            ViewBag.Searched = searched;

            if (!searched)
                return View(Array.Empty<Gm06JsEmployee>());

            var query = db.JsEmployees.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(employeeCd))
            {
                var key = employeeCd.Trim().Normalize(NormalizationForm.FormKC);
                query = query.Where(e => e.SyainNo.StartsWith(key));
            }
            if (!string.IsNullOrWhiteSpace(departmentCd))
            {
                var key = departmentCd.Trim().Normalize(NormalizationForm.FormKC);
                query = query.Where(e => e.BusyoCd != null && e.BusyoCd.StartsWith(key));
            }
            if (!string.IsNullOrWhiteSpace(departmentName))
            {
                var key = departmentName.Trim();
                query = query.Where(e => e.BusyoName != null && e.BusyoName.Contains(key));
            }
            if (!string.IsNullOrWhiteSpace(employeeNameKana))
            {
                var key = Regex.Replace(employeeNameKana.Normalize(NormalizationForm.FormKC), @"\s+", "");
                query = query.Where(e => ((e.FamilyNameKana ?? "") + (e.FirstNameKana ?? "")).Replace(" ", "").Replace("@", "").Contains(key));
            }
            if (!string.IsNullOrWhiteSpace(employeeName))
            {
                var key = Regex.Replace(employeeName, @"\s+", "");
                query = query.Where(e => ((e.FamilyName ?? "") + (e.FirstName ?? "")).Replace(" ", "").Replace("@", "").Contains(key));
            }

            return View(await query.OrderBy(e => e.SyainNo).ToListAsync());
        }
    }
}
