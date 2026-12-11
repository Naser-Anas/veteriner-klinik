using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    // Ana sayfa: klinik bilgisi, hizmetler ve veterinerler (herkes gorebilir)
    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync(),
            Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync(),
            Veterinerler = await _db.Veterinerler.OrderBy(v => v.Ad).ToListAsync()
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
