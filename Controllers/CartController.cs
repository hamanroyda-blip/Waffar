using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

[Authorize(Roles = Roles.Customer)]
public class CartController(AppDbContext db) : Controller
{
    private int Me => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var items = await db.CartItems
            .Include(c => c.Offer).ThenInclude(o => o.Restaurant)
            .Where(c => c.CustomerId == Me && !c.Offer.IsDeleted)
            .OrderByDescending(c => c.Id)
            .ToListAsync();
        return View(items);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int offerId, int quantity = 1)
    {
        if (quantity < 1) quantity = 1;
        var offer = await db.Offers.Include(o => o.Restaurant)
            .FirstOrDefaultAsync(o => o.Id == offerId && !o.IsDeleted && o.Restaurant.IsActive);
        if (offer == null || offer.Quantity < 1)
        {
            TempData["Msg"] = "العرض غير متوفر حالياً";
            return RedirectToAction("Index", "Home");
        }

        var existing = await db.CartItems.FirstOrDefaultAsync(c => c.CustomerId == Me && c.OfferId == offerId);
        if (existing == null)
        {
            db.CartItems.Add(new CartItem { CustomerId = Me, OfferId = offerId, Quantity = Math.Min(quantity, offer.Quantity) });
        }
        else
        {
            existing.Quantity = Math.Min(existing.Quantity + quantity, offer.Quantity);
        }

        await db.SaveChangesAsync();
        TempData["Msg"] = "تمت إضافة العرض إلى السلة";
        var back = Request.Headers.Referer.ToString();
        return !string.IsNullOrEmpty(back) ? Redirect(back) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateQty(int id, int delta)
    {
        var item = await db.CartItems.Include(c => c.Offer)
            .FirstOrDefaultAsync(c => c.Id == id && c.CustomerId == Me);
        if (item == null) return RedirectToAction(nameof(Index));

        var newQty = item.Quantity + delta;
        if (newQty <= 0)
            db.CartItems.Remove(item);
        else
            item.Quantity = Math.Min(newQty, Math.Max(1, item.Offer.Quantity));

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        await db.CartItems.Where(c => c.Id == id && c.CustomerId == Me).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [HttpPost]
    public async Task<IActionResult> Checkout(string deliveryMethod = "استلام شخصي")
    {
        if (deliveryMethod is not ("استلام شخصي" or "دليفري"))
            deliveryMethod = "استلام شخصي";

        var items = await db.CartItems.Include(c => c.Offer)
            .Where(c => c.CustomerId == Me && !c.Offer.IsDeleted)
            .ToListAsync();

        if (items.Count == 0)
        {
            TempData["Msg"] = "سلتك فارغة حالياً";
            return RedirectToAction(nameof(Index));
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var item in items)
        {
            var updated = await db.Offers
                .Where(o => o.Id == item.OfferId && !o.IsDeleted && o.Restaurant.IsActive && o.Quantity >= item.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Quantity, o => o.Quantity - item.Quantity));

            if (updated != 1)
            {
                await tx.RollbackAsync();
                TempData["Msg"] = $"الكمية المطلوبة من «{item.Offer.Title}» لم تعد متوفرة";
                return RedirectToAction(nameof(Index));
            }

            db.Orders.Add(new Order
            {
                CustomerId = Me,
                OfferId = item.OfferId,
                Quantity = item.Quantity,
                Status = "قيد الانتظار",
                DeliveryMethod = deliveryMethod,
                CreatedAt = DateTime.UtcNow
            });
        }

        db.CartItems.RemoveRange(items);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Msg"] = "تم إرسال طلبك بنجاح";
        return RedirectToAction("Orders", "Customer");
    }
}