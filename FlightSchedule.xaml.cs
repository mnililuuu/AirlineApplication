using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Windows;
using System.Windows.Controls;
using System;
using System.Data;
using System.Windows.Media;

namespace AirlineApplication
{
    public partial class FlightSchedule : Window
    {
        private string? connectionString;
        private DataTable flightsTable;
        private int currentUserId;

        public FlightSchedule(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            flightsTable = new DataTable();

            DataGridFlightSchedule.LoadingRow += DataGridFlightSchedule_LoadingRow;

            LoadAirports();
            LoadFlights();

            FlightNumberTextBox.GotFocus += RemovePLaceholderFlightNumber;
            FlightNumberTextBox.LostFocus += AddPlaceholderFlightNumber;
        }

        private void RemovePLaceholderFlightNumber(object sender, RoutedEventArgs e)
        {
            if (FlightNumberTextBox.Text == "[xxxx]")
                FlightNumberTextBox.Text = "";
        }

        private void AddPlaceholderFlightNumber(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FlightNumberTextBox.Text))
                FlightNumberTextBox.Text = "[xxxx]";
        }

        private void LoadAirports()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT AirportID, IATACode FROM Airports ORDER BY IATACode";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        FromCountryComboBox.Items.Clear();
                        ToCountryComboBox.Items.Clear();

                        FromCountryComboBox.Items.Add("All airports");
                        ToCountryComboBox.Items.Add("All airports");

                        while (reader.Read())
                        {
                            FromCountryComboBox.Items.Add(reader["IATACode"].ToString());
                            ToCountryComboBox.Items.Add(reader["IATACode"].ToString());
                        }
                    }
                }

                FromCountryComboBox.SelectedIndex = 0;
                ToCountryComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки аэропортов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFlights()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;
                string fromAirport = FromCountryComboBox.SelectedItem?.ToString();
                string toAirport = ToCountryComboBox.SelectedItem?.ToString();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                SELECT 
                    s.ScheduleID AS ID,
                    s.Date,
                    CONVERT(VARCHAR(5), s.Time, 108) AS Time,
                    dep.IATACode AS FromAirport,
                    arr.IATACode AS ToAirport,
                    s.FlightNumber AS FlightNumber,
                    a.Name AS Aircraft,
                    s.EconomyPrice,
                    s.BusinessPrice,
                    s.FirstPrice,
                    s.Confirmed,
                    CASE WHEN s.Confirmed = 1 THEN 'Confirmed' ELSE 'Cancelled' END AS Status
                FROM Schedules s
                JOIN Routes r ON s.RouteID = r.RouteID
                JOIN Airports dep ON r.DepartureAirportID = dep.AirportID
                JOIN Airports arr ON r.ArrivalAirportID = arr.AirportID
                JOIN Aircrafts a ON s.AircraftID = a.AircraftID
                WHERE 1=1";

                    var conditions = new System.Collections.Generic.List<string>();
                    var parameters = new System.Collections.Generic.List<SqlParameter>();

                    if (fromAirport != "All airports" && !string.IsNullOrEmpty(fromAirport))
                    {
                        conditions.Add("dep.IATACode = @FromAirport");
                        parameters.Add(new SqlParameter("@FromAirport", fromAirport));
                    }

                    if (toAirport != "All airports" && !string.IsNullOrEmpty(toAirport))
                    {
                        conditions.Add("arr.IATACode = @ToAirport");
                        parameters.Add(new SqlParameter("@ToAirport", toAirport));
                    }

                    if (OutboundDatePicker.SelectedDate != null)
                    {
                        conditions.Add("s.Date = @Date");
                        parameters.Add(new SqlParameter("@Date", OutboundDatePicker.SelectedDate.Value));
                    }

                    if (!string.IsNullOrEmpty(FlightNumberTextBox.Text) &&
                        FlightNumberTextBox.Text != "[xxxx]" &&
                        FlightNumberTextBox.Text != "")
                    {
                        conditions.Add("s.FlightNumber = @FlightNumber");
                        parameters.Add(new SqlParameter("@FlightNumber", FlightNumberTextBox.Text));
                    }

                    if (conditions.Count > 0)
                    {
                        query += " AND " + string.Join(" AND ", conditions);
                    }

                    int sortIndex = SortFilterComboBox.SelectedIndex;
                    switch (sortIndex)
                    {
                        case 0: 
                            query += " ORDER BY s.Date, s.Time";
                            break;
                        case 1:
                            query += " ORDER BY s.EconomyPrice";
                            break;
                        case 2: 
                            query += " ORDER BY s.Confirmed, s.Date, s.Time";
                            break;
                        default:
                            query += " ORDER BY s.Date, s.Time";
                            break;
                    }

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.Add(param);
                        }

                        SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                        flightsTable.Clear();
                        adapter.Fill(flightsTable);
                    }
                }

                DataGridFlightSchedule.ItemsSource = null;
                DataGridFlightSchedule.ItemsSource = flightsTable.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки рейсов: {ex.Message}\n\n{ex.StackTrace}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DataGridFlightSchedule_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            DataRowView rowView = e.Row.Item as DataRowView;
            if (rowView != null)
            {
                bool isConfirmed = Convert.ToBoolean(rowView["Confirmed"]);
                if (!isConfirmed)
                {
                    e.Row.Background = new SolidColorBrush(Colors.LightCoral);
                }
                else
                {
                    e.Row.Background = null;  
                }
            }
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            LoadFlights();
        }

        private void CancelFlightButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridFlightSchedule.SelectedItem == null)
            {
                MessageBox.Show("Выберите рейс!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)DataGridFlightSchedule.SelectedItem;
            int scheduleId = Convert.ToInt32(selectedRow["ID"]);
            bool currentConfirmed = Convert.ToBoolean(selectedRow["Confirmed"]);

            string newStatus = currentConfirmed ? "отменить" : "подтвердить";
            MessageBoxResult result = MessageBox.Show($"Вы хотите {newStatus} этот рейс?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        string query = "UPDATE Schedules SET Confirmed = @Confirmed WHERE ScheduleID = @ScheduleID";

                        using (SqlCommand cmd = new SqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@Confirmed", !currentConfirmed);
                            cmd.Parameters.AddWithValue("@ScheduleID", scheduleId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadFlights();
                    MessageBox.Show($"Рейс успешно {newStatus}!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void EditScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridFlightSchedule.SelectedItem == null)
            {
                MessageBox.Show("Выберите рейс для редактирования!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)DataGridFlightSchedule.SelectedItem;
            int scheduleId = Convert.ToInt32(selectedRow["ID"]);

            EditSchedule editSchedule = new EditSchedule(scheduleId, currentUserId);
            editSchedule.Show();
            this.Close();
        }

        private void ImportChangesButton_Click(object sender, RoutedEventArgs e)
        {
            FlightScheduleChanges changes = new FlightScheduleChanges(currentUserId);
            changes.Show();
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            UserPanel userPanel = new UserPanel(currentUserId);
            userPanel.Show();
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