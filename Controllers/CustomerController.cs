using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

[Authorize(Roles = Roles.Customer)]
public class CustomerController(AppDbContext db) : Controller
{
    private int Me => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        ViewBag.Addresses = await db.Addresses.Where(a => a.UserId == Me).ToListAsync();
        ViewBag.Favorites = await db.Favorites.Where(f => f.CustomerId == Me).Select(f => f.Restaurant).ToListAsync();
        ViewBag.Orders = await db.Orders.Include(o => o.Offer).ThenInclude(o => o.Restaurant)
            .Where(o => o.CustomerId == Me).OrderByDescending(o => o.Id).ToListAsync();
        return View(await db.Users.FindAsync(Me));
    }

    [HttpPost]
    public async Task<IActionResult> Settings(string name, string phone, string city, string? password)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(phone) || !Lists.Cities.Contains(city)
            || await db.Users.AnyAsync(u => u.Phone == phone && u.Id != Me)
            || (!string.IsNullOrEmpty(password) && password.Length < 8))
            TempData["Msg"] = "لم يتم الحفظ: تأكد من البيانات";
        else
        {
            var me = (await db.Users.FindAsync(Me))!;
            (me.Name, me.Phone, me.City) = (name, phone, city);
            if (!string.IsNullOrEmpty(password)) me.PasswordHash = new PasswordHasher<User>().HashPassword(me, password);
            await db.SaveChangesAsync();
            TempData["Msg"] = "تم حفظ التغييرات";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AddAddress(string details)
    {
        if (!string.IsNullOrWhiteSpace(details) && details.Length <= 250)
        {
            db.Addresses.Add(new Address { UserId = Me, Details = details });
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        await db.Addresses.Where(a => a.Id == id && a.UserId == Me).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }

    // تضيف المطعم للمفضلة، ولو موجود تشيله
    [HttpPost]
    public async Task<IActionResult> ToggleFavorite(int id)
    {
        var fav = await db.Favorites.FindAsync(Me, id);
        if (fav != null) db.Favorites.Remove(fav);
        else if (await db.Users.AnyAsync(u => u.Id == id && u.Role == Roles.Restaurant))
            db.Favorites.Add(new Favorite { CustomerId = Me, RestaurantId = id });
        await db.SaveChangesAsync();

        var back = Request.Headers.Referer.ToString();
        return !string.IsNullOrEmpty(back) ? Redirect(back) : RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Orders()
    {
        var orders = await db.Orders
            .Include(o => o.Offer).ThenInclude(o => o.Restaurant)
            .Where(o => o.CustomerId == Me)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
        return View(orders);
    }
}
