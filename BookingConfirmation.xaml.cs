using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class BookingConfirmation : Window
    {
        private string? connectionString;
        private int currentUserId;
        private string outboundFlightNumbers;
        private DateTime outboundDate;
        private string returnFlightNumbers;
        private DateTime returnDate;
        private int passengersCount;
        private bool isReturn;
        private string cabinTypeName;
        private DataTable passengerTable;

        public BookingConfirmation(int userId, string outboundFlights, DateTime outbound,
                                   int passengers, string returnFlights, DateTime returnDt,
                                   string cabinType)
        {
            InitializeComponent();
            currentUserId = userId;
            outboundFlightNumbers = outboundFlights;
            outboundDate = outbound;
            passengersCount = passengers;
            returnFlightNumbers = returnFlights;
            returnDate = returnDt;
            cabinTypeName = cabinType;
            isReturn = !string.IsNullOrEmpty(returnFlights) && returnDt != DateTime.MinValue;

            passengerTable = new DataTable();
            InitializePassengerTable();
            LoadCountries();
            LoadFlightDetails();

            CabinTypeTextBlock.Text = cabinTypeName;
            if (isReturn)
            {
                CabinTypeReturnTextBlock.Text = cabinTypeName;
            }
            else
            {
                ReturnFlightBorder.Visibility = Visibility.Collapsed;
                ReturnFlightTextBlock.Visibility = Visibility.Collapsed;
            }

            FirstnameTextBox.GotFocus += RemovePlaceholderFirstname;
            FirstnameTextBox.LostFocus += AddPlaceholderFirstname;

            LastnameTextBox.GotFocus += RemovePlaceholderLastname;
            LastnameTextBox.LostFocus += AddPlaceholderLastname;

            PassportNumberTextBox.GotFocus += RemovePlaceholderPassportNumber;
            PassportNumberTextBox.LostFocus += AddPlaceholderPassportNumber;

            PhoneTextBox.GotFocus += RemovePlaceholderPhone;
            PhoneTextBox.LostFocus += AddPlaceholderPhone;
        }

        private void RemovePlaceholderFirstname(object sender, RoutedEventArgs e)
        {
            if (FirstnameTextBox.Text == "[Enter name]")
                FirstnameTextBox.Text = "";
        }

        private void AddPlaceholderFirstname(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FirstnameTextBox.Text))
                FirstnameTextBox.Text = "[Enter name]";
        }

        private void RemovePlaceholderLastname(object sender, RoutedEventArgs e)
        {
            if (LastnameTextBox.Text == "[Enter lastname]")
                LastnameTextBox.Text = "";
        }

        private void AddPlaceholderLastname(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LastnameTextBox.Text))
                LastnameTextBox.Text = "[Enter lastname]";
        }

        private void RemovePlaceholderPassportNumber(object sender, RoutedEventArgs e)
        {
            if (PassportNumberTextBox.Text == "[xxxxxxxxx]")
                PassportNumberTextBox.Text = "";
        }

        private void AddPlaceholderPassportNumber(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PassportNumberTextBox.Text))
                PassportNumberTextBox.Text = "[xxxxxxxxx]";
        }

        private void RemovePlaceholderPhone(object sender, RoutedEventArgs e)
        {
            if (PhoneTextBox.Text == "[xxx-xxx-xxxxx]")
                PhoneTextBox.Text = "";
        }

        private void AddPlaceholderPhone(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PhoneTextBox.Text))
                PhoneTextBox.Text = "[xxx-xxx-xxxxx]";
        }

        private bool IsOnlyLetters(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;

            foreach (char c in text)
            {
                if (!char.IsLetter(c))
                {
                    return false;
                }
            }
            return true;
        }

        private bool IsValidPassport(string passport)
        {
            if (string.IsNullOrWhiteSpace(passport))
                return false;

            foreach (char c in passport)
            {
                if (!char.IsLetterOrDigit(c))
                    return false;
            }
            return true;
        }

        private bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return false;

            foreach (char c in phone)
            {
                if (!char.IsDigit(c) && c != '+' && c != '-' && c != '(' && c != ')' && c != ' ')
                    return false;
            }
            return true;
        }

        private void InitializePassengerTable()
        {
            passengerTable.Columns.Add("Firstname", typeof(string));
            passengerTable.Columns.Add("Lastname", typeof(string));
            passengerTable.Columns.Add("Birthdate", typeof(string));
            passengerTable.Columns.Add("PassportNumber", typeof(string));
            passengerTable.Columns.Add("PassportCountry", typeof(string));
            passengerTable.Columns.Add("Phone", typeof(string));

            DataGridPassengerList.ItemsSource = passengerTable.DefaultView;
        }

        private void LoadCountries()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT CountryID, Name FROM Countries ORDER BY Name";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        PassportCountryComboBox.Items.Clear();

                        while (reader.Read())
                        {
                            ComboBoxItem item = new ComboBoxItem();
                            item.Content = reader["Name"].ToString();
                            item.Tag = reader["CountryID"];
                            PassportCountryComboBox.Items.Add(item);
                        }
                    }
                }

                if (PassportCountryComboBox.Items.Count > 0)
                    PassportCountryComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки стран: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFlightDetails()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                LoadSingleFlight(outboundFlightNumbers, outboundDate,
                    FromCountryTextBlock, ToCountryTextBlock, DateTextBlock, FlightNumberTextBlock);

                if (isReturn)
                {
                    LoadSingleFlight(returnFlightNumbers, returnDate,
                        FromReturnCountryTextBlock, ToReturnCountryTextBlock, DateReturnTextBlock, FlightNumberReturnTextBlock);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки рейсов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSingleFlight(string flightNumber, DateTime date,
            TextBlock fromBlock, TextBlock toBlock, TextBlock dateBlock, TextBlock flightBlock)
        {
            string query = @"
                SELECT 
                    dep.IATACode AS FromAirport,
                    arr.IATACode AS ToAirport,
                    s.Date,
                    s.Time,
                    s.FlightNumber
                FROM Schedules s
                JOIN Routes r ON s.RouteID = r.RouteID
                JOIN Airports dep ON r.DepartureAirportID = dep.AirportID
                JOIN Airports arr ON r.ArrivalAirportID = arr.AirportID
                WHERE s.FlightNumber = @FlightNumber AND s.Date = @Date";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@FlightNumber", Convert.ToInt32(flightNumber));
                    cmd.Parameters.AddWithValue("@Date", date);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            fromBlock.Text = reader["FromAirport"].ToString();
                            toBlock.Text = reader["ToAirport"].ToString();
                            dateBlock.Text = Convert.ToDateTime(reader["Date"]).ToString("dd/MM/yyyy");
                            flightBlock.Text = flightNumber;
                        }
                    }
                }
            }
        }

        private void AddPassengerButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FirstnameTextBox.Text) || FirstnameTextBox.Text == "[Enter name]")
            {
                MessageBox.Show("Введите имя!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsOnlyLetters(FirstnameTextBox.Text.Trim()))
            {
                MessageBox.Show("Имя должно содержать только буквы!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(LastnameTextBox.Text) || LastnameTextBox.Text == "[Enter lastname]")
            {
                MessageBox.Show("Введите фамилию!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsOnlyLetters(LastnameTextBox.Text.Trim()))
            {
                MessageBox.Show("Фамилия должна содержать только буквы!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (BirthdateDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату рождения!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(PassportNumberTextBox.Text) || PassportNumberTextBox.Text == "[xxxxxxxxx]")
            {
                MessageBox.Show("Введите номер паспорта!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsValidPassport(PassportNumberTextBox.Text.Trim()))
            {
                MessageBox.Show("Номер паспорта должен содержать только цифры!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (PassportCountryComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите страну паспорта!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(PhoneTextBox.Text) || PhoneTextBox.Text == "[(___)___ __ __]")
            {
                MessageBox.Show("Введите номер телефона!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsValidPhone(PhoneTextBox.Text.Trim()))
            {
                MessageBox.Show("Номер телефона должен содержать только цифры и тире!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRow row = passengerTable.NewRow();
            row["Firstname"] = FirstnameTextBox.Text;
            row["Lastname"] = LastnameTextBox.Text;
            row["Birthdate"] = BirthdateDatePicker.SelectedDate.Value.ToString("dd/MM/yyyy");
            row["PassportNumber"] = PassportNumberTextBox.Text;

            ComboBoxItem selectedCountry = (ComboBoxItem)PassportCountryComboBox.SelectedItem;
            row["PassportCountry"] = selectedCountry.Content.ToString();
            row["Phone"] = PhoneTextBox.Text;

            passengerTable.Rows.Add(row);
            ClearPassengerFields();
        }

        private void RemovePassengerButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridPassengerList.SelectedItem == null)
            {
                MessageBox.Show("Выберите пассажира для удаления!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)DataGridPassengerList.SelectedItem;
            selectedRow.Delete();
        }

        private void ClearPassengerFields()
        {
            FirstnameTextBox.Text = "[Enter name]";
            LastnameTextBox.Text = "[Enter lastname]";
            BirthdateDatePicker.SelectedDate = null;
            PassportNumberTextBox.Text = "[xxxxxxxxx]";
            PhoneTextBox.Text = "[(___)___ __ __]";
            if (PassportCountryComboBox.Items.Count > 0)
                PassportCountryComboBox.SelectedIndex = 0;
        }

        private void ConfirmBookingButton_Click(object sender, RoutedEventArgs e)
        {
            if (passengerTable.Rows.Count == 0)
            {
                MessageBox.Show("Добавьте пассажира!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (passengerTable.Rows.Count != passengersCount)
            {
                MessageBox.Show($"Необходимо добавить {passengersCount} пассажира(ов)!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BillingConfirmation billing = new BillingConfirmation(currentUserId, outboundFlightNumbers, outboundDate,
                                                                   returnFlightNumbers, returnDate, passengerTable, cabinTypeName);
            billing.Show();
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            FlightSearch flightSearch = new FlightSearch(currentUserId);
            flightSearch.Show();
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