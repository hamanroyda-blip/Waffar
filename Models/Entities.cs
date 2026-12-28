using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Waffar.Models;

public static class Roles
{
    public const string Customer = "Customer", Restaurant = "Restaurant", Admin = "Admin";
}

// جدول واحد لكل الحسابات، وعمود Role يحدد الصلاحية
public class User
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(20)] public string Phone { get; set; } = "";
    [MaxLength(100)] public string? Email { get; set; }
    public string PasswordHash { get; set; } = "";
    [MaxLength(20)] public string Role { get; set; } = Roles.Customer;
    [MaxLength(50)] public string City { get; set; } = "";
    [MaxLength(20)] public string? BusinessType { get; set; }
    public bool IsActive { get; set; }
    public string? ImagePath { get; set; }
    public List<Offer> Offers { get; set; } = new();
}

public class Offer
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public User Restaurant { get; set; } = null!;
    [MaxLength(150)] public string Title { get; set; } = "";
    [Precision(10, 2)] public decimal OldPrice { get; set; }
    [Precision(10, 2)] public decimal NewPrice { get; set; }
    public int Quantity { get; set; }
    public string? ImagePath { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}


public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public int OfferId { get; set; }
    public Offer Offer { get; set; } = null!;
    public int Quantity { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "قيد الانتظار";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(30)] public string DeliveryMethod { get; set; } = "استلام شخصي";
}

public class Address
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    [MaxLength(250)] public string Details { get; set; } = "";
}

public class Favorite
{
    public int CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public int RestaurantId { get; set; }
    public User Restaurant { get; set; } = null!;
}
