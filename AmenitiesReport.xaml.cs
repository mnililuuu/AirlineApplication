using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;
using System.Windows;

namespace AirlineApplication
{
    public partial class AmenitiesReport : Window
    {
        private string? connectionString;
        private int currentUserId;

        public AmenitiesReport(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            DataGridAmenities.ItemsSource = null;
            Loaded += AmenitiesReport_Loaded;

            FlightNumberTextBox.GotFocus += RemovePlaceholderFlightNumber;
            FlightNumberTextBox.LostFocus += AddPlaceholderFlightNumber;
        }

        private void RemovePlaceholderFlightNumber(object sender, RoutedEventArgs e)
        {
            if (FlightNumberTextBox.Text == "[xxx]")
                FlightNumberTextBox.Text = "";
        }

        private void AddPlaceholderFlightNumber(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FlightNumberTextBox.Text))
                FlightNumberTextBox.Text = "[xxx]";
        }

        private void AmenitiesReport_Loaded(object sender, RoutedEventArgs e)
        {
            DateRangeRadioButton.IsChecked = true;
            DataGridAmenities.ItemsSource = null;
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (DateRangeRadioButton.IsChecked == true)
            {
                LoadByDateRange();
            }
            else if (FlightDateRadioButton.IsChecked == true)
            {
                LoadByFlightAndDate();
            }
        }

        private void LoadByDateRange()
        {
            if (FromDatePicker.SelectedDate == null || ToDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите диапазон дат!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime fromDate = FromDatePicker.SelectedDate.Value;
            DateTime toDate = ToDatePicker.SelectedDate.Value;

            if (fromDate > toDate)
            {
                MessageBox.Show("Дата 'От' не может быть позже даты 'До'!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            SUM(CASE WHEN a.AmenityTitle = 'Extra Blanket' THEN 1 ELSE 0 END) AS ExtraBlanket,
                            SUM(CASE WHEN a.AmenityTitle = 'Next Seat Free' THEN 1 ELSE 0 END) AS NextSeatFree,
                            SUM(CASE WHEN a.AmenityTitle = 'Two Neighboring Seats Free' THEN 1 ELSE 0 END) AS TwoNeighboringSeatsFree,
                            SUM(CASE WHEN a.AmenityTitle = 'Tablet Rental' THEN 1 ELSE 0 END) AS TabletRental,
                            SUM(CASE WHEN a.AmenityTitle = 'Laptop Rental' THEN 1 ELSE 0 END) AS LaptopRental,
                            SUM(CASE WHEN a.AmenityTitle = 'Lounge Access' THEN 1 ELSE 0 END) AS LoungeAccess,
                            SUM(CASE WHEN a.AmenityTitle = 'Soft Drinks' THEN 1 ELSE 0 END) AS SoftDrinks,
                            SUM(CASE WHEN a.AmenityTitle = 'Premium Headphones Rental' THEN 1 ELSE 0 END) AS PremiumHeadphones,
                            SUM(CASE WHEN a.AmenityTitle = 'Extra Bag' THEN 1 ELSE 0 END) AS ExtraBag,
                            SUM(CASE WHEN a.AmenityTitle = 'Fast Checkin Lane' THEN 1 ELSE 0 END) AS FastCheckinLane,
                            SUM(CASE WHEN a.AmenityTitle = 'Wi-Fi 50 mb' THEN 1 ELSE 0 END) AS WiFi50,
                            SUM(CASE WHEN a.AmenityTitle = 'Wi-Fi 250 mb' THEN 1 ELSE 0 END) AS WiFi250
                        FROM AmenitiesTickets at
                        JOIN Amenities a ON at.AmenityID = a.AmenityID
                        JOIN Tickets t ON at.TicketID = t.TicketID
                        JOIN Schedules s ON t.ScheduleID = s.ScheduleID
                        WHERE s.Date BETWEEN @FromDate AND @ToDate";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@FromDate", fromDate);
                        cmd.Parameters.AddWithValue("@ToDate", toDate);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DataTable dt = new DataTable();
                            dt.Load(reader);

                            if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                            {
                                DataGridAmenities.ItemsSource = dt.DefaultView;
                            }
                            else
                            {
                                DataGridAmenities.ItemsSource = null;
                                MessageBox.Show("За выбранный период услуг не найдено!", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadByFlightAndDate()
        {
            string flightNumber = FlightNumberTextBox.Text.Trim();

            if (string.IsNullOrEmpty(flightNumber) || flightNumber == "[xxxx]")
            {
                MessageBox.Show("Введите номер рейса!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (FlightDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату рейса!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime flightDate = FlightDatePicker.SelectedDate.Value;

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string checkQuery = @"
                        SELECT COUNT(*) FROM Schedules 
                        WHERE FlightNumber = @FlightNumber AND Date = @Date";

                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@FlightNumber", flightNumber);
                        checkCmd.Parameters.AddWithValue("@Date", flightDate);

                        int count = (int)checkCmd.ExecuteScalar();

                        if (count == 0)
                        {
                            MessageBox.Show("Рейс с указанным номером и датой не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    string query = @"
                        SELECT 
                            SUM(CASE WHEN a.AmenityTitle = 'Extra Blanket' THEN 1 ELSE 0 END) AS ExtraBlanket,
                            SUM(CASE WHEN a.AmenityTitle = 'Next Seat Free' THEN 1 ELSE 0 END) AS NextSeatFree,
                            SUM(CASE WHEN a.AmenityTitle = 'Two Neighboring Seats Free' THEN 1 ELSE 0 END) AS TwoNeighboringSeatsFree,
                            SUM(CASE WHEN a.AmenityTitle = 'Tablet Rental' THEN 1 ELSE 0 END) AS TabletRental,
                            SUM(CASE WHEN a.AmenityTitle = 'Laptop Rental' THEN 1 ELSE 0 END) AS LaptopRental,
                            SUM(CASE WHEN a.AmenityTitle = 'Lounge Access' THEN 1 ELSE 0 END) AS LoungeAccess,
                            SUM(CASE WHEN a.AmenityTitle = 'Soft Drinks' THEN 1 ELSE 0 END) AS SoftDrinks,
                            SUM(CASE WHEN a.AmenityTitle = 'Premium Headphones Rental' THEN 1 ELSE 0 END) AS PremiumHeadphones,
                            SUM(CASE WHEN a.AmenityTitle = 'Extra Bag' THEN 1 ELSE 0 END) AS ExtraBag,
                            SUM(CASE WHEN a.AmenityTitle = 'Fast Checkin Lane' THEN 1 ELSE 0 END) AS FastCheckinLane,
                            SUM(CASE WHEN a.AmenityTitle = 'Wi-Fi 50 mb' THEN 1 ELSE 0 END) AS WiFi50,
                            SUM(CASE WHEN a.AmenityTitle = 'Wi-Fi 250 mb' THEN 1 ELSE 0 END) AS WiFi250
                        FROM AmenitiesTickets at
                        JOIN Amenities a ON at.AmenityID = a.AmenityID
                        JOIN Tickets t ON at.TicketID = t.TicketID
                        JOIN Schedules s ON t.ScheduleID = s.ScheduleID
                        WHERE s.FlightNumber = @FlightNumber AND s.Date = @Date";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@FlightNumber", flightNumber);
                        cmd.Parameters.AddWithValue("@Date", flightDate);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DataTable dt = new DataTable();
                            dt.Load(reader);

                            if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                            {
                                DataGridAmenities.ItemsSource = dt.DefaultView;
                            }
                            else
                            {
                                DataGridAmenities.ItemsSource = null;
                                MessageBox.Show("Для указанного рейса услуг не найдено!", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            AdministratorPanel adminPanel = new AdministratorPanel(currentUserId);
            adminPanel.Show();
            this.Close();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Authorization auth = new Authorization();
            auth.Show();
            this.Close();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
            Application.Current.Shutdown();
        }
    }
}