using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class BillingConfirmation : Window
    {
        private string? connectionString;
        private int currentUserId;
        private string outboundFlightNumbers;
        private DateTime outboundDate;
        private string returnFlightNumbers;
        private DateTime returnDate;
        private DataTable passengerTable;
        private string cabinTypeName;
        private decimal totalAmount;

        public BillingConfirmation(int userId, string outboundFlights, DateTime outbound,
                                   string returnFlights, DateTime returnDt,
                                   DataTable passengers, string cabinType)
        {
            InitializeComponent();
            currentUserId = userId;
            outboundFlightNumbers = outboundFlights;
            outboundDate = outbound;
            returnFlightNumbers = returnFlights;
            returnDate = returnDt;
            passengerTable = passengers;
            cabinTypeName = cabinType;

            CalculateTotalAmount();
            TotalAmountTextBlock.Text = $"${totalAmount:N0}";
            CreditCardRadioButton.IsChecked = true;
        }

        private void CalculateTotalAmount()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;
                
                decimal outboundPrice = GetFlightPrice(outboundFlightNumbers, outboundDate);
                totalAmount = outboundPrice * passengerTable.Rows.Count;

                if (!string.IsNullOrEmpty(returnFlightNumbers) && returnDate != DateTime.MinValue)
                {
                    decimal returnPrice = GetFlightPrice(returnFlightNumbers, returnDate);
                    totalAmount += returnPrice * passengerTable.Rows.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка расчета суммы: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private decimal GetFlightPrice(string flightNumber, DateTime date)
        {
            int cabinTypeId = GetCabinTypeId();

            string query = @"
                SELECT 
                    CASE @CabinTypeID
                        WHEN 1 THEN s.EconomyPrice
                        WHEN 2 THEN s.BusinessPrice
                        WHEN 3 THEN s.FirstPrice
                    END AS Price
                FROM Schedules s
                WHERE s.FlightNumber = @FlightNumber AND s.Date = @Date AND s.Confirmed = 1";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@FlightNumber", Convert.ToInt32(flightNumber));
                    cmd.Parameters.AddWithValue("@Date", date);
                    cmd.Parameters.AddWithValue("@CabinTypeID", cabinTypeId);

                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        return Convert.ToDecimal(result);
                }
            }
            return 0;
        }

        private int GetCabinTypeId()
        {
            switch (cabinTypeName.ToLower())
            {
                case "economy": return 1;
                case "business": return 2;
                case "first class": return 3;
                case "first": return 3;
                default: return 1;
            }
        }

        private bool CheckAvailableSeats(int scheduleId, int requiredSeats)
        {
            string query = "SELECT COUNT(*) FROM Tickets WHERE ScheduleID = @ScheduleID";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ScheduleID", scheduleId);
                    int soldTickets = (int)cmd.ExecuteScalar();
                    
                    // Максимальная вместимость - 150 мест (можно уточнить из Aircrafts)
                    int maxSeats = 150;
                    return (maxSeats - soldTickets) >= requiredSeats;
                }
            }
        }

        private string GenerateBookingReference()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            Random random = new Random();
            
            for (int attempt = 0; attempt < 10; attempt++)
            {
                char[] result = new char[6];
                for (int i = 0; i < 6; i++)
                {
                    result[i] = chars[random.Next(chars.Length)];
                }
                string bookingRef = new string(result);

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM Tickets WHERE BookingReference = @BookingRef";
                    using (SqlCommand cmd = new SqlCommand(checkQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingRef", bookingRef);
                        int count = (int)cmd.ExecuteScalar();
                        if (count == 0)
                            return bookingRef;
                    }
                }
            }
            
            return Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
        }

        private void IssueTicketsButton_Click(object sender, RoutedEventArgs e)
        {
            string paymentMethod = "";
            if (CreditCardRadioButton.IsChecked == true)
                paymentMethod = "Credit Card";
            else if (CashRadioButton.IsChecked == true)
                paymentMethod = "Cash";
            else if (VaucherRadioButton.IsChecked == true)
                paymentMethod = "Vaucher";
            else
            {
                MessageBox.Show("Выберите способ оплаты!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;
                
                int outboundScheduleId = GetScheduleId(outboundFlightNumbers, outboundDate);
                
                if (!CheckAvailableSeats(outboundScheduleId, passengerTable.Rows.Count))
                {
                    MessageBox.Show($"Недостаточно мест на рейс {outboundFlightNumbers} на {outboundDate:dd/MM/yyyy}!",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int returnScheduleId = -1;
                if (!string.IsNullOrEmpty(returnFlightNumbers) && returnDate != DateTime.MinValue)
                {
                    returnScheduleId = GetScheduleId(returnFlightNumbers, returnDate);
                    
                    if (!CheckAvailableSeats(returnScheduleId, passengerTable.Rows.Count))
                    {
                        MessageBox.Show($"Недостаточно мест на рейс {returnFlightNumbers} на {returnDate:dd/MM/yyyy}!",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                string bookingReference = GenerateBookingReference();
                int cabinTypeId = GetCabinTypeId();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    SqlTransaction transaction = connection.BeginTransaction();

                    try
                    {
                        foreach (DataRow passenger in passengerTable.Rows)
                        {
                            // Исходящий рейс
                            CreateTicket(connection, transaction, currentUserId, outboundScheduleId, cabinTypeId,
                                        passenger["Firstname"].ToString(),
                                        passenger["Lastname"].ToString(),
                                        passenger["Phone"].ToString(),
                                        passenger["PassportNumber"].ToString(),
                                        GetCountryId(passenger["PassportCountry"].ToString()),
                                        bookingReference);

                            // Обратный рейс (если есть)
                            if (returnScheduleId != -1)
                            {
                                CreateTicket(connection, transaction, currentUserId, returnScheduleId, cabinTypeId,
                                            passenger["Firstname"].ToString(),
                                            passenger["Lastname"].ToString(),
                                            passenger["Phone"].ToString(),
                                            passenger["PassportNumber"].ToString(),
                                            GetCountryId(passenger["PassportCountry"].ToString()),
                                            bookingReference);
                            }
                        }

                        transaction.Commit();

                        MessageBox.Show($"Билеты успешно выпущены!\n\n" +
                            $"Номер бронирования: {bookingReference}\n" +
                            $"Количество пассажиров: {passengerTable.Rows.Count}\n" +
                            $"Общая сумма: ${totalAmount:N0}\n" +
                            $"Способ оплаты: {paymentMethod}",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                        UserPanel userPanel = new UserPanel(currentUserId);
                        userPanel.Show();
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Ошибка при сохранении билетов: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int GetScheduleId(string flightNumber, DateTime date)
        {
            string query = "SELECT ScheduleID FROM Schedules WHERE FlightNumber = @FlightNumber AND Date = @Date AND Confirmed = 1";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@FlightNumber", Convert.ToInt32(flightNumber));
                    cmd.Parameters.AddWithValue("@Date", date);
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        private int GetCountryId(string countryName)
        {
            // ВНИМАНИЕ: проверьте точное имя колонки в таблице Countries
            // Возможные варианты: CountryID, ID, CountryId
            string query = "SELECT CountryID FROM Countries WHERE Name = @Name";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", countryName);
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        return Convert.ToInt32(result);
                    return 1;
                }
            }
        }

        private void CreateTicket(SqlConnection connection, SqlTransaction transaction, int userId, int scheduleId,
                                  int cabinTypeId, string firstname, string lastname, string phone,
                                  string passportNumber, int passportCountryId, string bookingReference)
        {
            // БЕЗ TicketID - предполагаем что это IDENTITY колонка
            string query = @"
                INSERT INTO Tickets (UserID, ScheduleID, CabinTypeID, Firstname, Lastname, 
                                     Email, Phone, PassportNumber, PassportCountryID, BookingReference, Confirmed)
                VALUES (@UserID, @ScheduleID, @CabinTypeID, @Firstname, @Lastname, 
                        @Email, @Phone, @PassportNumber, @PassportCountryID, @BookingReference, 1)";

            using (SqlCommand cmd = new SqlCommand(query, connection, transaction))
            {
                cmd.Parameters.AddWithValue("@UserID", userId);
                cmd.Parameters.AddWithValue("@ScheduleID", scheduleId);
                cmd.Parameters.AddWithValue("@CabinTypeID", cabinTypeId);
                cmd.Parameters.AddWithValue("@Firstname", firstname);
                cmd.Parameters.AddWithValue("@Lastname", lastname);
                cmd.Parameters.AddWithValue("@Email", DBNull.Value);
                cmd.Parameters.AddWithValue("@Phone", phone);
                cmd.Parameters.AddWithValue("@PassportNumber", passportNumber);
                cmd.Parameters.AddWithValue("@PassportCountryID", passportCountryId);
                cmd.Parameters.AddWithValue("@BookingReference", bookingReference);
                cmd.ExecuteNonQuery();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            BookingConfirmation booking = new BookingConfirmation(currentUserId, outboundFlightNumbers, outboundDate,
                                                                  passengerTable.Rows.Count, returnFlightNumbers, returnDate, cabinTypeName);
            booking.Show();
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BookingConfirmation booking = new BookingConfirmation(currentUserId, outboundFlightNumbers, outboundDate,
                                                                  passengerTable.Rows.Count, returnFlightNumbers, returnDate, cabinTypeName);
            booking.Show();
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