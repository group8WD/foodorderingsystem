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
        private readonly string _usersFilePath;
        private readonly string _menuFilePath; // NEW: Save menu state
        private List<FoodItem> _foodItems;
        private List<User> _users; 

        public DatabaseService()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _ordersFilePath = Path.Combine(baseDir, "orders.json");
            _usersFilePath = Path.Combine(baseDir, "users.json");
            _menuFilePath = Path.Combine(baseDir, "menu.json");
            
            InitializeMenu();
            InitializeUsers(); 
        }

        private void InitializeMenu()
        {
            // Try to load from file first
            if (File.Exists(_menuFilePath))
            {
                try
                {
                    string json = File.ReadAllText(_menuFilePath);
                    _foodItems = JsonSerializer.Deserialize<List<FoodItem>>(json) ?? new List<FoodItem>();
                }
                catch { _foodItems = new List<FoodItem>(); }
            }

            // If empty (first run), populate defaults
            if (_foodItems == null || _foodItems.Count == 0)
            {
                _foodItems = new List<FoodItem>
                {
                    new FoodItem { Id = 1, Name = "Angus Burger", Price = 180.00m, Category = "Burgers", IsAvailable = true },
                    new FoodItem { Id = 2, Name = "Cheeseburger", Price = 120.00m, Category = "Burgers", IsAvailable = true },
                    new FoodItem { Id = 3, Name = "Chicken Sandwich", Price = 150.00m, Category = "Burgers", IsAvailable = true },
                    new FoodItem { Id = 4, Name = "Large Fries", Price = 90.00m, Category = "Sides", IsAvailable = true },
                    new FoodItem { Id = 5, Name = "Onion Rings", Price = 85.00m, Category = "Sides", IsAvailable = true },
                    new FoodItem { Id = 6, Name = "Spaghetti Platter", Price = 220.00m, Category = "Pasta", IsAvailable = true },
                    new FoodItem { Id = 7, Name = "Chicken Carbonara", Price = 240.00m, Category = "Pasta", IsAvailable = true },
                    new FoodItem { Id = 8, Name = "Family Bucket", Price = 850.00m, Category = "Chicken", IsAvailable = true },
                    new FoodItem { Id = 9, Name = "Chicken Solo", Price = 120.00m, Category = "Chicken", IsAvailable = true },
                    new FoodItem { Id = 10, Name = "Coke 1.5L", Price = 80.00m, Category = "Drinks", IsAvailable = true },
                    new FoodItem { Id = 11, Name = "Iced Tea", Price = 60.00m, Category = "Drinks", IsAvailable = true },
                    new FoodItem { Id = 12, Name = "Chocolate Sundae", Price = 55.00m, Category = "Dessert", IsAvailable = true }
                };
                SaveMenu();
            }
        }

        private void SaveMenu()
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(_foodItems, options);
            File.WriteAllText(_menuFilePath, json);
        }

        // NEW: Update Stock
        public void ToggleProductAvailability(int id)
        {
            var item = _foodItems.FirstOrDefault(f => f.Id == id);
            if (item != null)
            {
                item.IsAvailable = !item.IsAvailable;
                SaveMenu();
            }
        }

        private void InitializeUsers()
        {
            if (File.Exists(_usersFilePath))
            {
                try
                {
                    string json = File.ReadAllText(_usersFilePath);
                    _users = JsonSerializer.Deserialize<List<User>>(json) ?? new List<User>();
                }
                catch
                {
                    _users = new List<User>();
                }
            }
            else
            {
                _users = new List<User>();
                _users.Add(new User { Username = "admin", Password = "admin123", Role = "Admin" });
                _users.Add(new User { Username = "user", Password = "user123", Role = "User" });
                SaveUsers(); 
            }
        }

        private void SaveUsers()
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(_users, options);
            File.WriteAllText(_usersFilePath, json);
        }

        public string AuthenticateUser(string username, string password)
        {
            var user = _users.FirstOrDefault(u => 
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) && 
                u.Password == password);

            return user?.Role;
        }

        public bool RegisterUser(string username, string password)
        {
            if (_users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            {
                return false; 
            }

            var newUser = new User 
            { 
                Username = username, 
                Password = password, 
                Role = "User"
            };

            _users.Add(newUser);
            SaveUsers();
            return true;
        }

        public List<User> GetUsers()
        {
            return _users;
        }

        public void DeleteUser(string username)
        {
            var user = _users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
            if (user != null)
            {
                _users.Remove(user);
                SaveUsers();
            }
        }

        public Task<List<FoodItem>> GetFoodItemsAsync()
        {
            return Task.FromResult(_foodItems);
        }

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
                Status = "Pending"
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