using AttivaMente.Core.Models;
using AttivaMente.Core.OfficeAutomation;
using AttivaMente.Core.Security;
using AttivaMente.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AttivaMente.Web.Controllers
{
    public class UtenteController : Controller
    {
        private readonly UtenteRepository _repoUtenti;
        private readonly RuoloRepository _repoRuoli;

        private readonly SelectList? _slRuoli;

        private readonly string _templatePath;

        public UtenteController(IConfiguration config)
        {
            string connStr = config.GetConnectionString("DefaultConnection")!;
            _repoUtenti = new UtenteRepository(connStr);
            _repoRuoli = new RuoloRepository(connStr);
            _slRuoli = new SelectList(_repoRuoli.GetAll(), "Id", "Nome");
            _templatePath = config["DocxTemplatePath"]!;
        }

        public IActionResult Index(string? searchTerm, int ruoloFilter,
            string? orderBy, string? direction,
            int numPage = 1, int pageSize = 50)
        {
            ViewBag.subTitle = "- Utenti";
            ViewBag.slRuoli = _slRuoli;

            ViewBag.searchTerm = searchTerm;
            ViewBag.ruoloFilter = ruoloFilter;
            ViewBag.orderBy = orderBy;
            ViewBag.direction = direction;

            if (numPage < 1) numPage = -1;
            int totRows = _repoUtenti.Count(searchTerm, ruoloFilter);
            int totalPages = (int)Math.Ceiling(totRows / (double)pageSize);
            if (numPage > totalPages) numPage = totalPages;
            ViewBag.numPage = numPage;
            ViewBag.pageSize = pageSize;
            ViewBag.totalPages = totalPages;

            var utenti = _repoUtenti.Search(searchTerm, ruoloFilter,
                orderBy, direction,
                numPage, pageSize);
            return View(utenti);
        }

        public IActionResult Details(int id)
        {
            ViewBag.subTitle = $"- Utente {id}";
            var utente = _repoUtenti.GetById(id);
            return View(utente);
        }

        public IActionResult Create()
        {
            // Propongo la form in GET popolando il ViewBag per la combo dei ruoli
            ViewBag.slRuoli = _slRuoli;
            return View();
        }

        [HttpPost]
        public IActionResult Create(Utente utente, string password, string confermaPassword)
        {
            if (password != null && confermaPassword != null && password.Length > 3 && password == confermaPassword)
            {
                utente.PasswordHash = PasswordHelper.HashPassword(password);
                if (ModelState.IsValid)
                {
                    _repoUtenti.Add(utente);
                    return RedirectToAction("Index");
                }
            }
            else
            {
                ModelState.AddModelError("Password", "Password non valida o le password non coincidono");
            }
            // Se qualcosa va storto ripropongo la form in GET ripopolando il ViewBag per la combo dei ruoli
            ViewBag.slRuoli = _slRuoli;
            return View(utente);
        }

        public IActionResult Delete(int id)
        {
            var utente = _repoUtenti.GetById(id);
            if (utente == null) return NotFound();
            return View(utente);
        }

        [HttpPost]
        public ActionResult DeleteConfirmed(int id)
        {
            _repoUtenti.Delete(id);
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            var utente = _repoUtenti.GetById(id);
            if (utente == null) return NotFound();
            ViewBag.slRuoli = _slRuoli;
            return View(utente);
        }

        [HttpPost]
        public IActionResult Edit(Utente utente)
        {
            if (ModelState.IsValid)
            {
                var oldUtente = _repoUtenti.GetById(utente.Id);
                if (oldUtente == null) return NotFound();
                utente.PasswordHash = oldUtente.PasswordHash;
                _repoUtenti.Update(utente, utente.Id);
                return RedirectToAction("Index");
            }
            ViewBag.slRuoli = _slRuoli;
            return View(utente);
        }

        public IActionResult ExportUserDocx(int id)
        {
            var utente = _repoUtenti.GetById(id);
            if (utente == null) return NotFound();
            byte[] fileBytes = WordAutomation.GetSingleUserDocxBytes(utente, _templatePath);
            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"Utente_{id}.docx"
            );
        }

        public IActionResult ExportUsersXlsx(string? searchTerm, int ruoloFilter, string? orderBy, string? direction)
        {
            var utenti = _repoUtenti.Search(searchTerm, ruoloFilter, orderBy, direction);
            if (utenti == null || utenti.Count == 0) return NotFound();
            byte[] fileBytes = ExcelAutomation.GetUsersXlsxBytes(utenti);
            return File(
                    fileBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Utenti_{DateTime.Now:yyyyMMdd}.xlsx");
        }

    }
}
