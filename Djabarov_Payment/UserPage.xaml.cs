using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Djabarov_Payment.Pages;

namespace Djabarov_Payment.Pages
{
    /// <summary>
    /// Страница отображения пользователей с фильтрацией
    /// </summary>
    public partial class UserPage : Page
    {
        public UserPage()
        {
            InitializeComponent();
            var currentUsers = Entities.GetContext().Users.ToList();
            ListUser.ItemsSource = currentUsers;
        }

        /// <summary>
        /// Очистка всех фильтров
        /// </summary>
        private void clearFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            fioFilterTextBox.Text = "";
            sortComboBox.SelectedIndex = 0;
            onlyAdminCheckBox.IsChecked = false;
        }

        /// <summary>
        /// Обработчик изменения текста поиска
        /// </summary>
        private void fioFilterTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateUsers();
        }

        /// <summary>
        /// Обработчик изменения сортировки
        /// </summary>
        private void sortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateUsers();
        }

        /// <summary>
        /// Обработчик включения фильтра по администраторам
        /// </summary>
        private void onlyAdminCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            UpdateUsers();
        }

        /// <summary>
        /// Обработчик выключения фильтра по администраторам
        /// </summary>
        private void onlyAdminCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            UpdateUsers();
        }

        /// <summary>
        /// Метод обновления списка пользователей с применением фильтров
        /// </summary>
        private void UpdateUsers()
        {
            if (!IsInitialized)
            {
                return;
            }

            try
            {
                List<User> currentUsers = Entities.GetContext().Users.ToList();

                // Фильтрация по ФИО
                if (!string.IsNullOrWhiteSpace(fioFilterTextBox.Text))
                {
                    currentUsers = currentUsers.Where(x =>
                        x.FIO.ToLower().Contains(fioFilterTextBox.Text.ToLower())).ToList();
                }

                // Фильтрация по роли
                if (onlyAdminCheckBox.IsChecked.Value)
                {
                    currentUsers = currentUsers.Where(x => x.Role == "Admin").ToList();
                }

                // Сортировка по ФИО
                ListUser.ItemsSource = (sortComboBox.SelectedIndex == 0) ?
                    currentUsers.OrderBy(x => x.FIO).ToList() :
                    currentUsers.OrderByDescending(x => x.FIO).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении списка: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}