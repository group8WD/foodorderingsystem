using System;
using System.Collections.Generic;

namespace FoodOrderingSystem.Models
{
    public class OrderItem
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal Total => Price * Quantity;
    }

    public class OrderRecord
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string CustomerName { get; set; } // Added to track who ordered
        public decimal Total { get; set; }
        public string Items { get; set; } // Summary string
        public List<OrderItem> DetailedItems { get; set; } = new List<OrderItem>(); // List for iteration
        public string Status { get; set; }
    }
}