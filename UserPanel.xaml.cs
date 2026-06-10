using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Windows;
using System.Windows.Controls;
using System;
using System.Data;

namespace AirlineApplication
{
    public partial class UserPanel : Window
    {
        private string? connectionString;
        private int currentUserId;
        private DateTime loginTime;
        private System.Windows.Threading.DispatcherTimer? sessionTimer;

        public UserPanel(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            loginTime = DateTime.Now;

            this.Closing += UserPanel_Closing;

            LoadUserData();
            LoadUserActivities();
            RecordLogin();
            StartSessionTimer();
        }

        private void StartSessionTimer()
        {
            sessionTimer = new System.Windows.Threading.DispatcherTimer();
            sessionTimer.Interval = TimeSpan.FromSeconds(1);
            sessionTimer.Tick += SessionTimer_Tick;
            sessionTimer.Start();
        }

        private void SessionTimer_Tick(object? sender, EventArgs e)
        {
            TimeSpan currentSession = DateTime.Now - loginTime;
            CurrentSessionTextBlock.Text = $"Current session time: {FormatTimeSpan(currentSession)}";
        }

        private string FormatTimeSpan(TimeSpan time)
        {
            if (time.TotalHours >= 24)
            {
                int days = (int)time.TotalDays;
                int hours = time.Hours;
                int minutes = time.Minutes;
                int seconds = time.Seconds;
                return $"{days}d {hours:D2}:{minutes:D2}:{seconds:D2}";
            }
            else
            {
                int hours = (int)time.TotalHours;
                int minutes = time.Minutes;
                int seconds = time.Seconds;
                return $"{hours:D2}:{minutes:D2}:{seconds:D2}";
            }
        }

        private void LoadUserData()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string nameQuery = "SELECT Firstname + ' ' + Lastname FROM Users WHERE UserID = @UserID";
                    using (SqlCommand cmd = new SqlCommand(nameQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", currentUserId);
                        string fullName = cmd.ExecuteScalar()?.ToString() ?? "User";
                        WelcomeNameTextBlock.Text = $"Hi {fullName}, Welcome to AMONIC Airlines.";
                    }

                    string timeQuery = @"
                        SELECT ISNULL(SUM(DATEDIFF(SECOND, LoginDateTime, LogoutDateTime)), 0) AS TotalSeconds
                        FROM UsersTracker
                        WHERE UserID = @UserID 
                          AND LoginDateTime >= DATEADD(DAY, -30, GETDATE())
                          AND LogoutDateTime IS NOT NULL";

                    using (SqlCommand cmd = new SqlCommand(timeQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", currentUserId);
                        int totalSeconds = Convert.ToInt32(cmd.ExecuteScalar());
                        TimeSpan time = TimeSpan.FromSeconds(totalSeconds);

                        TotalTimeTextBlock.Text = $"Time spent on system (last 30 days): {FormatTimeSpan(time)}";
                    }

                    string crashQuery = @"
                        SELECT COUNT(*) 
                        FROM UsersTracker 
                        WHERE UserID = @UserID AND Error IS NOT NULL AND Error != ''";

                    using (SqlCommand cmd = new SqlCommand(crashQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", currentUserId);
                        int crashes = Convert.ToInt32(cmd.ExecuteScalar());
                        TotalCrachTextBlock.Text = $"Number of crashes : {crashes}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadUserActivities()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            FORMAT(LoginDateTime, 'dd/MM/yyyy') AS Date,
                            FORMAT(LoginDateTime, 'HH:mm:ss') AS LoginTime,
                            CASE 
                                WHEN LogoutDateTime IS NOT NULL THEN FORMAT(LogoutDateTime, 'HH:mm:ss')
                                ELSE 'Still logged in'
                            END AS LogoutTime,
                            CASE 
                                WHEN LogoutDateTime IS NOT NULL THEN 
                                    CAST(DATEDIFF(SECOND, LoginDateTime, LogoutDateTime) / 3600 AS VARCHAR) + ':' +
                                    RIGHT('0' + CAST((DATEDIFF(SECOND, LoginDateTime, LogoutDateTime) % 3600) / 60 AS VARCHAR), 2) + ':' +
                                    RIGHT('0' + CAST(DATEDIFF(SECOND, LoginDateTime, LogoutDateTime) % 60 AS VARCHAR), 2)
                                ELSE '--:--:--'
                            END AS TimeSpent,
                            ISNULL(Error, '-') AS ErrorReason
                        FROM UsersTracker
                        WHERE UserID = @UserID
                        ORDER BY LoginDateTime DESC";

                    DataTable dt = new DataTable();
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", currentUserId);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }

                    DataGridUserActivities.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки активностей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RecordLogin()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        INSERT INTO UsersTracker (UserID, LoginDateTime, LogoutDateTime, Error)
                        VALUES (@UserID, @LoginDateTime, NULL, NULL)";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", currentUserId);
                        cmd.Parameters.AddWithValue("@LoginDateTime", loginTime);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка записи входа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RecordLogout(string? error = null)
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        UPDATE UsersTracker 
                        SET LogoutDateTime = @LogoutDateTime, Error = @Error
                        WHERE UserID = @UserID AND LogoutDateTime IS NULL";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@LogoutDateTime", DateTime.Now);
                        cmd.Parameters.AddWithValue("@Error", error ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@UserID", currentUserId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка записи выхода: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (sessionTimer != null)
            {
                sessionTimer.Stop();
                sessionTimer = null;
            }
            base.OnClosing(e);
        }

        private void FlightScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            FlightSchedule flightSchedule = new FlightSchedule(currentUserId);
            flightSchedule.Show();
            this.Close();
        }

        private void FlightSearchButtin_Click(object sender, RoutedEventArgs e)
        {
            FlightSearch flightSearch = new FlightSearch(currentUserId);
            flightSearch.Show();
            this.Close();
        }

        private void PurchaseAmenityButtin_Click(object sender, RoutedEventArgs e)
        {
            PurchaseAmenities purchaseAmenities = new PurchaseAmenities(currentUserId);
            purchaseAmenities.Show();
            this.Close();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (sessionTimer != null)
            {
                sessionTimer.Stop();
                sessionTimer = null;
            }
            RecordLogout();
            Authorization authorization = new Authorization();
            authorization.Show();
            this.Close();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            if (sessionTimer != null)
            {
                sessionTimer.Stop();
                sessionTimer = null;
            }
            RecordLogout();
            this.Close();
            Application.Current.Shutdown();
        }

        private void UserPanel_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            sessionTimer?.Stop();
            RecordLogout(); 
        }
    }
}