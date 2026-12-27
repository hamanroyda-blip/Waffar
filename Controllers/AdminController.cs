using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

public record RestaurantRow(int Id, string Name, string Type, string City, string Phone, bool IsActive, int Offers, int Orders, decimal TotalSales);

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
                db.Orders
                    .Where(r => r.Offer.RestaurantId == u.Id && r.Status == "تم التسليم")
                    .Sum(r => (decimal?)(r.Offer.NewPrice * r.Quantity)) ?? 0m
            ))
            .ToListAsync();
        return View(rows);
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