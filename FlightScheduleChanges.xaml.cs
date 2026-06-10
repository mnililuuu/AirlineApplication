using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.IO;
using System.Windows;

namespace AirlineApplication
{
    public partial class FlightScheduleChanges : Window
    {
        private string? connectionString;
        private int currentUserId;

        public FlightScheduleChanges(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;
        }

        private void AddFileButton_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog();
            openFileDialog.Title = "Выберите файл с изменениями расписания";
            openFileDialog.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*";

            if (openFileDialog.ShowDialog() == true)
            {
                TextFileTextBox.Text = openFileDialog.FileName;
            }
        }

        private void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(TextFileTextBox.Text))
            {
                MessageBox.Show("Сначала выберите файл!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!File.Exists(TextFileTextBox.Text))
            {
                MessageBox.Show("Файл не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int success = 0;
            int errors = 0;

            try
            {
                string[] lines = File.ReadAllLines(TextFileTextBox.Text);

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    foreach (string line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        string[] parts = line.Split(',');
                        if (parts.Length < 8)
                        {
                            errors++;
                            continue;
                        }

                        try
                        {
                            string action = parts[0].Trim().ToUpper();
                            DateTime date = DateTime.Parse(parts[1].Trim());
                            TimeSpan time = TimeSpan.Parse(parts[2].Trim());
                            string flightNumber = parts[3].Trim();
                            string fromAirport = parts[4].Trim();
                            string toAirport = parts[5].Trim();
                            decimal price = Convert.ToDecimal(parts[7].Trim());

                            int fromId = GetAirportId(conn, fromAirport);
                            int toId = GetAirportId(conn, toAirport);

                            if (fromId == 0 || toId == 0)
                            {
                                errors++;
                                continue;
                            }

                            int routeId = GetOrCreateRoute(conn, fromId, toId);

                            bool exists = ScheduleExists(conn, flightNumber, date);

                            if (action == "ADD" && !exists)
                            {
                                string insertQuery = @"
                                    INSERT INTO Schedules (RouteID, Date, Time, FlightNumber, AircraftID, 
                                                          EconomyPrice, BusinessPrice, FirstPrice, Confirmed)
                                    VALUES (@RouteID, @Date, @Time, @Flight, 1, @Price, @Price, @Price, 1)";

                                using (SqlCommand insert = new SqlCommand(insertQuery, conn))
                                {
                                    insert.Parameters.AddWithValue("@RouteID", routeId);
                                    insert.Parameters.AddWithValue("@Date", date);
                                    insert.Parameters.AddWithValue("@Time", time);
                                    insert.Parameters.AddWithValue("@Flight", flightNumber);
                                    insert.Parameters.AddWithValue("@Price", price);
                                    insert.ExecuteNonQuery();
                                    success++;
                                }
                            }
                            else if (action == "EDIT" && exists)
                            {
                                string updateQuery = @"
                                    UPDATE Schedules 
                                    SET Time = @Time, EconomyPrice = @Price, BusinessPrice = @Price, FirstPrice = @Price
                                    WHERE FlightNumber = @Flight AND Date = @Date";

                                using (SqlCommand update = new SqlCommand(updateQuery, conn))
                                {
                                    update.Parameters.AddWithValue("@Time", time);
                                    update.Parameters.AddWithValue("@Price", price);
                                    update.Parameters.AddWithValue("@Flight", flightNumber);
                                    update.Parameters.AddWithValue("@Date", date);
                                    update.ExecuteNonQuery();
                                    success++;
                                }
                            }
                            else
                            {
                                errors++;
                            }
                        }
                        catch
                        {
                            errors++;
                        }
                    }
                }

                ChangesTextBlock.Text = success.ToString();
                DuolicateRecordsTextBlock.Text = errors.ToString();
                MissingRecordsTextBlock.Text = "0";

                MessageBox.Show($"Импорт завершен!\n✓ Успешно: {success}\n✗ Ошибок: {errors}",
                    "Результат", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int GetAirportId(SqlConnection conn, string iataCode)
        {
            string query = "SELECT AirportID FROM Airports WHERE IATACode = @Code";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Code", iataCode);
                object result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : 0;
            }
        }

        private int GetOrCreateRoute(SqlConnection conn, int fromId, int toId)
        {
            string selectQuery = "SELECT RouteID FROM Routes WHERE DepartureAirportID = @From AND ArrivalAirportID = @To";
            using (SqlCommand cmd = new SqlCommand(selectQuery, conn))
            {
                cmd.Parameters.AddWithValue("@From", fromId);
                cmd.Parameters.AddWithValue("@To", toId);
                object result = cmd.ExecuteScalar();
                if (result != null)
                    return Convert.ToInt32(result);
            }

            string insertQuery = "INSERT INTO Routes (DepartureAirportID, ArrivalAirportID) OUTPUT INSERTED.RouteID VALUES (@From, @To)";
            using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
            {
                cmd.Parameters.AddWithValue("@From", fromId);
                cmd.Parameters.AddWithValue("@To", toId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private bool ScheduleExists(SqlConnection conn, string flightNumber, DateTime date)
        {
            string query = "SELECT COUNT(*) FROM Schedules WHERE FlightNumber = @Flight AND Date = @Date";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Flight", flightNumber);
                cmd.Parameters.AddWithValue("@Date", date);
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            FlightSchedule flightSchedule = new FlightSchedule(currentUserId);
            flightSchedule.Show();
            this.Close();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Authorization authorization = new Authorization();
            authorization.Show();
            this.Close();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
            Application.Current.Shutdown();
        }
    }
}