using Microsoft.Data.SqlClient;
using System;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class ShortSummary : Window
    {
        private string? connectionString;
        private int currentUserId;

        public ShortSummary(int userId)
        {
            InitializeComponent();
            Loaded += ShortSummary_Loaded;
            currentUserId = userId;
        }

        private void ShortSummary_Loaded(object sender, RoutedEventArgs e)
        {
            Stopwatch sw = Stopwatch.StartNew();
            LoadReport();
            sw.Stop();
            ReportSecondsTextBlock.Text = $"Report generated in {sw.Elapsed.TotalSeconds:F3} seconds";
        }

        private void LoadReport()
        {
            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["MSSQLConnection"]?.ConnectionString;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string flightSql = @"
                        SELECT 
                            ISNULL(SUM(CASE WHEN Confirmed = 1 THEN 1 ELSE 0 END), 0) AS Confirmed,
                            ISNULL(SUM(CASE WHEN Confirmed = 0 THEN 1 ELSE 0 END), 0) AS Cancelled
                        FROM Schedules 
                        WHERE Date >= '2017-10-01' AND Date <= '2017-10-31'";

                    using (SqlCommand cmd = new SqlCommand(flightSql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int confirmed = r["Confirmed"] != DBNull.Value ? Convert.ToInt32(r["Confirmed"]) : 0;
                            int cancelled = r["Cancelled"] != DBNull.Value ? Convert.ToInt32(r["Cancelled"]) : 0;

                            FlightConfirmedTextBlock.Text = confirmed.ToString();
                            FlightCancelledTextBlock.Text = cancelled.ToString();
                            FlightTimeTextBlock.Text = (confirmed + cancelled).ToString();
                        }
                        else
                        {
                            FlightConfirmedTextBlock.Text = "0";
                            FlightCancelledTextBlock.Text = "0";
                            FlightTimeTextBlock.Text = "0";
                        }
                    }

                    string customerSql = @"
                        SELECT TOP 3 Firstname + ' ' + Lastname AS Name, COUNT(*) AS Purchases
                        FROM Tickets
                        WHERE ScheduleID IN (SELECT ScheduleID FROM Schedules WHERE Date >= '2017-10-01' AND Date <= '2017-10-31')
                        GROUP BY Firstname, Lastname
                        ORDER BY Purchases DESC";

                    DataTable dt = new DataTable();
                    SqlDataAdapter da = new SqlDataAdapter(customerSql, conn);
                    da.Fill(dt);

                    FirstCustomerTextBlock.Text = dt.Rows.Count > 0 ? dt.Rows[0]["Name"].ToString() : "-";
                    SecondCustomerTextBlock.Text = dt.Rows.Count > 1 ? dt.Rows[1]["Name"].ToString() : "-";
                    ThirdCustomerTextBlock.Text = dt.Rows.Count > 2 ? dt.Rows[2]["Name"].ToString() : "-";

                    string daySql = @"
                        SELECT 
                            s.Date, 
                            COUNT(t.TicketID) AS Passengers
                        FROM Schedules s
                        JOIN Tickets t ON s.ScheduleID = t.ScheduleID
                        WHERE s.Date >= '2017-10-01' AND s.Date <= '2017-10-31' AND s.Confirmed = 1
                        GROUP BY s.Date
                        ORDER BY Passengers DESC";

                    dt = new DataTable();
                    da = new SqlDataAdapter(daySql, conn);
                    da.Fill(dt);

                    if (dt.Rows.Count > 0)
                    {
                        DateTime busyDate = Convert.ToDateTime(dt.Rows[0]["Date"]);
                        BusyDayTextBlock.Text = $"{busyDate:dd/MM} with {dt.Rows[0]["Passengers"]} flying";

                        int lastRow = dt.Rows.Count - 1;
                        DateTime quietDate = Convert.ToDateTime(dt.Rows[lastRow]["Date"]);
                        QuietDayTextBlock.Text = $"{quietDate:dd/MM} with {dt.Rows[lastRow]["Passengers"]} flying";
                    }
                    else
                    {
                        BusyDayTextBlock.Text = "No data";
                        QuietDayTextBlock.Text = "No data";
                    }

                    TextBlock[] revenueBlocks = { RevenueOneTextBlock, RevenueTwoTextBlock, RevenueThreeTextBlock };

                    DateTime[] revenueDates = {
                        new DateTime(2017, 10, 31),
                        new DateTime(2017, 10, 30),
                        new DateTime(2017, 10, 29)
                    };

                    for (int i = 0; i < revenueDates.Length; i++)
                    {
                        string revSql = @"
                            SELECT ISNULL(SUM(
                                CASE t.CabinTypeID
                                    WHEN 1 THEN s.EconomyPrice
                                    WHEN 2 THEN s.BusinessPrice
                                    WHEN 3 THEN s.FirstPrice
                                END
                            ), 0) AS Revenue
                            FROM Tickets t
                            JOIN Schedules s ON t.ScheduleID = s.ScheduleID
                            WHERE s.Date = @Date";

                        using (SqlCommand cmd = new SqlCommand(revSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Date", revenueDates[i]);
                            decimal revenue = Convert.ToDecimal(cmd.ExecuteScalar());
                            revenueBlocks[i].Text = $"${revenue:N0}";
                        }
                    }

                    string emptySql = @"
                        SELECT 
                            SUM(a.TotalSeats) AS TotalSeats,
                            COUNT(t.TicketID) AS Occupied
                        FROM Schedules s
                        JOIN Aircrafts a ON s.AircraftID = a.AircraftID
                        LEFT JOIN Tickets t ON s.ScheduleID = t.ScheduleID
                        WHERE s.Date >= '2017-10-01' AND s.Date <= '2017-10-31'";

                    using (SqlCommand cmd = new SqlCommand(emptySql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int totalSeats = r["TotalSeats"] != DBNull.Value ? Convert.ToInt32(r["TotalSeats"]) : 0;
                            int occupied = r["Occupied"] != DBNull.Value ? Convert.ToInt32(r["Occupied"]) : 0;

                            double emptyPercent = totalSeats > 0 ? ((double)(totalSeats - occupied) / totalSeats) * 100 : 0;
                            ReportOneTextBlock.Text = $"{emptyPercent:F1}%";
                            ReportTwoTextBlock.Text = $"{emptyPercent:F1}%";
                            ReportThreeTextBlock.Text = $"{emptyPercent:F1}%";
                        }
                        else
                        {
                            ReportOneTextBlock.Text = "0%";
                            ReportTwoTextBlock.Text = "0%";
                            ReportThreeTextBlock.Text = "0%";
                        }
                    }

                    FirstOfficeTextBlock.Text = "Main Office";
                    SecondOfficeTextBlock.Text = "Branch Office";
                    ThirdOfficeTextBlock.Text = "Airport Office";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            AdministratorPanel administratorPanel = new AdministratorPanel(currentUserId);
            administratorPanel.Show();
            this.Close();
        }
    }
}