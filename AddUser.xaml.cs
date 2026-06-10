using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class AddUser : Window
    {
        private string? connectionString;
        private int currentUserId;

        public AddUser(int userId)
        {
            InitializeComponent();
            LoadOffices();
            currentUserId = userId;
            BirthdateDatePicker.DisplayDateEnd = DateTime.Today;

            EmailTextBox.GotFocus += RemovePlaceholderEmail;
            EmailTextBox.LostFocus += AddPlaceholderEmail;

            NameTextBox.GotFocus += RemovePlaceholderName;
            NameTextBox.LostFocus += AddPlaceholderName;

            LastNameTextBox.GotFocus += RemovePlaceholderLastName;
            LastNameTextBox.LostFocus += AddPlaceholderLastName;
        }

        private void RemovePlaceholderEmail(object sender, RoutedEventArgs e)
        {
            if (EmailTextBox.Text == "Enter Email")
                EmailTextBox.Text = "";
        }

        private void AddPlaceholderEmail(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EmailTextBox.Text))
                EmailTextBox.Text = "Enter Email";
        }

        private void RemovePlaceholderName(object sender, RoutedEventArgs e)
        {
            if (NameTextBox.Text == "Enter first name")
                NameTextBox.Text = "";
        }

        private void AddPlaceholderName(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
                NameTextBox.Text = "Enter first name";
        }

        private void RemovePlaceholderLastName(object sender, RoutedEventArgs e)
        {
            if (LastNameTextBox.Text == "Enter last name")
                LastNameTextBox.Text = "";

        }

        private void AddPlaceholderLastName(object sender, RoutedEventArgs e)

        {
            if (string.IsNullOrEmpty(LastNameTextBox.Text))
                LastNameTextBox.Text = "Enter last name";
        }

        private string GetMD5Hash(string input)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.ASCII.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hashBytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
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

        private void LoadOffices()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT OfficeID, Title FROM Offices ORDER BY Title";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        OfficeColumnComboBox.Items.Clear();

                        while (reader.Read())
                        {
                            ComboBoxItem item = new ComboBoxItem();
                            item.Content = reader["Title"].ToString();
                            item.Tag = reader["OfficeID"];
                            OfficeColumnComboBox.Items.Add(item);
                        }
                    }
                }

                if (OfficeColumnComboBox.Items.Count > 0)
                {
                    OfficeColumnComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки офисов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsOnlyLetters(NameTextBox.Text.Trim()))
            {
                MessageBox.Show("Имя должно содержать только буквы!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsOnlyLetters(LastNameTextBox.Text.Trim()))
            {
                MessageBox.Show("Фамилия должна содержать только буквы!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(EmailTextBox.Text) || EmailTextBox.Text == "Enter Email")
            {
                MessageBox.Show("Введите Email!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(NameTextBox.Text) || NameTextBox.Text == "Enter first name")
            {
                MessageBox.Show("Введите имя!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(LastNameTextBox.Text) || LastNameTextBox.Text == "Enter last name")
            {
                MessageBox.Show("Введите фамилию!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (OfficeColumnComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите офис!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ComboBoxItem selectedOffice = (ComboBoxItem)OfficeColumnComboBox.SelectedItem;
            int officeId = (int)selectedOffice.Tag;

            if (string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                MessageBox.Show("Введите пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (BirthdateDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату рождения!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime birthdate = BirthdateDatePicker.SelectedDate.Value;

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    SqlTransaction transaction = connection.BeginTransaction();

                    try
                    {
                        string checkQuery = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                        using (SqlCommand checkCmd = new SqlCommand(checkQuery, connection, transaction))
                        {
                            checkCmd.Parameters.AddWithValue("@Email", EmailTextBox.Text.Trim());
                            int count = (int)checkCmd.ExecuteScalar();

                            if (count > 0)
                            {
                                MessageBox.Show("Пользователь с таким Email уже существует!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        string userQuery = @"
                            INSERT INTO Users (Email, Password, Firstname, Lastname, Birthday, Active)
                            VALUES (@Email, @Password, @Firstname, @Lastname, @Birthdate, 1);
                            SELECT SCOPE_IDENTITY();";

                        int userId;
                        using (SqlCommand cmd = new SqlCommand(userQuery, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Email", EmailTextBox.Text.Trim());
                            cmd.Parameters.AddWithValue("@Password", GetMD5Hash(PasswordBox.Password));
                            cmd.Parameters.AddWithValue("@Firstname", NameTextBox.Text.Trim());
                            cmd.Parameters.AddWithValue("@Lastname", LastNameTextBox.Text.Trim());
                            cmd.Parameters.AddWithValue("@Birthdate", birthdate);

                            userId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        string roleQuery = "SELECT RoleID FROM Roles WHERE Title = 'User'";
                        int roleId;
                        using (SqlCommand cmd = new SqlCommand(roleQuery, connection, transaction))
                        {
                            roleId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        string userRoleQuery = "INSERT INTO UsersRoles (UserID, RoleID) VALUES (@UserID, @RoleID)";
                        using (SqlCommand cmd = new SqlCommand(userRoleQuery, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@UserID", userId);
                            cmd.Parameters.AddWithValue("@RoleID", roleId);
                            cmd.ExecuteNonQuery();
                        }

                        string userOfficeQuery = "INSERT INTO UsersOffices (UserID, OfficeID) VALUES (@UserID, @OfficeID)";
                        using (SqlCommand cmd = new SqlCommand(userOfficeQuery, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@UserID", userId);
                            cmd.Parameters.AddWithValue("@OfficeID", officeId);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();

                        MessageBox.Show("Пользователь успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                        AdministratorPanel administratorPanel = new AdministratorPanel(currentUserId);
                        administratorPanel.Show();
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Ошибка при добавлении пользователя: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к БД: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            AdministratorPanel administratorPanel = new AdministratorPanel(currentUserId);
            administratorPanel.Show();
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            AdministratorPanel administratorPanel = new AdministratorPanel(currentUserId);
            administratorPanel.Show();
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