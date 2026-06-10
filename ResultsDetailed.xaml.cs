using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Windows;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class ResultsDetailed : Window
    {
        private string? connectionString;
        private int currentUserId;
        private string selectedGender = "";
        private string selectedAge = "";

        public ResultsDetailed(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

            GenderComboBox.SelectionChanged += Filter_Changed;
            AgeComboBox.SelectionChanged += Filter_Changed;
            GenderCheckBox.Checked += Filter_Changed;
            GenderCheckBox.Unchecked += Filter_Changed;
            AgeCheckBox.Checked += Filter_Changed;
            AgeCheckBox.Unchecked += Filter_Changed;

            LoadAllQuestions();
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            LoadAllQuestions(); 
        }

        private void LoadAllQuestions()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    selectedGender = "";
                    if (GenderCheckBox.IsChecked == true && GenderComboBox.SelectedItem != null)
                    {
                        string genderText = (GenderComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                        if (genderText == "Male") selectedGender = "M";
                        else if (genderText == "Female") selectedGender = "F";
                    }

                    selectedAge = "";
                    if (AgeCheckBox.IsChecked == true && AgeComboBox.SelectedItem != null)
                    {
                        selectedAge = (AgeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                    }

                    string query = @"
                        SELECT 
                            sq.Question,
                            sq.Value AS Rating,
                            s.Gender,
                            s.Age,
                            ct.Name AS CabinTypeName,
                            arr.IATACode AS DestinationAirport
                        FROM Survies s
                        JOIN SurveyQuestions sq ON s.SurveyID = sq.SurveyID
                        LEFT JOIN CabinTypes ct ON s.CabinTypeID = ct.CabinTypeID
                        LEFT JOIN Routes r ON s.RouteID = r.RouteID
                        LEFT JOIN Airports arr ON r.ArrivalAirportID = arr.AirportID
                        WHERE sq.Question IN ('Q1', 'Q2', 'Q3', 'Q4')";

                    if (!string.IsNullOrEmpty(selectedGender))
                        query += $" AND s.Gender = '{selectedGender}'";

                    if (!string.IsNullOrEmpty(selectedAge))
                    {
                        if (selectedAge == "18-24")
                            query += " AND s.Age BETWEEN 18 AND 24";
                        else if (selectedAge == "25-39")
                            query += " AND s.Age BETWEEN 25 AND 39";
                        else if (selectedAge == "40-59")
                            query += " AND s.Age BETWEEN 40 AND 59";
                        else if (selectedAge == "60+")
                            query += " AND s.Age >= 60";
                    }

                    var questionsData = new Dictionary<string, Dictionary<int, Dictionary<string, int>>>();
                    string[] questions = { "Q1", "Q2", "Q3", "Q4" };

                    foreach (var q in questions)
                    {
                        questionsData[q] = new Dictionary<int, Dictionary<string, int>>();
                        for (int r = 1; r <= 7; r++)
                        {
                            questionsData[q][r] = new Dictionary<string, int>();
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string question = reader["Question"].ToString();
                            int rating = Convert.ToInt32(reader["Rating"]);

                            if (rating < 1 || rating > 7) continue;

                            string gender = reader["Gender"]?.ToString() ?? "";
                            int age = reader["Age"] != DBNull.Value ? Convert.ToInt32(reader["Age"]) : 0;
                            string cabinType = reader["CabinTypeName"]?.ToString() ?? "Economy";
                            string airport = reader["DestinationAirport"]?.ToString() ?? "";

                            string ageGroup = GetAgeGroup(age);

                            IncrementCounter(questionsData[question][rating], $"Total");
                            IncrementCounter(questionsData[question][rating], $"Gender_{gender}");
                            IncrementCounter(questionsData[question][rating], $"Age_{ageGroup}");
                            IncrementCounter(questionsData[question][rating], $"Cabin_{cabinType}");

                            if (!string.IsNullOrEmpty(airport))
                            {
                                IncrementCounter(questionsData[question][rating], $"Airport_{airport}");
                            }
                        }
                    }

                    SetUserControlData(Q1UserControl, questionsData, "Q1");
                    SetUserControlData(Q2UserControl, questionsData, "Q2");
                    SetUserControlData(Q3UserControl, questionsData, "Q3");
                    SetUserControlData(Q4UserControl, questionsData, "Q4");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private void SetUserControlData(ResultsUserControl control, Dictionary<string, Dictionary<int, Dictionary<string, int>>> questionsData, string question)
        {
            if (control == null) return;

            var flatData = new Dictionary<string, int>();
            for (int rating = 1; rating <= 7; rating++)
            {
                if (questionsData.ContainsKey(question) && questionsData[question].ContainsKey(rating))
                {
                    foreach (var category in questionsData[question][rating])
                    {
                        flatData[$"Rating_{rating}_{category.Key}"] = category.Value;
                    }
                }
            }
            control.SetData(flatData);
        }

        private string GetAgeGroup(int age)
        {
            if (age >= 18 && age <= 24) return "18-24";
            if (age >= 25 && age <= 39) return "25-39";
            if (age >= 40 && age <= 59) return "40-59";
            if (age >= 60) return "60+";
            return "Unknown";
        }

        private void IncrementCounter(Dictionary<string, int> dict, string key)
        {
            if (dict.ContainsKey(key))
                dict[key]++;
            else
                dict[key] = 1;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            ResultsSummary summary = new ResultsSummary(currentUserId);
            summary.Show();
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