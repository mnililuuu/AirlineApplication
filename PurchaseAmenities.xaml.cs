using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.Windows;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class PurchaseAmenities : Window
    {
        private string? connectionString;
        private int currentUserId;
        private int selectedTicketId = -1;
        private decimal selectedItemsTotal = 0;

        public PurchaseAmenities(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

            LoadAmenitiesFromDB();

            BookingReferenceTextBox.GotFocus += RemovePlaceholderBookingReference;
            BookingReferenceTextBox.LostFocus += AddPlaceholderBookingReference;
        }

        private void RemovePlaceholderBookingReference(object sender, RoutedEventArgs e)
        {
            if (BookingReferenceTextBox.Text == "[xxxxxx]")
                BookingReferenceTextBox.Text = "";
        }

        private void AddPlaceholderBookingReference(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(BookingReferenceTextBox.Text))
                BookingReferenceTextBox.Text = "[xxxxxx]";
        }

        private void LoadAmenitiesFromDB()
        {
            try
            {
                Amenities.Children.Clear();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = "SELECT AmenityID, AmenityTitle, Price FROM Amenities ORDER BY AmenityTitle";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int amenityId = reader.GetInt32(0);
                            string name = reader.GetString(1);
                            decimal price = reader.GetDecimal(2);

                            CheckBox checkBox = new CheckBox
                            {
                                Content = $"{name} - ${price:F2}",
                                Tag = price, 
                                Margin = new Thickness(5),
                                FontFamily = (System.Windows.Media.FontFamily)FindResource("TeXGyreAdventorFont")
                            };

                            checkBox.Checked += AmenityCheckBox_Changed;
                            checkBox.Unchecked += AmenityCheckBox_Changed;

                            Amenities.Children.Add(checkBox);
                        }
                    }
                }

                if (Amenities.Children.Count == 0)
                {
                    Amenities.Children.Add(new TextBlock { Text = "Нет доступных услуг", Margin = new Thickness(5) });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки услуг: {ex.Message}");
                Amenities.Children.Add(new TextBlock { Text = "Ошибка загрузки услуг", Margin = new Thickness(5) });
            }
        }

        private void AmenityCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            selectedItemsTotal = 0;

            foreach (UIElement element in Amenities.Children)
            {
                if (element is CheckBox checkBox && checkBox.IsChecked == true)
                {
                    selectedItemsTotal += (decimal)checkBox.Tag;
                }
            }

            decimal duties = selectedItemsTotal * 0.05m;
            decimal total = selectedItemsTotal + duties;

            ItemsAmountTextBlock.Text = $"${selectedItemsTotal:F2}";
            DutiesTaxesTextBlock.Text = $"${duties:F2}";
            TotalAmountTextBlock.Text = $"${total:F2}";
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            string bookingRef = BookingReferenceTextBox.Text;

            if (string.IsNullOrEmpty(bookingRef) || bookingRef == "[xxxxxx]")
            {
                MessageBox.Show("Введите номер бронирования!");
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT DISTINCT 
                            t.TicketID,
                            s.FlightNumber, 
                            s.Date, 
                            dep.IATACode AS FromAirport, 
                            arr.IATACode AS ToAirport,
                            t.Firstname + ' ' + t.Lastname AS FullName,
                            t.PassportNumber,
                            ct.Name AS CabinType
                        FROM Tickets t
                        JOIN Schedules s ON t.ScheduleID = s.ScheduleID
                        JOIN Routes r ON s.RouteID = r.RouteID
                        JOIN Airports dep ON r.DepartureAirportID = dep.AirportID
                        JOIN Airports arr ON r.ArrivalAirportID = arr.AirportID
                        JOIN CabinTypes ct ON t.CabinTypeID = ct.CabinTypeID
                        WHERE t.BookingReference = @BookingRef";

                    FlightComboBox.Items.Clear();

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingRef", bookingRef);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int ticketId = reader.GetInt32(0);
                                string flightInfo = $"Flight {reader["FlightNumber"]} - {reader["FromAirport"]} to {reader["ToAirport"]} - {reader["Date"]:dd/MM/yyyy}";

                                ComboBoxItem item = new ComboBoxItem
                                {
                                    Content = flightInfo,
                                    Tag = ticketId
                                };
                                FlightComboBox.Items.Add(item);

                                if (FlightComboBox.Items.Count == 1)
                                {
                                    NameTextBox.Text = reader["FullName"].ToString();
                                    PassportTextBox.Text = reader["PassportNumber"].ToString();
                                    FlightClassTextBox.Text = reader["CabinType"].ToString();
                                }
                            }
                        }
                    }

                    if (FlightComboBox.Items.Count == 0)
                    {
                        MessageBox.Show("Бронирование не найдено!");
                    }
                    else
                    {
                        FlightComboBox.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void ShowAmenitiesButton_Click(object sender, RoutedEventArgs e)
        {
            if (FlightComboBox.SelectedItem == null)
            {
                MessageBox.Show("Сначала найдите бронирование и выберите рейс!");
                return;
            }

            var selectedItem = FlightComboBox.SelectedItem as ComboBoxItem;
            if (selectedItem != null && selectedItem.Tag is int ticketId)
            {
                selectedTicketId = ticketId;
                LoadPurchasedAmenities();
                MessageBox.Show("Выберите дополнительные услуги.");
            }
        }

        private void LoadPurchasedAmenities()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = "SELECT AmenityID FROM AmenitiesTickets WHERE TicketID = @TicketID";
                    var purchasedIds = new System.Collections.Generic.HashSet<int>();

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TicketID", selectedTicketId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                purchasedIds.Add(reader.GetInt32(0));
                            }
                        }
                    }

                    int index = 1;
                    foreach (UIElement element in Amenities.Children)
                    {
                        if (element is CheckBox checkBox)
                        {
                            checkBox.IsChecked = purchasedIds.Contains(index);
                            index++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        private void SaveAndConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedTicketId == -1)
            {
                MessageBox.Show("Сначала выберите рейс!");
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string deleteQuery = "DELETE FROM AmenitiesTickets WHERE TicketID = @TicketID";
                    using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TicketID", selectedTicketId);
                        cmd.ExecuteNonQuery();
                    }

                    string insertQuery = "INSERT INTO AmenitiesTickets (TicketID, AmenityID) VALUES (@TicketID, @AmenityID)";

                    int amenityId = 1;
                    foreach (UIElement element in Amenities.Children)
                    {
                        if (element is CheckBox checkBox && checkBox.IsChecked == true)
                        {
                            using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@TicketID", selectedTicketId);
                                cmd.Parameters.AddWithValue("@AmenityID", amenityId);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        amenityId++;
                    }
                }

                decimal duties = selectedItemsTotal * 0.05m;
                decimal total = selectedItemsTotal + duties;

                MessageBox.Show($"Услуги сохранены!\n\nСумма: ${selectedItemsTotal:F2}\nНДС 5%: ${duties:F2}\nИтого: ${total:F2}",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}");
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            UserPanel up = new UserPanel(currentUserId);
            up.Show();
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            UserPanel up = new UserPanel(currentUserId);
            up.Show();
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
            Application.Current.Shutdown();
        }
    }
}