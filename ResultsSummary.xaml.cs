using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.Data;
using System.Windows;

namespace AirlineApplication
{
    public partial class ResultsSummary : Window
    {
        private string? connectionString;
        private int currentUserId;

        public ResultsSummary(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

            LoadSummaryReport();
        }

        private void LoadSummaryReport()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string countQuery = @"
                        SELECT COUNT(DISTINCT s.SurveyID) 
                        FROM Survies s";

                    using (SqlCommand cmd = new SqlCommand(countQuery, conn))
                    {
                        int count = (int)cmd.ExecuteScalar();
                        SizeTextBlock.Text = $"{count} Adults";
                    }

                    DateTextBlock.Text = "All time";

                    string summaryQuery = @"
    SELECT 
        -- Пол
        COUNT(CASE WHEN s.Gender = 'M' THEN 1 END) AS MaleCount,
        COUNT(CASE WHEN s.Gender = 'F' THEN 1 END) AS FemaleCount,
        -- Возрастные группы
        COUNT(CASE WHEN s.Age BETWEEN 18 AND 24 THEN 1 END) AS Age18_24,
        COUNT(CASE WHEN s.Age BETWEEN 25 AND 39 THEN 1 END) AS Age25_39,
        COUNT(CASE WHEN s.Age BETWEEN 40 AND 59 THEN 1 END) AS Age40_59,
        COUNT(CASE WHEN s.Age >= 60 THEN 1 END) AS Age60,
        -- Тип кабины
        COUNT(CASE WHEN ct.Name = 'Economy' THEN 1 END) AS EconomyCount,
        COUNT(CASE WHEN ct.Name = 'Business' THEN 1 END) AS BusinessCount,
        COUNT(CASE WHEN ct.Name = 'First' THEN 1 END) AS FirstCount,
        -- Аэропорты
        COUNT(CASE WHEN arr.IATACode = 'AUH' THEN 1 END) AS AUH,
        COUNT(CASE WHEN arr.IATACode = 'BAH' THEN 1 END) AS BAH,
        COUNT(CASE WHEN arr.IATACode = 'DOH' THEN 1 END) AS DOH,
        COUNT(CASE WHEN arr.IATACode = 'RYU' THEN 1 END) AS RYU,
        COUNT(CASE WHEN arr.IATACode = 'CAI' THEN 1 END) AS CAI
    FROM Survies s
    LEFT JOIN CabinTypes ct ON s.CabinTypeID = ct.CabinTypeID
    LEFT JOIN Routes r ON s.RouteID = r.RouteID
    LEFT JOIN Airports arr ON r.ArrivalAirportID = arr.AirportID";

                    using (SqlCommand cmd = new SqlCommand(summaryQuery, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            MaleResultsLabel.Content = reader["MaleCount"].ToString();
                            FemaleResultsLabel.Content = reader["FemaleCount"].ToString();

                            OneAgeResultsLabel.Content = reader["Age18_24"].ToString();
                            TwoAgeResultsLabel.Content = reader["Age25_39"].ToString();
                            ThreeAgeResultsLabel.Content = reader["Age40_59"].ToString();
                            FourAgeResultsLabel.Content = reader["Age60"].ToString();

                            EconomyResultsLabel.Content = reader["EconomyCount"].ToString();
                            BusinessResultsLabel.Content = reader["BusinessCount"].ToString();
                            FirstResultsLabel.Content = reader["FirstCount"].ToString();

                            AUHCounrtyResultsLabel.Content = reader["AUH"].ToString();
                            BAHCounrtyResultsLabel.Content = reader["BAH"].ToString();
                            DONCounrtyResultsLabel.Content = reader["DOH"].ToString();
                            RYUCounrtyResultsLabel.Content = reader["RYU"].ToString();
                            CAICounrtyResultsLabel.Content = reader["CAI"].ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки отчета: {ex.Message}");
            }
        }

        private void DetailedResultsButton_Click(object sender, RoutedEventArgs e)
        {
            ResultsDetailed detailed = new ResultsDetailed(currentUserId);
            detailed.Show();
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