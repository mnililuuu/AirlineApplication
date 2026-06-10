using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Windows;
using System;

namespace AirlineApplication
{
    public partial class EditSchedule : Window
    {
        private string? connectionString;
        private int scheduleId;
        private int currentUserId;

        public EditSchedule(int scheduleId, int userId)
        {
            InitializeComponent();
            this.scheduleId = scheduleId;
            this.currentUserId = userId;
            LoadScheduleData();

            TimeTextBox.GotFocus += RemovePlaceholderTime;
            TimeTextBox.LostFocus += AddPlaceholderTime;

            EconomyPriceTextBox.GotFocus += RemovePlaceholderEconomyPrice;
            EconomyPriceTextBox.LostFocus += AddPlaceholderEconomyPrice;
        }

        private void RemovePlaceholderTime(object sender, RoutedEventArgs e)
        {
            if (TimeTextBox.Text == "[hh:mm]")
                TimeTextBox.Text = "";
        }

        private void AddPlaceholderTime(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TimeTextBox.Text))
                TimeTextBox.Text = "[hh:mm]";
        }

        private void RemovePlaceholderEconomyPrice(object sender, RoutedEventArgs e)
        {
            if (TimeTextBox.Text == "[$]")
                TimeTextBox.Text = "";
        }

        private void AddPlaceholderEconomyPrice(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TimeTextBox.Text))
                TimeTextBox.Text = "[$]";
        }

        private void LoadScheduleData()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            s.ScheduleID,
                            s.Date,
                            s.Time,
                            s.EconomyPrice,
                            s.BusinessPrice,
                            s.FirstPrice,
                            dep.IATACode AS FromAirport,
                            arr.IATACode AS ToAirport,
                            a.Name AS AircraftName
                        FROM Schedules s
                        JOIN Routes r ON s.RouteID = r.RouteID
                        JOIN Airports dep ON r.DepartureAirportID = dep.AirportID
                        JOIN Airports arr ON r.ArrivalAirportID = arr.AirportID
                        JOIN Aircrafts a ON s.AircraftID = a.AircraftID
                        WHERE s.ScheduleID = @ScheduleID";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@ScheduleID", scheduleId);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                FromCountryTextBlock.Text = reader["FromAirport"].ToString();
                                ToCountryTextBlock.Text = reader["ToAirport"].ToString();
                                AircraftNameTextBlock.Text = reader["AircraftName"].ToString();

                                FlightDatePicker.SelectedDate = Convert.ToDateTime(reader["Date"]);

                                TimeSpan time = (TimeSpan)reader["Time"];
                                TimeTextBox.Text = time.ToString(@"hh\:mm");

                                EconomyPriceTextBox.Text = reader["EconomyPrice"].ToString();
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

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            if (FlightDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(TimeTextBox.Text))
            {
                MessageBox.Show("Введите время!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(EconomyPriceTextBox.Text))
            {
                MessageBox.Show("Введите цену!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            TimeSpan newTime;
            if (!TimeSpan.TryParse(TimeTextBox.Text, out newTime))
            {
                MessageBox.Show("Неверный формат времени! Используйте HH:MM", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal newEconomyPrice;
            if (!decimal.TryParse(EconomyPriceTextBox.Text, out newEconomyPrice))
            {
                MessageBox.Show("Неверный формат цены!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    decimal businessPrice = Math.Floor(newEconomyPrice * 1.35m);
                    decimal firstPrice = Math.Floor(businessPrice * 1.30m);

                    string query = @"
                        UPDATE Schedules 
                        SET Date = @Date, 
                            Time = @Time, 
                            EconomyPrice = @EconomyPrice,
                            BusinessPrice = @BusinessPrice,
                            FirstPrice = @FirstPrice
                        WHERE ScheduleID = @ScheduleID";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Date", FlightDatePicker.SelectedDate.Value);
                        cmd.Parameters.AddWithValue("@Time", newTime);
                        cmd.Parameters.AddWithValue("@EconomyPrice", newEconomyPrice);
                        cmd.Parameters.AddWithValue("@BusinessPrice", businessPrice);
                        cmd.Parameters.AddWithValue("@FirstPrice", firstPrice);
                        cmd.Parameters.AddWithValue("@ScheduleID", scheduleId);

                        cmd.ExecuteNonQuery();
                    }
                }

                FlightSchedule flightSchedule = new FlightSchedule(currentUserId);
                flightSchedule.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            FlightSchedule flightSchedule = new FlightSchedule(currentUserId);
            flightSchedule.Show();
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            FlightSchedule flightSchedule = new FlightSchedule(currentUserId);
            flightSchedule.Show();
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