namespace FoodOrderingSystem.Models
{
    public class FoodItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string Category { get; set; }
        public bool IsAvailable { get; set; } = true; // NEW: Track stock status
    }

    public class CartItem
    {
        public FoodItem Food { get; set; }
        public int Quantity { get; set; }
        public decimal TotalPrice => Food.Price * Quantity;
    }

    public class User
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string Role { get; set; } = "User";
    }

    // Helper model for Order History Grid
    public class OrderSummary
    {
        public int OrderId { get; set; }
        public System.DateTime Date { get; set; }
        public decimal TotalAmount { get; set; }
    }
    
    // Helper model for Receipt Details
    public class OrderDetailItem
    {
        public string FoodName { get; set; }
        public int Quantity { get; set; }
        public decimal PriceAtTime { get; set; }
    }
}