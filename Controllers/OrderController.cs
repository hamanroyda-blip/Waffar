using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

[Authorize(Roles = Roles.Customer)]
public class OrderController(AppDbContext db) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Create(int offerId, int quantity)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // الخصم في أمر واحد يمنع حجز أكثر من المتاح
        var updated = quantity < 1 ? 0 : await db.Offers
            .Where(o => o.Id == offerId && !o.IsDeleted && o.Restaurant.IsActive && o.Quantity >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Quantity, o => o.Quantity - quantity));
        if (updated == 1)
        {
            db.Orders.Add(new Order { OfferId = offerId, Quantity = quantity, CustomerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!) });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        TempData["Msg"] = updated == 1 ? "تم إرسال طلبك" : "الكمية المطلوبة غير متوفرة";
        var restaurantId = await db.Offers.Where(o => o.Id == offerId).Select(o => o.RestaurantId).FirstOrDefaultAsync();
        return RedirectToAction("Restaurant", "Home", new { id = restaurantId });
    }
}
