using MedApp.Data;
using MedApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace MedApp.Controllers
{
    [Authorize]
    public class MedicinesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const int PageSize = 10;

        public MedicinesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, string search = null)
        {
            var query = _context.Medicines.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(m => m.Name.Contains(search) || m.Company.Contains(search));
            }

            var total = await query.CountAsync();
            var medicines = await query
                .OrderBy(m => m.Name)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize);
            ViewBag.Search = search;

            return View(medicines);
        }

        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var medicine = await _context.Medicines.FindAsync(id);
            if (medicine == null) return NotFound();

            // Fetch description from internet
            medicine.Description = await FetchMedicineDescription(medicine.Name);

            return View(medicine);
        }

        private async Task<string> FetchMedicineDescription(string name)
        {
            using var http = new HttpClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            http.DefaultRequestHeaders.Add("User-Agent", "MedApp/1.0");

            // Step 1: Clean name (remove mg, numbers, etc.)
            string cleaned = System.Text.RegularExpressions.Regex.Replace(name, @"\d+mg|\d+", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();

            // 1️⃣ Try Wikipedia
            try
            {
                string wikiUrl = $"https://en.wikipedia.org/api/rest_v1/page/summary/{Uri.EscapeDataString(cleaned)}";
                var wikiResp = await http.GetAsync(wikiUrl);

                if (wikiResp.IsSuccessStatusCode)
                {
                    var json = await wikiResp.Content.ReadFromJsonAsync<JsonDocument>();
                    if (json.RootElement.TryGetProperty("extract", out var extract))
                        return extract.GetString();
                }
            }
            catch { }

            // 2️⃣ Try openFDA (very reliable)
            try
            {
                string fdaUrl = $"https://api.fda.gov/drug/label.json?search=openfda.brand_name:{Uri.EscapeDataString(cleaned)}&limit=1";
                var fdaResp = await http.GetAsync(fdaUrl);

                if (fdaResp.IsSuccessStatusCode)
                {
                    var json = await fdaResp.Content.ReadFromJsonAsync<JsonDocument>();

                    if (json.RootElement.TryGetProperty("results", out var results))
                    {
                        var first = results[0];

                        if (first.TryGetProperty("description", out var descArray))
                        {
                            return descArray[0].GetString();
                        }
                    }
                }
            }
            catch { }

            // 3️⃣ Fallback message
            return "No description available for this medicine.";
        }





        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Medicine medicine)
        {
            if (ModelState.IsValid)
            {
                medicine.CreatedOn = DateTime.UtcNow;
                _context.Add(medicine);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(medicine);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var medicine = await _context.Medicines.FindAsync(id);
            if (medicine == null) return NotFound();

            return View(medicine);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Medicine medicine)
        {
            if (id != medicine.MedicineId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.Medicines.FindAsync(id);
                    if (existing == null) return NotFound();

                    existing.Name = medicine.Name;
                    existing.Company = medicine.Company;
                    existing.Price = medicine.Price;
                    existing.ExpiryDate = medicine.ExpiryDate;
                    existing.Stock = medicine.Stock;

                    _context.Update(existing);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Medicines.Any(e => e.MedicineId == medicine.MedicineId))
                        return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(medicine);
        }

        [HttpGet("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var medicine = await _context.Medicines.FindAsync(id);
            if (medicine == null) return NotFound();

            _context.Medicines.Remove(medicine);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}

