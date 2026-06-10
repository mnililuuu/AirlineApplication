using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AirlineApplication
{
    public partial class AdministratorPanel : Window
    {
        private string? connectionString;
        private DataTable usersTable;
        private DataRowView? selectedUser;
        private int currentUserId;

        public AdministratorPanel(int userId)
        {
            InitializeComponent();
            usersTable = new DataTable();
            currentUserId = userId;
            LoadOffices();
            LoadUsers();
        }

        public DataRowView GetSelectedUser()
        {
            return selectedUser;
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
                        OfficeColumnComboBox.Items.Add("All offices");

                        while (reader.Read())
                        {
                            OfficeColumnComboBox.Items.Add(reader["Title"].ToString());
                        }
                    }
                }

                OfficeColumnComboBox.SelectedIndex = 0;
                OfficeColumnComboBox.SelectionChanged += OfficeColumnComboBox_SelectionChanged;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки офисов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadUsers()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;
                string selectedOffice = OfficeColumnComboBox.SelectedItem?.ToString();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"SELECT 
                            u.UserID,
                            u.Firstname AS Name,
                            u.Lastname AS Last_Name,
                            u.Birthday,
                            u.Email AS Email_Address,
                            u.Active,
                            r.Title AS User_Role,
                            o.Title AS Office,
                            CASE 
                            WHEN DATEADD(YEAR, DATEDIFF(YEAR, u.Birthday, GETDATE()), u.Birthday) > GETDATE()
                            THEN DATEDIFF(YEAR, u.Birthday, GETDATE()) - 1
                            ELSE DATEDIFF(YEAR, u.Birthday, GETDATE())
                        END AS Age
                        FROM Users u
                        JOIN UsersRoles ur ON u.UserID = ur.UserID
                        JOIN Roles r ON ur.RoleID = r.RoleID
                        JOIN UsersOffices uo ON u.UserID = uo.UserID
                        JOIN Offices o ON uo.OfficeID = o.OfficeID";

                    if (selectedOffice != "All offices" && !string.IsNullOrEmpty(selectedOffice))
                    {
                        query += " WHERE o.Title = @Office";
                    }

                    query += " ORDER BY u.Firstname, u.Lastname";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        if (selectedOffice != "All offices" && !string.IsNullOrEmpty(selectedOffice))
                        {
                            cmd.Parameters.AddWithValue("@Office", selectedOffice);
                        }

                        SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                        usersTable.Clear();
                        adapter.Fill(usersTable);
                    }
                }

                DataGridUsers.ItemsSource = usersTable.DefaultView;

                DataGridUsers.LoadingRow += DataGridUsers_LoadingRow;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DataGridUsers_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            DataRowView rowView = e.Row.Item as DataRowView;
            if (rowView != null)
            {
                bool isActive = Convert.ToBoolean(rowView["Active"]);
                if (!isActive)
                {
                    e.Row.Background = new SolidColorBrush(Colors.LightCoral);
                    e.Row.Foreground = new SolidColorBrush(Colors.DarkRed);
                }
            }
        }

        private void OfficeColumnComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadUsers();
        }

        private void EnableDisableButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridUsers.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = DataGridUsers.SelectedItem as DataRowView;
            if (selectedRow == null) return;

            int userId = Convert.ToInt32(selectedRow["UserID"]);
            bool currentActive = Convert.ToBoolean(selectedRow["Active"]);
            bool newActive = !currentActive;

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "UPDATE Users SET Active = @Active WHERE UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Active", newActive);
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при изменении статуса: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ChangeRoleButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridUsers.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя!", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            selectedUser = (DataRowView)DataGridUsers.SelectedItem;
            int userId = Convert.ToInt32(selectedUser["UserID"]);

            EditRole editRole = new EditRole(userId, currentUserId);
            editRole.Show();
            this.Close();
        }

        private void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            AddUser addUser = new AddUser(currentUserId);
            addUser.Show();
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

        private void AmenitiesReportButton_Click(object sender, RoutedEventArgs e)
        {
            AmenitiesReport amenitiesReport = new AmenitiesReport(currentUserId);
            amenitiesReport.Show();
            this.Close();
        }

        private void ShortSummaryButton_Click(object sender, RoutedEventArgs e)
        {
            ShortSummary shortSummary = new ShortSummary(currentUserId);
            shortSummary.Show();
            this.Close();
        }

        private void ResultSummaryButton_Click(object sender, RoutedEventArgs e)
        {
            ResultsSummary resultsSummary = new ResultsSummary(currentUserId);
            resultsSummary.Show();
            this.Close();
        }
    }
}