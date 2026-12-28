using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

public record RestaurantRow(int Id, string Name, string Type, string City, string Phone, bool IsActive, int Offers, int Orders, decimal ActiveOffersValue);
public record MonthlyRestaurantReport(
    int RestaurantId,
    string Name,
    string Type,
    int Year,
    int Month,
    decimal UnsoldValue,
    decimal SoldValue,
    decimal TotalValue
);

[Authorize(Roles = Roles.Admin)]
public class AdminController(AppDbContext db) : Controller
{
    private int Me => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var rows = await db.Users
            .Where(u => u.Role == Roles.Restaurant)
            .OrderBy(u => u.IsActive).ThenBy(u => u.Name)
            .Select(u => new RestaurantRow(
                u.Id,
                u.Name,
                u.BusinessType ?? "",
                u.City,
                u.Phone,
                u.IsActive,
                u.Offers.Count(o => !o.IsDeleted),
                db.Orders.Count(r => r.Offer.RestaurantId == u.Id),
                // قيمة العروض المتبقية المعروضة + قيمة الطلبات المحجوزة والمباعة (غير الملغية)
                (u.Offers
                    .Where(o => !o.IsDeleted && o.Quantity > 0)
                    .Sum(o => (decimal?)(o.NewPrice * o.Quantity)) ?? 0m)
                +
                (db.Orders
                    .Where(r => r.Offer.RestaurantId == u.Id && r.Status != "ملغي")
                    .Sum(r => (decimal?)(r.Offer.NewPrice * r.Quantity)) ?? 0m)
            ))
            .ToListAsync();
        return View(rows);
    }
    public async Task<IActionResult> Report()
    {
        var offers = await db.Offers
            .Include(o => o.Restaurant)
            .Where(o => !o.IsDeleted && o.Quantity > 0)
            .ToListAsync();

        var orders = await db.Orders
            .Include(o => o.Offer).ThenInclude(o => o.Restaurant)
            .Where(o => o.Status != "ملغي")
            .ToListAsync();

        var map = new Dictionary<(int RestId, string Name, string Type, int Year, int Month), (decimal Unsold, decimal Sold)>();

        foreach (var o in offers)
        {
            var dt = o.CreatedAt.ToLocalTime();
            if (dt.Year < 2020) dt = new DateTime(2026, 12, 28);
            var key = (o.RestaurantId, o.Restaurant.Name, o.Restaurant.BusinessType ?? "", dt.Year, dt.Month);
            var val = map.GetValueOrDefault(key);
            map[key] = (val.Unsold + (o.NewPrice * o.Quantity), val.Sold);
        }

        foreach (var r in orders)
        {
            var dt = r.CreatedAt.ToLocalTime();
            if (dt.Year < 2020) dt = new DateTime(2026, 12, 28);
            var key = (r.Offer.RestaurantId, r.Offer.Restaurant.Name, r.Offer.Restaurant.BusinessType ?? "", dt.Year, dt.Month);
            var val = map.GetValueOrDefault(key);
            map[key] = (val.Unsold, val.Sold + (r.Offer.NewPrice * r.Quantity));
        }

        var report = map
            .Select(kv => new MonthlyRestaurantReport(
                kv.Key.RestId,
                kv.Key.Name,
                kv.Key.Type,
                kv.Key.Year,
                kv.Key.Month,
                kv.Value.Unsold,
                kv.Value.Sold,
                kv.Value.Unsold + kv.Value.Sold
            ))
            .OrderBy(r => r.Name)
            .ThenByDescending(r => r.Year)
            .ThenByDescending(r => r.Month)
            .ToList();

        return View(report);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int id)
    {
        var r = await db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == Roles.Restaurant);
        if (r == null) return NotFound();
        r.IsActive = !r.IsActive;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Settings()
    {
        return View(await db.Users.FindAsync(Me));
    }

    [HttpPost]
    public async Task<IActionResult> Settings(string email, string currentPassword, string? newPassword)
    {
        var me = (await db.Users.FindAsync(Me))!;
        var hasher = new PasswordHasher<User>();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(currentPassword)
            || hasher.VerifyHashedPassword(me, me.PasswordHash, currentPassword) == PasswordVerificationResult.Failed
            || (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 8))
            TempData["Msg"] = "لم يتم الحفظ: تأكد من كلمة المرور الحالية، والجديدة 8 خانات على الأقل";
        else
        {
            me.Email = email;
            if (!string.IsNullOrEmpty(newPassword)) me.PasswordHash = hasher.HashPassword(me, newPassword);
            await db.SaveChangesAsync();
            TempData["Msg"] = "تم حفظ التغييرات";
        }
        return RedirectToAction(nameof(Settings));
    }
}