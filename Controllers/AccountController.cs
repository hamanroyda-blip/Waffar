using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waffar.Data;
using Waffar.Models;

namespace Waffar.Controllers;

public class AccountController(AppDbContext db) : Controller
{
    private readonly PasswordHasher<User> hasher = new();

    public IActionResult Register() => View(new RegisterVm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm m)
    {
        // لا نسمح لأي شخص يسجل نفسه مدير
        if (m.Role != Roles.Customer && m.Role != Roles.Restaurant) ModelState.AddModelError("", "نوع حساب غير صحيح");
        if (m.Role == Roles.Restaurant && !Lists.Types.Contains(m.BusinessType)) ModelState.AddModelError("BusinessType", "اختر نوع النشاط");
        if (await db.Users.AnyAsync(u => u.Phone == m.Phone)) ModelState.AddModelError("Phone", "الرقم مسجل من قبل");
        if (!ModelState.IsValid) return View(m);

        var user = new User
        {
            Name = m.Name, Phone = m.Phone, Role = m.Role, City = m.City,
            BusinessType = m.Role == Roles.Restaurant ? m.BusinessType : null,
            IsActive = m.Role == Roles.Customer // المطعم ينتظر تفعيل المدير
        };
        user.PasswordHash = hasher.HashPassword(user, m.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        TempData["Msg"] = user.IsActive ? "تم إنشاء حسابك، سجل الدخول" : "وصل طلبك، تقدر تدخل بعد تفعيل المدير";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult Login() => View(new LoginVm());

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Phone == m.Login || u.Email == m.Login);
        if (user == null || hasher.VerifyHashedPassword(user, user.PasswordHash, m.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "بيانات الدخول غير صحيحة");
            return View(m);
        }
        if (!user.IsActive)
        {
            ModelState.AddModelError("", "الحساب غير مفعل، تواصل مع الإدارة");
            return View(m);
        }
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
       
     
        // ← استبدل السطر القديم بهذه الثلاث أسطر:
        if (user.Role == Roles.Admin) return RedirectToAction("Index", "Admin");
        if (user.Role == Roles.Restaurant) return RedirectToAction("Index", "Restaurant");
        return RedirectToAction("Index", "Home");
    }
    

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
