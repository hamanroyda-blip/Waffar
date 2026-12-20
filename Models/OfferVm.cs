using System.ComponentModel.DataAnnotations;
namespace Waffar.Models;

public class OfferVm
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [Range(0.5, 10000)] public decimal NewPrice { get; set; }
    [Range(0.5, 10000)] public decimal OldPrice { get; set; }
    [Range(0, 1000)] public int Quantity { get; set; } = 1;
    public IFormFile? Image { get; set; }
}
