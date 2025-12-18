using System;
using System.Windows.Forms;
using FoodOrderingSystem.Forms;

namespace FoodOrderingSystem
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            // CHANGE: Start with LoginForm instead of LandingForm
            Application.Run(new LoginForm());
        }
    }
}