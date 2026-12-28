using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

[Authorize(Roles = Roles.Restaurant)]
public class RestaurantController(AppDbContext db, IWebHostEnvironment env) : Controller
{
    private int Me => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        ViewBag.Offers = await db.Offers.Where(o => o.RestaurantId == Me && !o.IsDeleted).OrderByDescending(o => o.Id).ToListAsync();
        ViewBag.Orders = await db.Orders.Include(o => o.Offer).Include(o => o.Customer)
            .Where(o => o.Offer.RestaurantId == Me).OrderByDescending(o => o.Id).ToListAsync();
        ViewBag.Address = await db.Addresses.Where(a => a.UserId == Me).Select(a => a.Details).FirstOrDefaultAsync();
        return View(await db.Users.FindAsync(Me));
    }

    // إضافة (Id = 0) أو تعديل عرض
    [HttpPost]
    public async Task<IActionResult> SaveOffer(OfferVm m)
    {
        if (!ModelState.IsValid || m.NewPrice >= m.OldPrice)
        {
            TempData["Msg"] = "تأكد من البيانات، والسعر المخفض لازم يكون أقل من الأصلي";
            return RedirectToAction(nameof(Index));
        }
        // الشرط على RestaurantId يمنع مطعم من تعديل عروض غيره
        var offer = m.Id == 0 ? new Offer { RestaurantId = Me }
            : await db.Offers.FirstOrDefaultAsync(o => o.Id == m.Id && o.RestaurantId == Me);
        if (offer == null) return NotFound();
        (offer.Title, offer.NewPrice, offer.OldPrice, offer.Quantity) = (m.Title, m.NewPrice, m.OldPrice, m.Quantity);
        offer.ImagePath = await Images.Save(m.Image, env) ?? offer.ImagePath;
        if (m.Id == 0) db.Offers.Add(offer);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteOffer(int id)
    {
        // حذف منطقي حتى تبقى الطلبات القديمة
        await db.Offers.Where(o => o.Id == id && o.RestaurantId == Me)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.IsDeleted, true));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, string status)
    {
        if (status is not ("جاهز" or "تم التسليم" or "ملغي")) return BadRequest();
        var order = await db.Orders.Include(o => o.Offer).FirstOrDefaultAsync(o => o.Id == id && o.Offer.RestaurantId == Me);
        if (order == null) return NotFound();
        if (order.Status is not ("ملغي" or "تم التسليم"))
        {
            order.Status = status;
            if (status == "ملغي") order.Offer.Quantity += order.Quantity; // نرجع الكمية
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

 

    [HttpPost]
    public async Task<IActionResult> Settings(string name, string phone, string type, string? password, IFormFile? image, string? details)
    {
        var me = (await db.Users.FindAsync(Me))!;
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(phone) || !Lists.Types.Contains(type)
            || await db.Users.AnyAsync(u => u.Phone == phone && u.Id != Me)
            || (!string.IsNullOrEmpty(password) && password.Length < 8))
            TempData["Msg"] = "لم يتم الحفظ: تأكد من الاسم والرقم، وكلمة المرور 8 خانات على الأقل";
        else
        {
            (me.Name, me.Phone, me.BusinessType) = (name, phone, type);
            me.ImagePath = await Images.Save(image, env) ?? me.ImagePath;
            if (!string.IsNullOrEmpty(password)) me.PasswordHash = new PasswordHasher<User>().HashPassword(me, password);
            if (!string.IsNullOrWhiteSpace(details) && details.Length <= 250)
            {
                var address = await db.Addresses.FirstOrDefaultAsync(a => a.UserId == Me);
                if (address == null) db.Addresses.Add(new Address { UserId = Me, Details = details });
                else address.Details = details;
            }
            await db.SaveChangesAsync();
            TempData["Msg"] = "تم حفظ التغييرات";
        }
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Offers()
    {
        var offers = await db.Offers
            .Where(o => o.RestaurantId == Me && !o.IsDeleted)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
        return View(offers);
    }

    public async Task<IActionResult> Orders()
    {
        var orders = await db.Orders
            .Include(o => o.Offer).Include(o => o.Customer)
            .Where(o => o.Offer.RestaurantId == Me)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
        return View(orders);
    }

    public async Task<IActionResult> Stats()
    {
        var completed = await db.Orders.Include(o => o.Offer)
            .Where(o => o.Offer.RestaurantId == Me && o.Status == "تم التسليم")
            .ToListAsync();
        ViewBag.MealsSaved = completed.Sum(o => o.Quantity);
        ViewBag.TotalRevenue = completed.Sum((Func<Order, decimal>)(o => (decimal)(o.Offer.NewPrice * o.Quantity)));
        ViewBag.TotalSavedForCustomers = completed.Sum((Func<Order, decimal>)(o => (decimal)((o.Offer.OldPrice - o.Offer.NewPrice) * o.Quantity)));
        ViewBag.TopOffers = completed
            .GroupBy(o => o.Offer.Title)
            .Select(g => new { Title = g.Key, Qty = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.Offer.NewPrice * x.Quantity) })
            .OrderByDescending(x => x.Qty)
            .Take(5)
            .ToList();
        return View();
    }

    public async Task<IActionResult> Profile()
    {
        ViewBag.Address = await db.Addresses.Where(a => a.UserId == Me).Select(a => a.Details).FirstOrDefaultAsync();
        return View(await db.Users.FindAsync(Me));
    }
}
