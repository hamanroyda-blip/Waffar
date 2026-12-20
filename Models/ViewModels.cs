using System.ComponentModel.DataAnnotations;

namespace Waffar.Models;

public class RegisterVm
{
    [Required(ErrorMessage = "اكتب الاسم"), MaxLength(100)] public string Name { get; set; } = "";
    [Required(ErrorMessage = "اكتب رقم الهاتف"), RegularExpression(@"^09\d{8}$", ErrorMessage = "الرقم من 10 خانات ويبدأ بـ 09")]
    public string Phone { get; set; } = "";
    [Required(ErrorMessage = "اكتب كلمة المرور"), MinLength(8, ErrorMessage = "8 خانات على الأقل"), DataType(DataType.Password)]
    public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = Roles.Customer;
    [Required(ErrorMessage = "اختر المدينة")] public string City { get; set; } = "";
    public string? BusinessType { get; set; }
}

public class LoginVm
{
    [Required(ErrorMessage = "اكتب الهاتف أو الإيميل")] public string Login { get; set; } = "";
    [Required(ErrorMessage = "اكتب كلمة المرور"), DataType(DataType.Password)] public string Password { get; set; } = "";
}

public static class Lists
{
    public static readonly string[] Cities = { "طرابلس", "بنغازي", "مصراتة", "الزاوية" };
    public static readonly string[] Types = { "مطعم", "كافيه", "مخبز" };
}
