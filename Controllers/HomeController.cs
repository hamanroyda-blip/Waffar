using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

public record RestaurantCard(int Id, string Name, string? Type, string City, string? Image, int Available);

public class HomeController(AppDbContext db) : Controller
{
    // الصفحة الأولى: المطاعم المفعلة
    public async Task<IActionResult> Index(string? city, string? type)
    {
        if (User.IsInRole(Roles.Restaurant)) return RedirectToAction("Index", "Restaurant");
        var q = db.Users.Where(u => u.Role == Roles.Restaurant && u.IsActive);
        if (!string.IsNullOrEmpty(city)) q = q.Where(u => u.City == city);
        if (!string.IsNullOrEmpty(type)) q = q.Where(u => u.BusinessType == type);
        ViewBag.City = city;
        ViewBag.Type = type;
        return View(await q.OrderBy(u => u.Name)
            .Select(u => new RestaurantCard(u.Id, u.Name, u.BusinessType, u.City, u.ImagePath,
                u.Offers.Count(o => !o.IsDeleted && o.Quantity > 0)))
            .ToListAsync());
    }

    // صفحة المطعم الواحد وعروضه
    public async Task<IActionResult> Restaurant(int id)
    {
        if (User.IsInRole(Roles.Restaurant)) return RedirectToAction("Index", "Restaurant");
        // باقي الكود زي ما هو
        var r = await db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == Roles.Restaurant && u.IsActive);
        if (r == null) return NotFound();
        ViewBag.Address = await db.Addresses.Where(a => a.UserId == id).Select(a => a.Details).FirstOrDefaultAsync();
        ViewBag.Offers = await db.Offers.Where(o => o.RestaurantId == id && !o.IsDeleted)
            .OrderBy(o => o.Quantity == 0).ThenByDescending(o => o.Id).ToListAsync();
        return View(r);
    }
}
