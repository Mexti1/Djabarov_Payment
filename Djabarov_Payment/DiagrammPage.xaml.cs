using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.DataVisualization.Charting;
using System.Windows.Forms.Integration; // WindowsFormsHost
using System.Reflection;
using System.Runtime.InteropServices;
using Word = Microsoft.Office.Interop.Word;
using Excel = Microsoft.Office.Interop.Excel;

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

        // 🔽 (Шаг 13) Обработчик для кнопки экспорта в Word
        private void ButtonWord_Click(object sender, RoutedEventArgs e)
        {
            var allUsers = Entities.GetContext().Users.ToList();
            var allCategories = Entities.GetContext().Category.ToList();

            Word.Application application = null;
            Word.Document document = null;

            try
            {
                application = new Word.Application();
                document = application.Documents.Add();

                foreach (var user in allUsers)
                {
                    // Добавление ФИО пользователя
                    Word.Paragraph userParagraph = document.Paragraphs.Add();
                    Word.Range userRange = userParagraph.Range;
                    userRange.Text = user.FIO;
                    userParagraph.set_Style("Заголовок 1"); // Убедитесь, что стиль "Заголовок 1" существует в Word
                    userRange.ParagraphFormat.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;
                    userRange.InsertParagraphAfter();
                    document.Paragraphs.Add();

                    // Добавление таблицы
                    Word.Paragraph tableParagraph = document.Paragraphs.Add();
                    Word.Range tableRange = tableParagraph.Range;
                    Word.Table paymentsTable = document.Tables.Add(tableRange, allCategories.Count() + 1, 2);
                    paymentsTable.Borders.InsideLineStyle = Word.WdLineStyle.wdLineStyleSingle;
                    paymentsTable.Borders.OutsideLineStyle = Word.WdLineStyle.wdLineStyleSingle;
                    paymentsTable.Range.Cells.VerticalAlignment = Word.WdCellVerticalAlignment.wdCellAlignVerticalCenter;

                    // Заголовки таблицы
                    Word.Range cellRange;
                    cellRange = paymentsTable.Cell(1, 1).Range;
                    cellRange.Text = "Категория";
                    cellRange = paymentsTable.Cell(1, 2).Range;
                    cellRange.Text = "Сумма расходов";
                    paymentsTable.Rows[1].Range.Font.Name = "Times New Roman";
                    paymentsTable.Rows[1].Range.Font.Size = 14;
                    paymentsTable.Rows[1].Range.Bold = 1;
                    paymentsTable.Rows[1].Range.ParagraphFormat.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;

                    // Заполнение таблицы
                    for (int i = 0; i < allCategories.Count(); i++)
                    {
                        var currentCategory = allCategories[i];
                        cellRange = paymentsTable.Cell(i + 2, 1).Range;
                        cellRange.Text = currentCategory.Name;
                        cellRange.Font.Name = "Times New Roman";
                        cellRange.Font.Size = 12;

                        cellRange = paymentsTable.Cell(i + 2, 2).Range;
                        var sum = user.Payments
                                      .Where(u => u.CategoryID == currentCategory.ID)
                                      .Sum(u => (decimal?)(u.Price * u.Num)) ?? 0m;

                        cellRange.Text = sum.ToString("N2") + " руб.";
                        cellRange.Font.Name = "Times New Roman";
                        cellRange.Font.Size = 12;
                    }
                    document.Paragraphs.Add();

                    // Максимальный платеж
                    Payment maxPayment = user.Payments.OrderByDescending(u => u.Price * u.Num).FirstOrDefault();
                    if (maxPayment != null)
                    {
                        Word.Paragraph maxPaymentParagraph = document.Paragraphs.Add();
                        Word.Range maxPaymentRange = maxPaymentParagraph.Range;
                        maxPaymentRange.Text = $"Самый дорогостоящий платеж {maxPayment.Name} за {(maxPayment.Price * maxPayment.Num).ToString("N2")} руб. от {maxPayment.Date.ToString("dd.MM.yyyy")}";
                        maxPaymentParagraph.set_Style("Подзаголовок");
                        maxPaymentRange.Font.Color = Word.WdColor.wdColorDarkRed;
                        maxPaymentRange.InsertParagraphAfter();
                    }
                    document.Paragraphs.Add();

                    // Минимальный платеж
                    Payment minPayment = user.Payments.OrderBy(u => u.Price * u.Num).FirstOrDefault();
                    if (minPayment != null)
                    {
                        Word.Paragraph minPaymentParagraph = document.Paragraphs.Add();
                        Word.Range minPaymentRange = minPaymentParagraph.Range;
                        minPaymentRange.Text = $"Самый дешевый платеж {minPayment.Name} за {(minPayment.Price * minPayment.Num).ToString("N2")} руб. от {minPayment.Date.ToString("dd.MM.yyyy")}";
                        minPaymentParagraph.set_Style("Подзаголовок");
                        minPaymentRange.Font.Color = Word.WdColor.wdColorDarkGreen;
                        minPaymentRange.InsertParagraphAfter();
                    }

                    // Разрыв страницы
                    if (user != allUsers.LastOrDefault())
                    {
                        document.Words.Last.InsertBreak(Word.WdBreakType.wdPageBreak);
                    }
                }

                // Колонтитулы
                foreach (Word.Section section in document.Sections)
                {
                    // Нижний колонтитул (Номер страницы)
                    Word.HeaderFooter footer = section.Footers[Word.WdHeaderFooterIndex.wdHeaderFooterPrimary];
                    footer.PageNumbers.Add(Word.WdPageNumberAlignment.wdAlignPageNumberCenter);

                    // Верхний колонтитул (Дата)
                    Word.Range headerRange = section.Headers[Word.WdHeaderFooterIndex.wdHeaderFooterPrimary].Range;
                    headerRange.Text = DateTime.Now.ToString("dd.MM.yyyy");
                    headerRange.ParagraphFormat.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;
                    headerRange.Font.ColorIndex = Word.WdColorIndex.wdBlack;
                    headerRange.Font.Size = 10;
                }

                // (Путь сохранения из методички. Рекомендуется заменить на SaveFileDialog)
                string savePath = @"C:\Users\Mekhty\Downloads\Payments.docx";
                document.SaveAs2(savePath);
                document.SaveAs2(@"C:\Users\Mekhty\Downloads\Payments.pdf", Word.WdExportFormat.wdExportFormatPDF);

                application.Visible = true;

                MessageBox.Show($"Отчеты успешно сохранены по пути: {savePath}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте в Word:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                if (application != null)
                {
                    application.Quit(false, Missing.Value, Missing.Value);
                }
            }
            finally
            {
                // Освобождение COM-объектов
                if (document != null) Marshal.ReleaseComObject(document);
                if (application != null) Marshal.ReleaseComObject(application);
            }
        }

        // 🔽 (Шаг 14) Обработчик для кнопки экспорта в Excel
        private void ButtonExcel_Click(object sender, RoutedEventArgs e)
        {
            var allUsers = Entities.GetContext().Users.ToList().OrderBy(u => u.FIO).ToList();

            Excel.Application application = null;
            Excel.Workbook workbook = null;

            try
            {
                application = new Excel.Application();
                application.SheetsInNewWorkbook = allUsers.Count();
                workbook = application.Workbooks.Add(Type.Missing);

                for (int i = 0; i < allUsers.Count(); i++)
                {
                    int startRowIndex = 1;
                    Excel.Worksheet worksheet = (Excel.Worksheet)application.Worksheets.Item[i + 1];
                    worksheet.Name = allUsers[i].FIO;

                    // Заголовки столбцов
                    worksheet.Cells[startRowIndex, 1] = "Дата платежа";
                    worksheet.Cells[startRowIndex, 2] = "Название";
                    worksheet.Cells[startRowIndex, 3] = "Стоимость";
                    worksheet.Cells[startRowIndex, 4] = "Количество";
                    worksheet.Cells[startRowIndex, 5] = "Сумма";

                    Excel.Range columnHeaderRange = worksheet.Range[worksheet.Cells[1, 1], worksheet.Cells[1, 5]];
                    columnHeaderRange.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
                    columnHeaderRange.Font.Bold = true;
                    startRowIndex++;

                    var userCategories = allUsers[i].Payments.OrderBy(u => u.Date)
                                                .GroupBy(u => u.Category)
                                                .OrderBy(u => u.Key.Name);

                    foreach (var groupCategory in userCategories)
                    {
                        // Название категории
                        Excel.Range headerRange = worksheet.Range[worksheet.Cells[startRowIndex, 1], worksheet.Cells[startRowIndex, 5]];
                        headerRange.Merge();
                        headerRange.Value = groupCategory.Key.Name;
                        headerRange.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
                        headerRange.Font.Italic = true;
                        startRowIndex++;

                        // Платежи
                        foreach (var payment in groupCategory)
                        {
                            worksheet.Cells[startRowIndex, 1] = payment.Date.ToString("dd.MM.yyyy");
                            worksheet.Cells[startRowIndex, 2] = payment.Name;
                            worksheet.Cells[startRowIndex, 3] = payment.Price;
                            (worksheet.Cells[startRowIndex, 3] as Excel.Range).NumberFormat = "0.00";
                            worksheet.Cells[startRowIndex, 4] = payment.Num;
                            worksheet.Cells[startRowIndex, 5].Formula = $"=C{startRowIndex}*D{startRowIndex}";
                            (worksheet.Cells[startRowIndex, 5] as Excel.Range).NumberFormat = "0.00";
                            startRowIndex++;
                        }

                        // ИТОГО по категории
                        Excel.Range sumRange = worksheet.Range[worksheet.Cells[startRowIndex, 1], worksheet.Cells[startRowIndex, 4]];
                        sumRange.Merge();
                        sumRange.Value = "ИТОГО:";
                        sumRange.HorizontalAlignment = Excel.XlHAlign.xlHAlignRight;

                        worksheet.Cells[startRowIndex, 5].Formula = $"=SUM(E{startRowIndex - groupCategory.Count()}:E{startRowIndex - 1})";
                        (worksheet.Cells[startRowIndex, 5] as Excel.Range).NumberFormat = "0.00";

                        sumRange.Font.Bold = true;
                        worksheet.Cells[startRowIndex, 5].Font.Bold = true;
                        startRowIndex++;
                    }

                    // Границы
                    Excel.Range rangeBorders = worksheet.Range[worksheet.Cells[1, 1], worksheet.Cells[startRowIndex - 1, 5]];
                    rangeBorders.Borders[Excel.XlBordersIndex.xlEdgeBottom].LineStyle = Excel.XlLineStyle.xlContinuous;
                    rangeBorders.Borders[Excel.XlBordersIndex.xlEdgeLeft].LineStyle = Excel.XlLineStyle.xlContinuous;
                    rangeBorders.Borders[Excel.XlBordersIndex.xlEdgeRight].LineStyle = Excel.XlLineStyle.xlContinuous;
                    rangeBorders.Borders[Excel.XlBordersIndex.xlEdgeTop].LineStyle = Excel.XlLineStyle.xlContinuous;
                    rangeBorders.Borders[Excel.XlBordersIndex.xlInsideHorizontal].LineStyle = Excel.XlLineStyle.xlContinuous;
                    rangeBorders.Borders[Excel.XlBordersIndex.xlInsideVertical].LineStyle = Excel.XlLineStyle.xlContinuous;

                    worksheet.Columns.AutoFit();
                }

                application.Visible = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте в Excel:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                if (workbook != null) workbook.Close(false, Missing.Value, Missing.Value);
                if (application != null) application.Quit();
            }
            finally
            {
                // Освобождение COM-объектов
                if (workbook != null) Marshal.ReleaseComObject(workbook);
                if (application != null) Marshal.ReleaseComObject(application);
            }
        }
    }
}