using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json; 
using FoodOrderingSystem.Models;

namespace FoodOrderingSystem.Data
{
    public class DatabaseService
    {
        private readonly string _ordersFilePath;
        private List<FoodItem> _foodItems;

        public DatabaseService()
        {
            _ordersFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "orders.json");
            InitializeMenu();
        }

        private void InitializeMenu()
        {
            _foodItems = new List<FoodItem>
            {
                new FoodItem { Id = 1, Name = "Angus Burger", Price = 180.00m, Category = "Burgers" },
                new FoodItem { Id = 2, Name = "Cheeseburger", Price = 120.00m, Category = "Burgers" },
                new FoodItem { Id = 3, Name = "Chicken Sandwich", Price = 150.00m, Category = "Burgers" },
                new FoodItem { Id = 4, Name = "Large Fries", Price = 90.00m, Category = "Sides" },
                new FoodItem { Id = 5, Name = "Onion Rings", Price = 85.00m, Category = "Sides" },
                new FoodItem { Id = 6, Name = "Spaghetti Platter", Price = 220.00m, Category = "Pasta" },
                new FoodItem { Id = 7, Name = "Chicken Carbonara", Price = 240.00m, Category = "Pasta" },
                new FoodItem { Id = 8, Name = "Family Bucket", Price = 850.00m, Category = "Chicken" },
                new FoodItem { Id = 9, Name = "Chicken Solo", Price = 120.00m, Category = "Chicken" },
                new FoodItem { Id = 10, Name = "Coke 1.5L", Price = 80.00m, Category = "Drinks" },
                new FoodItem { Id = 11, Name = "Iced Tea", Price = 60.00m, Category = "Drinks" },
                new FoodItem { Id = 12, Name = "Chocolate Sundae", Price = 55.00m, Category = "Dessert" }
            };
        }

        // --- Authentication ---
        public string AuthenticateUser(string username, string password)
        {
            // Simple mock authentication
            if (username.ToLower() == "admin" && password == "admin123") return "Admin";
            if (username.ToLower() == "user" && password == "user123") return "User";
            
            // Allow any other non-empty username as a "User" for testing
            if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password)) return "User";

            return null;
        }

        public Task<List<FoodItem>> GetFoodItemsAsync()
        {
            return Task.FromResult(_foodItems);
        }

        // Updated to include customerName
        public async Task<int> PlaceOrderAsync(List<CartItem> cartItems, decimal total, string customerName)
        {
            var orders = await GetOrdersAsync();
            
            int newId = orders.Count > 0 ? orders.Max(o => o.Id) + 1 : 1001;
            
            string itemsSummary = string.Join(", ", cartItems.Select(i => $"{i.Food.Name} x{i.Quantity}"));

            var detailedItems = cartItems.Select(c => new OrderItem 
            { 
                Name = c.Food.Name, 
                Price = c.Food.Price, 
                Quantity = c.Quantity 
            }).ToList();

            var newOrder = new OrderRecord
            {
                Id = newId,
                Date = DateTime.Now,
                CustomerName = customerName,
                Total = total,
                Items = itemsSummary,
                DetailedItems = detailedItems,
                Status = "Pending" // Default status
            };

            orders.Add(newOrder);
            await SaveOrdersAsync(orders);

            return newId;
        }

        public async Task<List<OrderRecord>> GetOrdersAsync()
        {
            if (!File.Exists(_ordersFilePath)) return new List<OrderRecord>();

            try
            {
                string json = await File.ReadAllTextAsync(_ordersFilePath);
                var orders = JsonSerializer.Deserialize<List<OrderRecord>>(json);
                return orders ?? new List<OrderRecord>();
            }
            catch
            {
                return new List<OrderRecord>();
            }
        }
        
        public async Task<OrderRecord> GetOrderDetailsAsync(int orderId)
        {
            var orders = await GetOrdersAsync();
            return orders.FirstOrDefault(o => o.Id == orderId);
        }

        public async Task DeleteOrderAsync(int orderId)
        {
            var orders = await GetOrdersAsync();
            var orderToRemove = orders.FirstOrDefault(o => o.Id == orderId);
            if (orderToRemove != null)
            {
                orders.Remove(orderToRemove);
                await SaveOrdersAsync(orders);
            }
        }

        public async Task UpdateOrderStatusAsync(int orderId, string newStatus)
        {
            var orders = await GetOrdersAsync();
            var order = orders.FirstOrDefault(o => o.Id == orderId);
            if (order != null)
            {
                order.Status = newStatus;
                await SaveOrdersAsync(orders);
            }
        }

        private async Task SaveOrdersAsync(List<OrderRecord> orders)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(orders, options);
            await File.WriteAllTextAsync(_ordersFilePath, json);
        }
    }
}