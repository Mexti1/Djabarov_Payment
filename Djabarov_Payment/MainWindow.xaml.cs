using System;
using System.Windows;
using System.Windows.Controls; // Убедитесь, что это есть
using System.Windows.Navigation; // Убедитесь, что это есть
using System.Windows.Threading;
using Djabarov_Payment.Pages;

namespace Djabarov_Payment
{
    /// <summary>
    /// Главное окно приложения
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new AuthPage());
            // (Не нужно дублировать событие здесь, если вы добавили его в XAML)
            // MainFrame.Navigated += MainFrame_Navigated; 
        }

        /// <summary>
        /// Обработчик загрузки окна - инициализация таймера для отображения времени
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var timer = new DispatcherTimer();
            timer.Interval = new TimeSpan(0, 0, 1);
            timer.IsEnabled = true;
            timer.Tick += (o, t) => { DateTimeNow.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"); };
            timer.Start();
        }

        /// <summary>
        /// Обработчик закрытия окна с подтверждением
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (MessageBox.Show("Вы действительно хотите закрыть приложение?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) == MessageBoxResult.No)
            {
                e.Cancel = true;
            }
            else
            {
                e.Cancel = false;
            }
        }

        /// <summary>
        /// Обработчик кнопки "Назад"
        /// </summary>
        private void ButtonBack_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        
        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            // Проверяем, что во Frame есть контент и это Page
            if (MainFrame.Content is Page page)
            {
                // Устанавливаем Title окна, используя Title страницы
                this.Title = "Система учета платежей - " + page.Title;
            }
            else
            {
                this.Title = "Система учета платежей";
            }
        }
    }
}