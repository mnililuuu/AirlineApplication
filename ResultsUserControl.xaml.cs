using System.Collections.Generic;
using System.Windows.Controls;

namespace AirlineApplication
{
    public partial class ResultsUserControl : UserControl
    {
        public ResultsUserControl()
        {
            InitializeComponent();
            ClearAll();
        }

        public void ClearAll()
        {
            OutstandingTotalLabel.Content = "0";
            OutstandingMaleLabel.Content = "0";
            OutstandingFemaleLabel.Content = "0";
            OutstandingOneAgeLabel.Content = "0";
            OutstandingTwoAgeLabel.Content = "0";
            OutstandingThreeAgeLabel.Content = "0";
            OutstandingFourAgeLabel.Content = "0";
            OutstandingEconomyLabel.Content = "0";
            OutstandingBusinessLabel.Content = "0";
            OutstandingFirstLabel.Content = "0";
            OutstandingAUHLabel.Content = "0";
            OutstandingBAHLabel.Content = "0";
            OutstandingDOHLabel.Content = "0";
            OutstandingRYULabel.Content = "0";
            OutstandingCAILabel.Content = "0";

            VeryGoodTotalLabel.Content = "0";
            VeryGoodMaleLabel.Content = "0";
            VeryGoodFemaleLabel.Content = "0";
            VeryGoodOneAgeLabel.Content = "0";
            VeryGoodTwoAgeLabel.Content = "0";
            VeryGoodThreeAgeLabel.Content = "0";
            VeryGoodFourAgeLabel.Content = "0";
            VeryGoodEconomyLabel.Content = "0";
            VeryGoodBusinessLabel.Content = "0";
            VeryGoodFirstLabel.Content = "0";
            VeryGoodAUHLabel.Content = "0";
            VeryGoodBAHLabel.Content = "0";
            VeryGoodDOHLabel.Content = "0";
            VeryGoodRYULabel.Content = "0";
            VeryGoodCAILabel.Content = "0";

            GoodTotalLabel.Content = "0";
            GoodMaleLabel.Content = "0";
            GoodFemaleLabel.Content = "0";
            GoodOneAgeLabel.Content = "0";
            GoodTwoAgeLabel.Content = "0";
            GoodThreeAgeLabel.Content = "0";
            GoodFourAgeLabel.Content = "0";
            GoodEconomyLabel.Content = "0";
            GoodBusinessLabel.Content = "0";
            GoodFirstLabel.Content = "0";
            GoodAUHLabel.Content = "0";
            GoodBAHLabel.Content = "0";
            GoodDOHLabel.Content = "0";
            GoodRYULabel.Content = "0";
            GoodCAILabel.Content = "0";

            AdequateTotalLabel.Content = "0";
            AdequateMaleLabel.Content = "0";
            AdequateFemaleLabel.Content = "0";
            AdequateOneAgeLabel.Content = "0";
            AdequateTwoAgeLabel.Content = "0";
            AdequateThreeAgeLabel.Content = "0";
            AdequateFourAgeLabel.Content = "0";
            AdequateEconomyLabel.Content = "0";
            AdequateBusinessLabel.Content = "0";
            AdequateFirstLabel.Content = "0";
            AdequateAUHLabel.Content = "0";
            AdequateBAHLabel.Content = "0";
            AdequateDOHLabel.Content = "0";
            AdequateRYULabel.Content = "0";
            AdequateCAILabel.Content = "0";

            ImprovementTotalLabel.Content = "0";
            ImprovementMaleLabel.Content = "0";
            ImprovementFemaleLabel.Content = "0";
            ImprovementOneAgeLabel.Content = "0";
            ImprovementTwoAgeLabel.Content = "0";
            ImprovementThreeAgeLabel.Content = "0";
            ImprovementFourAgeLabel.Content = "0";
            ImprovementEconomyLabel.Content = "0";
            ImprovementBusinessLabel.Content = "0";
            ImprovementFirstLabel.Content = "0";
            ImprovementAUHLabel.Content = "0";
            ImprovementBAHLabel.Content = "0";
            ImprovementDOHLabel.Content = "0";
            ImprovementRYULabel.Content = "0";
            ImprovementCAILabel.Content = "0";

            PoorTotalLabel.Content = "0";
            PoorMaleLabel.Content = "0";
            PoorFemaleLabel.Content = "0";
            PoorOneAgeLabel.Content = "0";
            PoorTwoAgeLabel.Content = "0";
            PoorThreeAgeLabel.Content = "0";
            PoorFourAgeLabel.Content = "0";
            PoorEconomyLabel.Content = "0";
            PoorBusinessLabel.Content = "0";
            PoorFirstLabel.Content = "0";
            PoorAUHLabel.Content = "0";
            PoorBAHLabel.Content = "0";
            PoorDOHLabel.Content = "0";
            PoorRYULabel.Content = "0";
            PoorCAILabel.Content = "0";

            DontKnowTotalLabel.Content = "0";
            DontKnowMaleLabel.Content = "0";
            DontKnowFemaleLabel.Content = "0";
            DontKnowOneAgeLabel.Content = "0";
            DontKnowTwoAgeLabel.Content = "0";
            DontKnowThreeAgeLabel.Content = "0";
            DontKnowFourAgeLabel.Content = "0";
            DontKnowEconomyLabel.Content = "0";
            DontKnowBusinessLabel.Content = "0";
            DontKnowFirstLabel.Content = "0";
            DontKnowAUHLabel.Content = "0";
            DontKnowBAHLabel.Content = "0";
            DontKnowDOHLabel.Content = "0";
            DontKnowRYULabel.Content = "0";
            DontKnowCAILabel.Content = "0";
        }

        public void SetData(Dictionary<string, int> data)
        {
            ClearAll();

            SetValueForRating(1, data);
            SetValueForRating(2, data);
            SetValueForRating(3, data);
            SetValueForRating(4, data);
            SetValueForRating(5, data);
            SetValueForRating(6, data);
            SetValueForRating(7, data);
        }

        private void SetValueForRating(int rating, Dictionary<string, int> data)
        {
            switch (rating)
            {
                case 1: 
                    OutstandingTotalLabel.Content = GetValue(data, "Rating_1_Total");
                    OutstandingMaleLabel.Content = GetValue(data, "Rating_1_Gender_M");
                    OutstandingFemaleLabel.Content = GetValue(data, "Rating_1_Gender_F");
                    OutstandingOneAgeLabel.Content = GetValue(data, "Rating_1_Age_18-24");
                    OutstandingTwoAgeLabel.Content = GetValue(data, "Rating_1_Age_25-39");
                    OutstandingThreeAgeLabel.Content = GetValue(data, "Rating_1_Age_40-59");
                    OutstandingFourAgeLabel.Content = GetValue(data, "Rating_1_Age_60+");
                    OutstandingEconomyLabel.Content = GetValue(data, "Rating_1_Cabin_Economy");
                    OutstandingBusinessLabel.Content = GetValue(data, "Rating_1_Cabin_Business");
                    OutstandingFirstLabel.Content = GetValue(data, "Rating_1_Cabin_First");
                    OutstandingAUHLabel.Content = GetValue(data, "Rating_1_Airport_AUH");
                    OutstandingBAHLabel.Content = GetValue(data, "Rating_1_Airport_BAH");
                    OutstandingDOHLabel.Content = GetValue(data, "Rating_1_Airport_DOH");
                    OutstandingRYULabel.Content = GetValue(data, "Rating_1_Airport_RYU");
                    OutstandingCAILabel.Content = GetValue(data, "Rating_1_Airport_CAI");
                    break;

                case 2: 
                    VeryGoodTotalLabel.Content = GetValue(data, "Rating_2_Total");
                    VeryGoodMaleLabel.Content = GetValue(data, "Rating_2_Gender_M");
                    VeryGoodFemaleLabel.Content = GetValue(data, "Rating_2_Gender_F");
                    VeryGoodOneAgeLabel.Content = GetValue(data, "Rating_2_Age_18-24");
                    VeryGoodTwoAgeLabel.Content = GetValue(data, "Rating_2_Age_25-39");
                    VeryGoodThreeAgeLabel.Content = GetValue(data, "Rating_2_Age_40-59");
                    VeryGoodFourAgeLabel.Content = GetValue(data, "Rating_2_Age_60+");
                    VeryGoodEconomyLabel.Content = GetValue(data, "Rating_2_Cabin_Economy");
                    VeryGoodBusinessLabel.Content = GetValue(data, "Rating_2_Cabin_Business");
                    VeryGoodFirstLabel.Content = GetValue(data, "Rating_2_Cabin_First");
                    VeryGoodAUHLabel.Content = GetValue(data, "Rating_2_Airport_AUH");
                    VeryGoodBAHLabel.Content = GetValue(data, "Rating_2_Airport_BAH");
                    VeryGoodDOHLabel.Content = GetValue(data, "Rating_2_Airport_DOH");
                    VeryGoodRYULabel.Content = GetValue(data, "Rating_2_Airport_RYU");
                    VeryGoodCAILabel.Content = GetValue(data, "Rating_2_Airport_CAI");
                    break;

                case 3: 
                    GoodTotalLabel.Content = GetValue(data, "Rating_3_Total");
                    GoodMaleLabel.Content = GetValue(data, "Rating_3_Gender_M");
                    GoodFemaleLabel.Content = GetValue(data, "Rating_3_Gender_F");
                    GoodOneAgeLabel.Content = GetValue(data, "Rating_3_Age_18-24");
                    GoodTwoAgeLabel.Content = GetValue(data, "Rating_3_Age_25-39");
                    GoodThreeAgeLabel.Content = GetValue(data, "Rating_3_Age_40-59");
                    GoodFourAgeLabel.Content = GetValue(data, "Rating_3_Age_60+");
                    GoodEconomyLabel.Content = GetValue(data, "Rating_3_Cabin_Economy");
                    GoodBusinessLabel.Content = GetValue(data, "Rating_3_Cabin_Business");
                    GoodFirstLabel.Content = GetValue(data, "Rating_3_Cabin_First");
                    GoodAUHLabel.Content = GetValue(data, "Rating_3_Airport_AUH");
                    GoodBAHLabel.Content = GetValue(data, "Rating_3_Airport_BAH");
                    GoodDOHLabel.Content = GetValue(data, "Rating_3_Airport_DOH");
                    GoodRYULabel.Content = GetValue(data, "Rating_3_Airport_RYU");
                    GoodCAILabel.Content = GetValue(data, "Rating_3_Airport_CAI");
                    break;

                case 4: 
                    AdequateTotalLabel.Content = GetValue(data, "Rating_4_Total");
                    AdequateMaleLabel.Content = GetValue(data, "Rating_4_Gender_M");
                    AdequateFemaleLabel.Content = GetValue(data, "Rating_4_Gender_F");
                    AdequateOneAgeLabel.Content = GetValue(data, "Rating_4_Age_18-24");
                    AdequateTwoAgeLabel.Content = GetValue(data, "Rating_4_Age_25-39");
                    AdequateThreeAgeLabel.Content = GetValue(data, "Rating_4_Age_40-59");
                    AdequateFourAgeLabel.Content = GetValue(data, "Rating_4_Age_60+");
                    AdequateEconomyLabel.Content = GetValue(data, "Rating_4_Cabin_Economy");
                    AdequateBusinessLabel.Content = GetValue(data, "Rating_4_Cabin_Business");
                    AdequateFirstLabel.Content = GetValue(data, "Rating_4_Cabin_First");
                    AdequateAUHLabel.Content = GetValue(data, "Rating_4_Airport_AUH");
                    AdequateBAHLabel.Content = GetValue(data, "Rating_4_Airport_BAH");
                    AdequateDOHLabel.Content = GetValue(data, "Rating_4_Airport_DOH");
                    AdequateRYULabel.Content = GetValue(data, "Rating_4_Airport_RYU");
                    AdequateCAILabel.Content = GetValue(data, "Rating_4_Airport_CAI");
                    break;

                case 5: 
                    ImprovementTotalLabel.Content = GetValue(data, "Rating_5_Total");
                    ImprovementMaleLabel.Content = GetValue(data, "Rating_5_Gender_M");
                    ImprovementFemaleLabel.Content = GetValue(data, "Rating_5_Gender_F");
                    ImprovementOneAgeLabel.Content = GetValue(data, "Rating_5_Age_18-24");
                    ImprovementTwoAgeLabel.Content = GetValue(data, "Rating_5_Age_25-39");
                    ImprovementThreeAgeLabel.Content = GetValue(data, "Rating_5_Age_40-59");
                    ImprovementFourAgeLabel.Content = GetValue(data, "Rating_5_Age_60+");
                    ImprovementEconomyLabel.Content = GetValue(data, "Rating_5_Cabin_Economy");
                    ImprovementBusinessLabel.Content = GetValue(data, "Rating_5_Cabin_Business");
                    ImprovementFirstLabel.Content = GetValue(data, "Rating_5_Cabin_First");
                    ImprovementAUHLabel.Content = GetValue(data, "Rating_5_Airport_AUH");
                    ImprovementBAHLabel.Content = GetValue(data, "Rating_5_Airport_BAH");
                    ImprovementDOHLabel.Content = GetValue(data, "Rating_5_Airport_DOH");
                    ImprovementRYULabel.Content = GetValue(data, "Rating_5_Airport_RYU");
                    ImprovementCAILabel.Content = GetValue(data, "Rating_5_Airport_CAI");
                    break;

                case 6: 
                    PoorTotalLabel.Content = GetValue(data, "Rating_6_Total");
                    PoorMaleLabel.Content = GetValue(data, "Rating_6_Gender_M");
                    PoorFemaleLabel.Content = GetValue(data, "Rating_6_Gender_F");
                    PoorOneAgeLabel.Content = GetValue(data, "Rating_6_Age_18-24");
                    PoorTwoAgeLabel.Content = GetValue(data, "Rating_6_Age_25-39");
                    PoorThreeAgeLabel.Content = GetValue(data, "Rating_6_Age_40-59");
                    PoorFourAgeLabel.Content = GetValue(data, "Rating_6_Age_60+");
                    PoorEconomyLabel.Content = GetValue(data, "Rating_6_Cabin_Economy");
                    PoorBusinessLabel.Content = GetValue(data, "Rating_6_Cabin_Business");
                    PoorFirstLabel.Content = GetValue(data, "Rating_6_Cabin_First");
                    PoorAUHLabel.Content = GetValue(data, "Rating_6_Airport_AUH");
                    PoorBAHLabel.Content = GetValue(data, "Rating_6_Airport_BAH");
                    PoorDOHLabel.Content = GetValue(data, "Rating_6_Airport_DOH");
                    PoorRYULabel.Content = GetValue(data, "Rating_6_Airport_RYU");
                    PoorCAILabel.Content = GetValue(data, "Rating_6_Airport_CAI");
                    break;

                case 7: 
                    DontKnowTotalLabel.Content = GetValue(data, "Rating_7_Total");
                    DontKnowMaleLabel.Content = GetValue(data, "Rating_7_Gender_M");
                    DontKnowFemaleLabel.Content = GetValue(data, "Rating_7_Gender_F");
                    DontKnowOneAgeLabel.Content = GetValue(data, "Rating_7_Age_18-24");
                    DontKnowTwoAgeLabel.Content = GetValue(data, "Rating_7_Age_25-39");
                    DontKnowThreeAgeLabel.Content = GetValue(data, "Rating_7_Age_40-59");
                    DontKnowFourAgeLabel.Content = GetValue(data, "Rating_7_Age_60+");
                    DontKnowEconomyLabel.Content = GetValue(data, "Rating_7_Cabin_Economy");
                    DontKnowBusinessLabel.Content = GetValue(data, "Rating_7_Cabin_Business");
                    DontKnowFirstLabel.Content = GetValue(data, "Rating_7_Cabin_First");
                    DontKnowAUHLabel.Content = GetValue(data, "Rating_7_Airport_AUH");
                    DontKnowBAHLabel.Content = GetValue(data, "Rating_7_Airport_BAH");
                    DontKnowDOHLabel.Content = GetValue(data, "Rating_7_Airport_DOH");
                    DontKnowRYULabel.Content = GetValue(data, "Rating_7_Airport_RYU");
                    DontKnowCAILabel.Content = GetValue(data, "Rating_7_Airport_CAI");
                    break;
            }
        }

        private string GetValue(Dictionary<string, int> data, string key)
        {
            return data.ContainsKey(key) ? data[key].ToString() : "0";
        }
    }
}