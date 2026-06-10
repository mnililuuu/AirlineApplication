using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Windows;

namespace AirlineApplication
{
    public partial class EditRole : Window
    {
        private string? connectionString;
        private int selectedUserId;
        private int currentUserId;

        public EditRole(int selecteduserId, int userId)
        {
            InitializeComponent();
            selectedUserId = selecteduserId;
            currentUserId = userId;
            LoadUserData();
        }

        private void LoadUserData()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                if (string.IsNullOrEmpty(connectionString))
                {
                    MessageBox.Show("Ошибка подключения к базе данных!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            u.Email,
                            u.Firstname,
                            u.Lastname,
                            o.Title AS Office,
                            r.Title AS Role
                        FROM Users u
                        JOIN UsersRoles ur ON u.UserID = ur.UserID
                        JOIN Roles r ON ur.RoleID = r.RoleID
                        JOIN UsersOffices uo ON u.UserID = uo.UserID
                        JOIN Offices o ON uo.OfficeID = o.OfficeID
                        WHERE u.UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", selectedUserId);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                EmailTextBox.Text = reader["Email"].ToString();
                                NameTextBox.Text = reader["Firstname"].ToString();
                                LastnameTextBox.Text = reader["Lastname"].ToString();

                                OfficeColumnComboBox.Items.Clear();
                                OfficeColumnComboBox.Items.Add(reader["Office"].ToString());
                                OfficeColumnComboBox.SelectedIndex = 0;

                                string currentRole = reader["Role"].ToString();

                                if (currentRole == "User")
                                {
                                    UserRadioButton.IsChecked = true;
                                }
                                else if (currentRole == "Administrator")
                                {
                                    AdminRadioButton.IsChecked = true;
                                }
                            }
                            else
                            {
                                MessageBox.Show("Пользователь не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                                ReturnToAdminPanel();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                ReturnToAdminPanel();
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (UserRadioButton.IsChecked == false && AdminRadioButton.IsChecked == false)
            {
                MessageBox.Show("Выберите роль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newRole = UserRadioButton.IsChecked == true ? "User" : "Administrator";

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    SqlTransaction transaction = connection.BeginTransaction();

                    try
                    {
                        string getRoleIdQuery = "SELECT RoleID FROM Roles WHERE Title = @RoleTitle";
                        int newRoleId;

                        using (SqlCommand cmd = new SqlCommand(getRoleIdQuery, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@RoleTitle", newRole);
                            newRoleId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        string updateQuery = "UPDATE UsersRoles SET RoleID = @RoleID WHERE UserID = @UserID";

                        using (SqlCommand cmd = new SqlCommand(updateQuery, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@RoleID", newRoleId);
                            cmd.Parameters.AddWithValue("@UserID", selectedUserId);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();

                        MessageBox.Show($"Роль успешно изменена на {newRole}!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                        ReturnToAdminPanel();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ReturnToAdminPanel()
        {
            AdministratorPanel administratorPanel = new AdministratorPanel(currentUserId);
            administratorPanel.Show();
            this.Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            ReturnToAdminPanel();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            ReturnToAdminPanel();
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