using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.Windows;

namespace AirlineApplication
{
    public partial class NoLogoutReasons : Window
    {
        private string? connectionString;
        private int trackerId;
        private DateTime lastLoginTime;

        public NoLogoutReasons(int trackerId, DateTime lastLoginTime)
        {
            InitializeComponent();
            this.trackerId = trackerId;
            this.lastLoginTime = lastLoginTime;
            connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

            LastLoginDateTimeTextBlock.Text = $"No logout detected for your last login on {lastLoginTime:dd/MM/yyyy} at {lastLoginTime:HH:mm:ss}";
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            string reason = "";

            if (SoftwareCrashRadioButton.IsChecked == true)
                reason = "Software Crash";
            else if (SystemCrashRadioButton.IsChecked == true)
                reason = "System Crash";

            if (string.IsNullOrEmpty(reason))
            {
                MessageBox.Show("Пожалуйста, выберите причину отказа системы!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        UPDATE UsersTracker 
                        SET LogoutDateTime = @LogoutDateTime, 
                            Error = @Error 
                        WHERE TrackerID = @TrackerID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@LogoutDateTime", DateTime.Now);
                        cmd.Parameters.AddWithValue("@Error", reason);
                        cmd.Parameters.AddWithValue("@TrackerID", trackerId);
                        cmd.ExecuteNonQuery();
                    }
                }

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения причины: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}