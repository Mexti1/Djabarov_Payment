using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.DataVisualization.Charting;
using System.Windows.Forms.Integration; // WindowsFormsHost

namespace Djabarov_Payment.Pages
{
    public partial class DiagrammPage : Page
    {
        private Chart chart;

        public DiagrammPage()
        {
            InitializeComponent();

            InitializeChart();
            LoadData();

            // Подписка на событие SelectionChanged — безопасно, ведь элементы XAML уже инициализированы
            CmbUser.SelectionChanged += UpdateChart;
            CmbDiagram.SelectionChanged += UpdateChart;
        }

        private void InitializeChart()
        {
            chart = new Chart
            {
                Dock = System.Windows.Forms.DockStyle.Fill
            };


            var chartArea = new ChartArea("Main");
            chartArea.AxisX.Title = "Категория";
            chartArea.AxisY.Title = "Сумма (руб.)";
            chartArea.AxisX.LabelStyle.Angle = -45;
            chart.ChartAreas.Clear();
            chart.ChartAreas.Add(chartArea);

            // Создаём серию (одна на страницу)
            var series = new Series("Платежи")
            {
                IsValueShownAsLabel = true,
                ChartType = SeriesChartType.Column
            };
            chart.Series.Clear();
            chart.Series.Add(series);

            chart.Legends.Clear();
            chart.Legends.Add(new Legend("Legend"));

            // Привязать WinForms Chart к WindowsFormsHost в XAML
            ChartHost.Child = chart;
        }

        private void LoadData()
        {
            try
            {
                // Подгружаем пользователей (DisplayMemberPath в XAML установлен как FIO)
                var users = Entities.GetContext().Users.ToList();
                CmbUser.ItemsSource = users;
                if (users.Count > 0)
                    CmbUser.SelectedIndex = 0;

                // Заполняем типы диаграмм (enum SeriesChartType)
                CmbDiagram.ItemsSource = Enum.GetValues(typeof(SeriesChartType)).Cast<SeriesChartType>().ToList();

                // По умолчанию Column (если есть)
                var defaultIndex = ((SeriesChartType[])Enum.GetValues(typeof(SeriesChartType))).ToList().IndexOf(SeriesChartType.Column);
                if (defaultIndex >= 0)
                    CmbDiagram.SelectedIndex = defaultIndex;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            // Обновим диаграмму первый раз
            UpdateChart(null, null);
        }

        // Обработчик как для SelectionChanged (sender может быть null при первом вызове)
        private void UpdateChart(object sender, SelectionChangedEventArgs e)
        {
            // Защита: если элементы ещё не инициализированы
            if (!IsLoaded) return;

            var currentUser = CmbUser.SelectedItem as User;
            if (currentUser == null)

            {
                // Нет выбранного пользователя — очищаем график
                ClearChartAndShowNoData();
                return;
            }

            var currentType = (SeriesChartType?)CmbDiagram.SelectedItem;
            if (currentType == null)

            {
                ClearChartAndShowNoData();
                return;
            }

            try
            {
                var series = chart.Series.FirstOrDefault(s => s.Name == "Платежи");
                if (series == null)
                {
                    series = new Series("Платежи") { IsValueShownAsLabel = true };
                    chart.Series.Add(series);
                }

                series.ChartType = currentType.Value;
                series.Points.Clear();

                var categories = Entities.GetContext().Category.ToList();
                bool hasData = false;

                foreach (var category in categories)
                {
                    // Сумма = Price * Num для платежей выбранного пользователя и категории
                    var totalSum = Entities.GetContext().Payment
                        .Where(p => p.UserID == currentUser.ID && p.CategoryID == category.ID)
                        .Select(p => (decimal?)(p.Price * p.Num))
                        .Sum() ?? 0m;

                    if (totalSum > 0)
                    {
                        series.Points.AddXY(category.Name, (double)totalSum);
                        hasData = true;
                    }
                }

                NoDataText.Visibility = hasData ? Visibility.Collapsed : Visibility.Visible;
                ChartHost.Visibility = hasData ? Visibility.Visible : Visibility.Collapsed;

                // Обновляем легенду/формат подписей (при необходимости)
                chart.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении диаграммы:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearChartAndShowNoData()
        {
            var series = chart.Series.FirstOrDefault(s => s.Name == "Платежи");
            if (series != null) series.Points.Clear();

            ChartHost.Visibility = Visibility.Collapsed;
            NoDataText.Visibility = Visibility.Visible;
        }

        // Кнопка вручную обновить (в XAML привязана к Click)
        private void ButtonRefresh_Click(object sender, RoutedEventArgs e)
        {
            UpdateChart(null, null);
        }
    }
}
