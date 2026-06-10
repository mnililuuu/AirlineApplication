using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class FlightSearch : Window
    {
        private string? connectionString;
        private int currentUserId;

        public FlightSearch(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            LoadAirports();
            LoadCabinTypes();

            OneWayRadioButton.IsChecked = true;
            ReturnDatePicker.IsEnabled = false;
            ReturnCheckBox.IsEnabled = false;
            DataGridReturnFlight.Visibility = Visibility.Collapsed;

            ReturnRadioButton.Checked += ReturnRadioButton_Checked;
            OneWayRadioButton.Checked += OneWayRadioButton_Checked;
        }

        private void LoadAirports()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT IATACode FROM Airports ORDER BY IATACode";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        FromCountryComboBox.Items.Clear();
                        ToCountryComboBox.Items.Clear();

                        while (reader.Read())
                        {
                            FromCountryComboBox.Items.Add(reader["IATACode"].ToString());
                            ToCountryComboBox.Items.Add(reader["IATACode"].ToString());
                        }
                    }
                }

                if (FromCountryComboBox.Items.Count > 0) FromCountryComboBox.SelectedIndex = 0;
                if (ToCountryComboBox.Items.Count > 0) ToCountryComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки аэропортов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadCabinTypes()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT CabinTypeID, Name FROM CabinTypes ORDER BY CabinTypeID";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        CabinTypeComboBox.Items.Clear();

                        while (reader.Read())
                        {
                            ComboBoxItem item = new ComboBoxItem();
                            item.Content = reader["Name"].ToString();
                            item.Tag = reader["CabinTypeID"];
                            CabinTypeComboBox.Items.Add(item);
                        }
                    }
                }

                if (CabinTypeComboBox.Items.Count > 0) CabinTypeComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов кабин: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ReturnRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            ReturnDatePicker.IsEnabled = true;
            ReturnCheckBox.IsEnabled = true;
            DataGridReturnFlight.Visibility = Visibility.Visible;
        }

        private void OneWayRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            ReturnDatePicker.IsEnabled = false;
            ReturnCheckBox.IsEnabled = false;
            DataGridReturnFlight.Visibility = Visibility.Collapsed;
            ReturnDatePicker.SelectedDate = null;
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            SearchFlights();
        }

        private void SearchFlights()
        {
            string fromAirport = FromCountryComboBox.SelectedItem?.ToString();
            string toAirport = ToCountryComboBox.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(fromAirport) || string.IsNullOrEmpty(toAirport))
            {
                MessageBox.Show("Выберите аэропорт отправления и прибытия!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (fromAirport == toAirport)
            {
                MessageBox.Show("Аэропорт отправления и прибытия не могут совпадать!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (OutboundDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату вылета!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (ReturnRadioButton.IsChecked == true && ReturnDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату возврата!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (ReturnRadioButton.IsChecked == true && ReturnDatePicker.SelectedDate <= OutboundDatePicker.SelectedDate)
            {
                MessageBox.Show("Дата возврата должна быть позже даты вылета!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            LoadFlights(fromAirport, toAirport, OutboundDatePicker.SelectedDate.Value, OutboundCheckBox.IsChecked == true, "Outbound");

            if (ReturnRadioButton.IsChecked == true)
            {
                LoadFlights(toAirport, fromAirport, ReturnDatePicker.SelectedDate.Value, ReturnCheckBox.IsChecked == true, "Return");
            }
        }

        private void LoadFlights(string from, string to, DateTime date, bool includeAdjacentDays, string direction)
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                if (string.IsNullOrEmpty(connectionString))
                {
                    MessageBox.Show("Строка подключения не найдена!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int cabinTypeId = GetSelectedCabinTypeId();

                string dateCondition;
                var parameters = new List<SqlParameter>();

                if (includeAdjacentDays)
                {
                    DateTime startDate = date.AddDays(-3);
                    DateTime endDate = date.AddDays(3);
                    dateCondition = "s.Date BETWEEN @StartDate AND @EndDate";
                    parameters.Add(new SqlParameter("@StartDate", startDate));
                    parameters.Add(new SqlParameter("@EndDate", endDate));
                }
                else
                {
                    dateCondition = "s.Date = @Date";
                    parameters.Add(new SqlParameter("@Date", date));
                }

                string query = $@"
                    SELECT 
                        @From AS [From],
                        @To AS [To],
                        FORMAT(s.Date, 'dd/MM/yyyy') AS [Date],
                        FORMAT(s.Time, 'hh\:mm') AS [Time],
                        CAST(s.FlightNumber AS VARCHAR(10)) AS [FlightNumbers],
                        CAST(CASE @CabinTypeID
                            WHEN 1 THEN s.EconomyPrice
                            WHEN 2 THEN s.BusinessPrice
                            WHEN 3 THEN s.FirstPrice
                        END AS VARCHAR(20)) AS [CabinPrice],
                        '0' AS [Stops]
                    FROM Schedules s
                    JOIN Routes r ON s.RouteID = r.RouteID
                    JOIN Airports dep ON r.DepartureAirportID = dep.AirportID
                    JOIN Airports arr ON r.ArrivalAirportID = arr.AirportID
                    WHERE dep.IATACode = @From 
                        AND arr.IATACode = @To 
                        AND {dateCondition}
                        AND s.Confirmed = 1
                    ORDER BY s.Date, s.Time";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@From", from);
                        cmd.Parameters.AddWithValue("@To", to);
                        cmd.Parameters.AddWithValue("@CabinTypeID", cabinTypeId);

                        foreach (var param in parameters)
                        {
                            cmd.Parameters.Add(param);
                        }

                        SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                        DataTable flightsTable = new DataTable();
                        adapter.Fill(flightsTable);

                        if (direction == "Outbound")
                        {
                            DataGridOutboundFlight.ItemsSource = null;
                            DataGridOutboundFlight.ItemsSource = flightsTable.DefaultView;

                            if (flightsTable.Rows.Count == 0)
                            {
                                MessageBox.Show($"Нет рейсов из {from} в {to} на выбранные даты!", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                        else
                        {
                            DataGridReturnFlight.ItemsSource = null;
                            DataGridReturnFlight.ItemsSource = flightsTable.DefaultView;

                            if (flightsTable.Rows.Count == 0)
                            {
                                MessageBox.Show($"Нет обратных рейсов из {from} в {to} на выбранные даты!",
                                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска рейсов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int GetSelectedCabinTypeId()
        {
            if (CabinTypeComboBox.SelectedItem != null)
            {
                ComboBoxItem item = (ComboBoxItem)CabinTypeComboBox.SelectedItem;
                return Convert.ToInt32(item.Tag);
            }
            return 1; 
        }

        private void BookFlightButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridOutboundFlight.SelectedItem == null)
            {
                MessageBox.Show("Выберите рейс туда!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int passengers = 1;
            if (!string.IsNullOrWhiteSpace(PassengersTextBox.Text))
            {
                int.TryParse(PassengersTextBox.Text, out passengers);
            }

            if (passengers < 1) passengers = 1;

            DataRowView selectedOutbound = (DataRowView)DataGridOutboundFlight.SelectedItem;
            string outboundFlightNumbers = selectedOutbound["FlightNumbers"].ToString();
            DateTime outboundDate = DateTime.ParseExact(selectedOutbound["Date"].ToString(), "dd/MM/yyyy", null);

            ComboBoxItem selectedCabin = (ComboBoxItem)CabinTypeComboBox.SelectedItem;
            string cabinTypeName = selectedCabin.Content.ToString();

            string returnFlightNumbers = "";
            DateTime returnDate = DateTime.MinValue;

            if (ReturnRadioButton.IsChecked == true && DataGridReturnFlight.SelectedItem != null)
            {
                DataRowView selectedReturn = (DataRowView)DataGridReturnFlight.SelectedItem;
                returnFlightNumbers = selectedReturn["FlightNumbers"].ToString();
                returnDate = DateTime.ParseExact(selectedReturn["Date"].ToString(), "dd/MM/yyyy", null);
            }

            BookingConfirmation bookingConf = new BookingConfirmation(currentUserId, outboundFlightNumbers, outboundDate,
                                       passengers, returnFlightNumbers, returnDate, cabinTypeName);
            bookingConf.Show();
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