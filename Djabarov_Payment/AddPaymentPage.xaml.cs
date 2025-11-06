using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace Djabarov_Payment.Pages
{
    /// <summary>
    /// Страница добавления/редактирования платежа
    /// </summary>
    public partial class AddPaymentPage : Page
    {
        private Payment _currentPayment = new Payment();

        public AddPaymentPage(Payment selectedPayment)
        {
            InitializeComponent();

            // Загрузка списков пользователей и категорий
            CBCategory.ItemsSource = Entities.GetContext().Category.ToList();
            CBCategory.DisplayMemberPath = "Name";

            CBUser.ItemsSource = Entities.GetContext().Users.ToList();
            CBUser.DisplayMemberPath = "FIO";

            if (selectedPayment != null)
                _currentPayment = selectedPayment;
            else
                _currentPayment.Date = DateTime.Now; // Устанавливаем текущую дату по умолчанию

            DataContext = _currentPayment;
        }

        /// <summary>
        /// Сохранение платежа
        /// </summary>
        private void ButtonSave_Click(object sender, RoutedEventArgs e)
        {
            StringBuilder errors = new StringBuilder();

            if (string.IsNullOrWhiteSpace(_currentPayment.Name))
                errors.AppendLine("Укажите название платежа!");

            if (_currentPayment.Date == DateTime.MinValue)
                errors.AppendLine("Укажите дату!");

            if (_currentPayment.Num <= 0)
                errors.AppendLine("Укажите корректное количество!");

            if (_currentPayment.Price <= 0)
                errors.AppendLine("Укажите корректную цену!");

            if (_currentPayment.UserID == 0)
                errors.AppendLine("Выберите пользователя!");

            if (_currentPayment.CategoryID == 0)
                errors.AppendLine("Выберите категорию!");

            if (errors.Length > 0)
            {
                MessageBox.Show(errors.ToString(), "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_currentPayment.ID == 0)
                Entities.GetContext().Payment.Add(_currentPayment);

            try
            {
                Entities.GetContext().SaveChanges();
                MessageBox.Show("Данные успешно сохранены!",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Очистка полей формы
        /// </summary>
        private void ButtonClean_Click(object sender, RoutedEventArgs e)
        {
            TBPaymentName.Text = "";
            TBAmount.Text = "";
            TBCount.Text = "";
            DPDate.SelectedDate = null;
            CBCategory.SelectedIndex = -1;
            CBUser.SelectedIndex = -1;
        }
    }
}