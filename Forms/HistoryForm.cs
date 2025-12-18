using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using FoodOrderingSystem.Data;
using FoodOrderingSystem.Models;

namespace FoodOrderingSystem.Forms
{
    public class HistoryForm : Form
    {
        private readonly DatabaseService _dbService;
        private FlowLayoutPanel _previewPanel;
        
        public HistoryForm()
        {
            _dbService = new DatabaseService();
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Receipt Preview";
            this.Size = new Size(400, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;

            _previewPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            this.Controls.Add(_previewPanel);
        }

        // Method likely called to generate the receipt view
        public async Task GenerateReceiptPreviewAsync(int orderId, string date, string total)
        {
            _previewPanel.Controls.Clear();

            // Fix CS8604: Check for null
            if (total == null) total = "0.00";
            if (date == null) date = DateTime.Now.ToString();

            // Header
            Label lblHeader = new Label
            {
                Text = "RECEIPT",
                Font = new Font("Courier New", 16, FontStyle.Bold),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 0, 20)
            };
            _previewPanel.Controls.Add(lblHeader);

            Label lblDetails = new Label
            {
                Text = $"Order #{orderId}\n{date}",
                Font = new Font("Courier New", 10),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 20)
            };
            _previewPanel.Controls.Add(lblDetails);

            // Fetch Data
            OrderRecord order = await _dbService.GetOrderDetailsAsync(orderId);

            if (order != null && order.DetailedItems != null)
            {
                // Fix CS1579: Iterate over DetailedItems (List<OrderItem>), NOT the order object itself
                foreach (var item in order.DetailedItems)
                {
                    Panel itemPanel = new Panel { Width = 340, Height = 25, Margin = new Padding(0) };
                    
                    Label name = new Label { Text = $"{item.Quantity}x {item.Name}", AutoSize = true, Location = new Point(0, 0), Font = new Font("Courier New", 9) };
                    Label price = new Label { Text = $"{item.Total:N2}", AutoSize = true, Location = new Point(280, 0), Font = new Font("Courier New", 9) };

                    itemPanel.Controls.Add(name);
                    itemPanel.Controls.Add(price);
                    _previewPanel.Controls.Add(itemPanel);
                }
            }
            else
            {
                 Label lblError = new Label { Text = "Order details not found.", ForeColor = Color.Red, AutoSize = true };
                 _previewPanel.Controls.Add(lblError);
            }

            // Footer
            Label lblTotal = new Label
            {
                Text = $"--------------------------------\nTOTAL: {total}",
                Font = new Font("Courier New", 12, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 20, 0, 0)
            };
            _previewPanel.Controls.Add(lblTotal);
        }
    }
}