
    namespace Waffar.Models;

    public class CartItem
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public User Customer { get; set; } = null!;
        public int OfferId { get; set; }
        public Offer Offer { get; set; } = null!;
        public int Quantity { get; set; } = 1;
    }


