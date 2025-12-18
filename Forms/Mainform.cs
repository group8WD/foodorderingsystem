using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using FoodOrderingSystem.Controls;
using FoodOrderingSystem.Data;
using FoodOrderingSystem.Models;

namespace FoodOrderingSystem.Forms
{
    public class MainForm : Form
    {
        private readonly DatabaseService _dbService;
        private List<CartItem> _cartItems;
        private List<FoodItem> _allFoodItems; 
        
        // Session Info
        private string _userRole;
        private string _username;

        // UI Controls - Initialized in InitializeLayout
        private FlowLayoutPanel _menuContainer = null!;
        private FlowLayoutPanel _cartContainer = null!;
        private FlowLayoutPanel _historyContainer = null!; 
        private Label _lblTotal = null!;
        private Panel _sidebarCategories = null!;
        private Panel _rightCartPanel = null!; 
        
        // Nullable because it's not always set
        private Button? _currentCategoryBtn;
        
        private Label _lblPageTitle = null!; 
        private Button? _btnHistory; // Reference to hide/show

        // Default constructor to fix build error in LandingForm.cs
        // Defaults to User mode if no arguments provided
        public MainForm() : this("User", "Guest")
        {
        }

        public MainForm(string role, string username)
        {
            _userRole = role;
            _username = username;

            _dbService = new DatabaseService();
            _cartItems = new List<CartItem>();
            _allFoodItems = new List<FoodItem>();

            this.Text = $"Food Ordering System - {role} Mode ({username})";
            this.Size = new Size(1300, 850);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = DbConfig.LightColor;
            this.Font = DbConfig.MainFont;
            this.FormClosed += (s, e) => Application.Exit(); // Close app on exit

            InitializeLayout();
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            
            // Logic based on Role
            if (_userRole == "Admin")
            {
                // Admin starts at History View
                await LoadDataAsync(); // Load basic data
                ShowHistoryView();
            }
            else
            {
                // User starts at Menu View
                await LoadDataAsync();
            }
        }

        private async Task LoadDataAsync()
        {
            // Only load menu items if we are in User mode (or if needed later)
            if (_menuContainer != null)
            {
                _menuContainer.Controls.Clear();
                Label loading = new Label { Text = "Loading Menu...", AutoSize = true, Font = new Font("Segoe UI", 16F), Padding = new Padding(20) };
                _menuContainer.Controls.Add(loading);
            }

            _allFoodItems = await _dbService.GetFoodItemsAsync();
            
            PopulateSidebar();
            
            if (_userRole == "User")
            {
                FilterMenu("All");
            }
        }

        private void PopulateSidebar()
        {
            _sidebarCategories.Controls.Clear();
            
            // Only Users need categories
            if (_userRole != "User") return;

            var categories = _allFoodItems.Select(x => x.Category).Distinct().OrderBy(x => x).ToList();
            categories.Insert(0, "All"); 

            foreach (var cat in categories)
            {
                Button btn = CreateCategoryButton(cat);
                if (cat == "All") 
                {
                    SetActiveCategory(btn);
                }
                _sidebarCategories.Controls.Add(btn);
            }
        }

        private void FilterMenu(string category)
        {
            // Logic specific to View Switching
            _historyContainer.Visible = false;
            
            // ADMIN: Cannot access Menu
            if (_userRole == "Admin") return;

            _menuContainer.Visible = true;
            _sidebarCategories.Visible = true;
            _rightCartPanel.Visible = true;
            _lblPageTitle.Text = $"Welcome, {_username}";

            _menuContainer.Controls.Clear();

            var itemsToShow = category == "All" 
                ? _allFoodItems 
                : _allFoodItems.Where(i => i.Category == category).ToList();

            if (itemsToShow.Count == 0)
            {
                Label empty = new Label { Text = "No items found.", AutoSize = true, Font = new Font("Segoe UI", 14F), Padding = new Padding(20) };
                _menuContainer.Controls.Add(empty);
                return;
            }

            foreach (var item in itemsToShow) 
            {
                _menuContainer.Controls.Add(CreateFoodCard(item));
            }
        }

        private void SetActiveCategory(Button btn)
        {
            if (_currentCategoryBtn != null)
            {
                _currentCategoryBtn.BackColor = DbConfig.DarkColor;
                _currentCategoryBtn.ForeColor = Color.White;
            }
            
            _currentCategoryBtn = btn;
            _currentCategoryBtn.BackColor = DbConfig.PrimaryColor; 
            _currentCategoryBtn.ForeColor = Color.White;
        }

        private void InitializeLayout()
        {
            // --- 1. TOP NAVIGATION BAR ---
            Panel topPanel = new Panel 
            { 
                Dock = DockStyle.Top, 
                Height = 70, 
                BackColor = DbConfig.DarkColor,
                Padding = new Padding(20, 10, 20, 10)
            };

            Label lblBrand = new Label 
            { 
                Text = _userRole == "Admin" ? "ADMIN DASHBOARD" : "Gourmet System", 
                Font = new Font("Segoe UI", 18F, FontStyle.Bold), 
                ForeColor = _userRole == "Admin" ? Color.Orange : Color.White, 
                AutoSize = true, 
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft
            };

            FlowLayoutPanel navButtons = new FlowLayoutPanel 
            { 
                Dock = DockStyle.Right, 
                FlowDirection = FlowDirection.RightToLeft, 
                AutoSize = true, 
                WrapContents = false 
            };

            Button btnLogout = CreateNavButton("Logout");
            btnLogout.Click += (s, e) => {
                new LoginForm().Show();
                this.Hide();
            };

            // Only show History button if Admin (User shouldn't see it per request)
            if (_userRole == "Admin")
            {
                _btnHistory = CreateNavButton("Refresh"); // Renamed for Admin context
                _btnHistory.Click += (s, e) => LoadHistoryData();
                navButtons.Controls.Add(_btnHistory);
            }

            navButtons.Controls.Add(btnLogout);

            topPanel.Controls.Add(navButtons);
            topPanel.Controls.Add(lblBrand);

            // --- 2. RIGHT PANEL (Cart) - Only for User ---
            _rightCartPanel = new Panel 
            { 
                Dock = DockStyle.Right, 
                Width = 380, 
                BackColor = Color.White, 
                Padding = new Padding(15),
                Visible = (_userRole == "User")
            };
            _rightCartPanel.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, _rightCartPanel.ClientRectangle, Color.LightGray, ButtonBorderStyle.Solid);

            Label lblCartTitle = new Label { Text = "Current Order", Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = DbConfig.DarkColor, Dock = DockStyle.Top, Height = 50 };
            
            Panel checkoutPanel = new Panel { Dock = DockStyle.Bottom, Height = 160, BackColor = Color.White };
            _lblTotal = new Label { Text = "Total: ₱0.00", ForeColor = DbConfig.PrimaryColor, Font = new Font("Segoe UI", 20F, FontStyle.Bold), Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleRight, Height = 50 };
            
            ModernButton btnCheckout = new ModernButton { Text = "Checkout", BackColor = DbConfig.AccentColor, Dock = DockStyle.Top, Height = 50 };
            btnCheckout.Click += BtnCheckout_Click;

            ModernButton btnClear = new ModernButton { Text = "Clear All", BackColor = Color.IndianRed, Dock = DockStyle.Top, Height = 40 };
            btnClear.Click += (s, e) => { _cartItems.Clear(); UpdateCartUI(); };

            checkoutPanel.Controls.Add(btnCheckout);
            checkoutPanel.Controls.Add(new Panel { Height = 10, Dock = DockStyle.Top });
            checkoutPanel.Controls.Add(btnClear);
            checkoutPanel.Controls.Add(_lblTotal);

            _cartContainer = new FlowLayoutPanel 
            { 
                Dock = DockStyle.Fill, 
                AutoScroll = true,
                BackColor = Color.WhiteSmoke,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0)
            };

            _rightCartPanel.Controls.Add(_cartContainer);
            _rightCartPanel.Controls.Add(checkoutPanel);
            _rightCartPanel.Controls.Add(lblCartTitle);

            // --- 3. LEFT SIDEBAR (Categories) - Only for User ---
            _sidebarCategories = new Panel 
            { 
                Dock = DockStyle.Left, 
                Width = 220, 
                BackColor = DbConfig.DarkColor,
                AutoScroll = true,
                Padding = new Padding(0, 10, 0, 0),
                Visible = (_userRole == "User")
            };
            
            Label lblCatHeader = new Label 
            { 
                Text = "CATEGORIES", 
                Dock = DockStyle.Top, 
                ForeColor = Color.Silver, 
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), 
                Height = 30, 
                Padding = new Padding(15, 0, 0, 0),
                TextAlign = ContentAlignment.BottomLeft
            };
            _sidebarCategories.Controls.Add(lblCatHeader);

            // --- 4. CENTER CONTENT ---
            Panel centerPanel = new Panel { Dock = DockStyle.Fill, BackColor = DbConfig.LightColor };
            
            Panel centerHeader = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.White, Padding = new Padding(20, 0, 0, 0) };
            _lblPageTitle = new Label { Text = "Menu", Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = DbConfig.DarkColor, Dock = DockStyle.Left, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft };
            centerHeader.Controls.Add(_lblPageTitle);
            
            _menuContainer = new FlowLayoutPanel 
            { 
                Dock = DockStyle.Fill, 
                AutoScroll = true, 
                BackColor = DbConfig.LightColor, 
                Padding = new Padding(20),
                Visible = (_userRole == "User")
            };

            _historyContainer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = DbConfig.LightColor,
                Padding = new Padding(20),
                Visible = (_userRole == "Admin")
            };

            centerPanel.Controls.Add(_menuContainer);
            centerPanel.Controls.Add(_historyContainer);
            centerPanel.Controls.Add(centerHeader);
            
            this.Controls.Add(centerPanel);
            this.Controls.Add(_sidebarCategories);
            this.Controls.Add(_rightCartPanel); 
            this.Controls.Add(topPanel);

            topPanel.BringToFront();
            if (_rightCartPanel.Visible) _rightCartPanel.BringToFront();
            if (_sidebarCategories.Visible) _sidebarCategories.BringToFront();
            centerPanel.BringToFront();
        }

        private void ShowHistoryView()
        {
            _menuContainer.Visible = false;
            
            // Ensure Sidebar/Cart hidden
            _sidebarCategories.Visible = false;
            _rightCartPanel.Visible = false;
            
            _historyContainer.Visible = true;
            _lblPageTitle.Text = "Order Management";
            
            if (_currentCategoryBtn != null)
            {
                _currentCategoryBtn.BackColor = DbConfig.DarkColor;
                _currentCategoryBtn.ForeColor = Color.White;
                _currentCategoryBtn = null;
            }

            LoadHistoryData();
        }

        private async void LoadHistoryData()
        {
            _historyContainer.Controls.Clear();
            Label loading = new Label { Text = "Loading Records...", AutoSize = true, Font = new Font("Segoe UI", 12F), Padding = new Padding(20) };
            _historyContainer.Controls.Add(loading);

            var allOrders = await _dbService.GetOrdersAsync();
            allOrders = allOrders.OrderByDescending(o => o.Date).ToList();

            _historyContainer.Controls.Clear();

            if (allOrders.Count == 0)
            {
                _historyContainer.Controls.Add(new Label { Text = "No transaction history available.", Font = new Font("Segoe UI", 12F), AutoSize = true, Padding = new Padding(20) });
                return;
            }

            foreach(var order in allOrders)
            {
                // Create Receipt Card
                Panel receipt = new Panel 
                { 
                    Width = 280, 
                    Height = 420, // Increased height for admin controls
                    BackColor = Color.White, 
                    Margin = new Padding(15) 
                };

                receipt.Paint += (s, e) => {
                    ControlPaint.DrawBorder(e.Graphics, receipt.ClientRectangle, Color.LightGray, ButtonBorderStyle.Solid);
                    using (Pen pen = new Pen(Color.Gray, 2))
                    {
                        pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                        e.Graphics.DrawLine(pen, 15, 80, receipt.Width - 15, 80); 
                        e.Graphics.DrawLine(pen, 15, receipt.Height - 140, receipt.Width - 15, receipt.Height - 140); 
                    }
                };

                // --- Admin Controls (Only if Admin) ---
                if (_userRole == "Admin")
                {
                    // Delete Button
                    Label btnDelete = new Label
                    {
                        Text = "✕", Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.IndianRed, Cursor = Cursors.Hand, AutoSize = true, Location = new Point(receipt.Width - 30, 5)
                    };
                    btnDelete.Click += async (s, e) => {
                        if(MessageBox.Show("Delete this record permanently?", "Admin Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) {
                            await _dbService.DeleteOrderAsync(order.Id);
                            LoadHistoryData();
                        }
                    };
                    receipt.Controls.Add(btnDelete);
                    btnDelete.BringToFront();

                    // Status Buttons Container
                    Panel pnlAdminActions = new Panel { Dock = DockStyle.Bottom, Height = 40, BackColor = Color.WhiteSmoke };
                    
                    Button btnComplete = new Button { Text = "✓ Complete", Dock = DockStyle.Left, Width = 140, FlatStyle = FlatStyle.Flat, BackColor = Color.LightGreen, Font = new Font("Segoe UI", 8F) };
                    btnComplete.Click += async (s, e) => {
                        await _dbService.UpdateOrderStatusAsync(order.Id, "Completed");
                        LoadHistoryData();
                    };

                    Button btnCancel = new Button { Text = "⚠ Cancel", Dock = DockStyle.Right, Width = 140, FlatStyle = FlatStyle.Flat, BackColor = Color.MistyRose, Font = new Font("Segoe UI", 8F) };
                    btnCancel.Click += async (s, e) => {
                        await _dbService.UpdateOrderStatusAsync(order.Id, "Cancelled");
                        LoadHistoryData();
                    };

                    pnlAdminActions.Controls.Add(btnComplete);
                    pnlAdminActions.Controls.Add(btnCancel);
                    receipt.Controls.Add(pnlAdminActions);
                }

                // 1. Header
                Label lblTitle = new Label { Text = "ORDER RECEIPT", Font = new Font("Courier New", 12F, FontStyle.Bold), ForeColor = Color.Black, Dock = DockStyle.Top, Height = 40, TextAlign = ContentAlignment.MiddleCenter };
                Label lblId = new Label { Text = $"#{order.Id} - {order.CustomerName}", Font = new Font("Courier New", 10F), ForeColor = Color.Gray, Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleCenter };

                // 2. Items List
                Label lblItems = new Label 
                { 
                    Text = order.Items.Replace(", ", "\n"), 
                    Font = new Font("Courier New", 10F), 
                    ForeColor = Color.Black, 
                    Location = new Point(15, 90), 
                    Size = new Size(250, 180),
                    TextAlign = ContentAlignment.TopLeft
                };

                // 3. Footer
                Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 100, BackColor = Color.Transparent };
                
                Label lblTotal = new Label { Text = $"TOTAL: ₱{order.Total:N2}", Font = new Font("Courier New", 14F, FontStyle.Bold), ForeColor = DbConfig.PrimaryColor, Dock = DockStyle.Top, Height = 40, TextAlign = ContentAlignment.MiddleCenter };
                Label lblDate = new Label { Text = order.Date.ToString("MMM dd, yyyy\nhh:mm tt").ToUpper(), Font = new Font("Courier New", 9F), ForeColor = Color.Gray, Dock = DockStyle.Top, Height = 40, TextAlign = ContentAlignment.MiddleCenter };
                
                // Status Badge
                Color statusColor = order.Status == "Completed" ? Color.Green : (order.Status == "Pending" ? Color.Orange : Color.Red);
                Label lblStatus = new Label { Text = $"[{order.Status.ToUpper()}]", Font = new Font("Courier New", 9F, FontStyle.Bold), ForeColor = statusColor, Dock = DockStyle.Bottom, Height = 20, TextAlign = ContentAlignment.MiddleCenter };

                footer.Controls.Add(lblStatus);
                footer.Controls.Add(lblDate);
                footer.Controls.Add(lblTotal);

                receipt.Controls.Add(lblItems);
                receipt.Controls.Add(footer); 
                receipt.Controls.Add(lblId);
                receipt.Controls.Add(lblTitle); 

                _historyContainer.Controls.Add(receipt);
            }
        }

        private Button CreateNavButton(string text)
        {
            Button btn = new Button
            {
                Text = text,
                Height = 40,
                Width = 100,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                Cursor = Cursors.Hand,
                Margin = new Padding(10, 5, 0, 5)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 80, 80);
            return btn;
        }

        private Button CreateCategoryButton(string text)
        {
            Button btn = new Button
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 50,
                FlatStyle = FlatStyle.Flat,
                BackColor = DbConfig.DarkColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(20, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            
            btn.Click += (s, e) => 
            {
                SetActiveCategory(btn);
                FilterMenu(text);
            };
            return btn;
        }

        private Panel CreateFoodCard(FoodItem item)
        {
            Panel card = new Panel 
            { 
                Width = 200, Height = 220, BackColor = Color.White, Margin = new Padding(10) 
            };
            card.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, card.ClientRectangle, Color.FromArgb(230,230,230), ButtonBorderStyle.Solid);

            Label lblName = new Label { Text = item.Name, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = DbConfig.TextColor, Dock = DockStyle.Top, Height = 60, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(5) };
            Label lblPrice = new Label { Text = $"₱{item.Price:F2}", Font = new Font("Segoe UI", 13F, FontStyle.Bold), ForeColor = DbConfig.PrimaryColor, Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleCenter };
            Label lblCat = new Label { Text = item.Category, Font = new Font("Segoe UI", 8F), ForeColor = Color.Gray, Dock = DockStyle.Top, Height = 20, TextAlign = ContentAlignment.MiddleCenter };

            ModernButton btnAdd = new ModernButton { Text = "Add to Order", BackColor = DbConfig.PrimaryColor, Dock = DockStyle.Bottom, Height = 40 };
            btnAdd.Click += (s, e) => {
                var existing = _cartItems.FirstOrDefault(c => c.Food.Id == item.Id);
                if (existing != null) existing.Quantity++; else _cartItems.Add(new CartItem { Food = item, Quantity = 1 });
                UpdateCartUI();
            };

            card.Controls.Add(btnAdd);
            card.Controls.Add(lblPrice);
            card.Controls.Add(lblName);
            card.Controls.Add(lblCat);
            return card;
        }

        // Fix: object? sender to match nullable EventHandler
        private async void BtnCheckout_Click(object? sender, EventArgs e)
        {
            if (_cartItems.Count == 0) return;
            decimal total = _cartItems.Sum(c => c.TotalPrice);
            
            // Check sender nullability just in case, though usually not null
            var btn = sender as Button;
            if (btn != null) 
            {
                btn.Enabled = false;
                btn.Text = "Processing...";
            }

            try {
                // Pass username as customer name
                int orderId = await _dbService.PlaceOrderAsync(_cartItems, total, _username);
                MessageBox.Show($"Order #{orderId} Placed Successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _cartItems.Clear();
                UpdateCartUI();
            } catch (Exception ex) {
                MessageBox.Show("Error: " + ex.Message);
            } finally {
                if (btn != null)
                {
                    btn.Enabled = true;
                    btn.Text = "Checkout";
                }
            }
        }

        private void UpdateCartUI()
        {
            _cartContainer.Controls.Clear();
            decimal total = 0;

            _cartContainer.SuspendLayout();

            foreach (var item in _cartItems) 
            {
                total += item.TotalPrice;

                Panel row = new Panel
                {
                    Width = _cartContainer.Width - 10,
                    Height = 85,
                    BackColor = Color.White,
                    Margin = new Padding(5, 5, 5, 0)
                };
                
                row.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, row.ClientRectangle, 
                    Color.Transparent, 0, ButtonBorderStyle.None,
                    Color.Transparent, 0, ButtonBorderStyle.None,
                    Color.Transparent, 0, ButtonBorderStyle.None,
                    Color.LightGray, 1, ButtonBorderStyle.Solid);

                Label lblName = new Label { Text = item.Food.Name, Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = DbConfig.TextColor, Location = new Point(10, 8), AutoSize = false, Width = 180, Height = 25, AutoEllipsis = true };
                Label lblUnitPrice = new Label { Text = $"@ ₱{item.Food.Price:F2}", Font = new Font("Segoe UI", 8F), ForeColor = Color.Gray, Location = new Point(10, 32), AutoSize = true };
                Label lblLineTotal = new Label { Text = $"₱{item.TotalPrice:F2}", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = DbConfig.PrimaryColor, Location = new Point(10, 55), AutoSize = true };

                Panel qtyPanel = new Panel { Size = new Size(110, 35), Location = new Point(row.Width - 120, 25), BackColor = Color.WhiteSmoke };

                Button btnMinus = new Button { Text = "-", Width = 35, Dock = DockStyle.Left, FlatStyle = FlatStyle.Flat, BackColor = Color.LightGray };
                btnMinus.FlatAppearance.BorderSize = 0;
                
                Label lblQty = new Label { Text = item.Quantity.ToString(), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
                
                Button btnPlus = new Button { Text = "+", Width = 35, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.LightGray };
                btnPlus.FlatAppearance.BorderSize = 0;

                btnMinus.Click += (s, e) => { item.Quantity--; if (item.Quantity <= 0) _cartItems.Remove(item); UpdateCartUI(); };
                btnPlus.Click += (s, e) => { item.Quantity++; UpdateCartUI(); };

                qtyPanel.Controls.Add(lblQty);
                qtyPanel.Controls.Add(btnPlus);
                qtyPanel.Controls.Add(btnMinus);

                row.Controls.Add(lblName);
                row.Controls.Add(lblUnitPrice);
                row.Controls.Add(lblLineTotal);
                row.Controls.Add(qtyPanel);

                _cartContainer.Controls.Add(row);
            }

            _cartContainer.ResumeLayout();
            _lblTotal.Text = $"Total: ₱{total:F2}";
        }
    }
}