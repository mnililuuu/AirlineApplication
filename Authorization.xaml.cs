using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Windows;
using System.Windows.Threading;

namespace AirlineApplication
{
    /// <summary>
    /// Логика взаимодействия для ShortSummary.xaml
    /// </summary>
    public partial class Authorization : Window
    {
        private string? connectionString;
        private int fails = 0;
        private DispatcherTimer lockTimer;
        private int timerSeconds = 10;

        public Authorization()
        {
            InitializeComponent();

            lockTimer = new DispatcherTimer();
            lockTimer.Interval = TimeSpan.FromSeconds(1);
            lockTimer.Tick += LockTimer_Tick;
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            if (!LoginTextBox.IsEnabled) return;

            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(login))
            {
                MessageBox.Show("Введите логин!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

            if (string.IsNullOrEmpty(connectionString))
            {
                MessageBox.Show("Ошибка подключения к базе данных!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT u.UserID, u.Email, u.Password, u.Firstname, u.Lastname, u.Birthday, u.Active, r.Title 
                        FROM Users u
                        JOIN UsersRoles ur ON u.UserID = ur.UserID
                        JOIN Roles r ON ur.RoleID = r.RoleID
                        WHERE u.Email = @login";

                    int userId = 0;
                    string hashedPassword = "";
                    string roleName = "";
                    bool isActive = false;

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@login", login);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userId = Convert.ToInt32(reader["UserID"]);
                                hashedPassword = reader["Password"]?.ToString() ?? "";
                                roleName = reader["Title"]?.ToString() ?? "";
                                isActive = Convert.ToBoolean(reader["Active"]);
                            }
                        }
                    }

                    if (userId == 0 || string.IsNullOrEmpty(hashedPassword))
                    {
                        fails++;

                        if (fails >= 3)
                        {
                            StartLockTimer();
                        }
                        else
                        {
                            MessageBox.Show($"Неверный логин или пароль! Осталось попыток: {3 - fails}",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        return;
                    }

                    if (GetMD5Hash(password) != hashedPassword)
                    {
                        fails++;

                        if (fails >= 3)
                        {
                            StartLockTimer();
                        }
                        else
                        {
                            MessageBox.Show($"Неверный логин или пароль! Осталось попыток: {3 - fails}",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        return;
                    }

                    if (!isActive)
                    {
                        MessageBox.Show("Ваш аккаунт заблокирован!", "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    fails = 0;

                    if (roleName == "Administrator")
                    {
                        AdministratorPanel adminPanel = new AdministratorPanel(userId);
                        adminPanel.Show();
                    }
                    else
                    {
                        UserPanel userPanel = new UserPanel(userId);
                        userPanel.Show();
                    }

                    this.Close();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Ошибка базы данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при входе: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartLockTimer()
        {
            LoginTextBox.IsEnabled = false;
            PasswordBox.IsEnabled = false;

            timerSeconds = 10;
            LockTimerTextBlock.Text = $"Слишком много попыток. Подождите {timerSeconds} секунд...";
            LockTimerTextBlock.Visibility = Visibility.Visible;

            lockTimer.Start();
        }

        private void LockTimer_Tick(object sender, EventArgs e)
        {
            timerSeconds--;

            if (timerSeconds > 0)
            {
                LockTimerTextBlock.Text = $"Слишком много попыток. Подождите {timerSeconds} секунд...";
            }
            else
            {
                lockTimer.Stop();

                LockTimerTextBlock.Visibility = Visibility.Collapsed;

                LoginTextBox.IsEnabled = true;
                PasswordBox.IsEnabled = true;
                PasswordBox.Password = "";

                fails = 0;
            }
        }

        private string GetMD5Hash(string input)
        {
            using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
            Application.Current.Shutdown();
        }
    }
}
