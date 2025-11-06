using System;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Djabarov_Payment.Pages
{
    public partial class RegPage : Page
    {
        private string currentCaptcha = "";

        public RegPage()
        {
            InitializeComponent();
            comboBxRole.SelectedIndex = 0;
            GenerateCaptcha();
        }

        // 🔐 Хэширование пароля SHA1
        public static string GetHash(string password)
        {
            using (var hash = SHA1.Create())
            {
                return string.Concat(hash.ComputeHash(Encoding.UTF8.GetBytes(password))
                    .Select(x => x.ToString("X2")));
            }
        }

        // 🎨 Генерация капчи (WPF, без System.Drawing)
        private void GenerateCaptcha()
        {
            string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            Random rand = new Random();
            currentCaptcha = new string(Enumerable.Range(0, 5)
                .Select(x => chars[rand.Next(chars.Length)]).ToArray());

            int width = 120;
            int height = 40;

            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));

                // шум (линии)
                for (int i = 0; i < 5; i++)
                {
                    dc.DrawLine(
                        new Pen(new SolidColorBrush(Color.FromRgb(
                            (byte)rand.Next(255), (byte)rand.Next(255), (byte)rand.Next(255))), 1),
                        new Point(rand.Next(width), rand.Next(height)),
                        new Point(rand.Next(width), rand.Next(height)));
                }

                // текст капчи
                FormattedText text = new FormattedText(
                    currentCaptcha,
                    System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Arial"),
                    24,
                    Brushes.Black,
                    1.25);

                dc.DrawText(text, new Point(10, 5));
            }

            RenderTargetBitmap bmp = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            imgCaptcha.Source = bmp;
        }

        // 🔁 Обновить капчу
        private void BtnRefreshCaptcha_Click(object sender, RoutedEventArgs e)
        {
            GenerateCaptcha();
            txtCaptchaInput.Clear();
        }

        // 🧾 Кнопка регистрации
        private void regButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверка капчи
            if (txtCaptchaInput.Text.Trim().ToUpper() != currentCaptcha.ToUpper())
            {
                MessageBox.Show("Неверно введена капча!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtCaptchaInput.Clear();
                GenerateCaptcha();
                return;
            }

            // Проверка заполнения всех полей
            if (string.IsNullOrEmpty(txtbxLog.Text) ||
                string.IsNullOrEmpty(txtbxFIO.Text) ||
                string.IsNullOrEmpty(passBxFrst.Password) ||
                string.IsNullOrEmpty(passBxScnd.Password))
            {
                MessageBox.Show("Заполните все поля!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка существующего логина
            using (var db = new Entities())
            {
                var existingUser = db.Users
                    .AsNoTracking()
                    .FirstOrDefault(u => u.Login == txtbxLog.Text);

                if (existingUser != null)
                {
                    MessageBox.Show("Пользователь с таким логином уже существует!",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }

            // Проверка пароля
            if (passBxFrst.Password.Length < 6)
            {
                MessageBox.Show("Пароль слишком короткий (минимум 6 символов)!",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool en = true;
            bool number = false;

            foreach (char c in passBxFrst.Password)
            {
                if (char.IsDigit(c)) number = true;
                else if (!(c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z')) en = false;
            }

            if (!en)
            {
                MessageBox.Show("Используйте только английские буквы!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!number)
            {
                MessageBox.Show("Добавьте хотя бы одну цифру в пароль!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (passBxFrst.Password != passBxScnd.Password)
            {
                MessageBox.Show("Пароли не совпадают!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ✅ Добавление пользователя
            using (var db = new Entities())
            {
                User newUser = new User
                {
                    FIO = txtbxFIO.Text,
                    Login = txtbxLog.Text,
                    Password = GetHash(passBxFrst.Password),
                    Role = comboBxRole.Text
                };

                db.Users.Add(newUser);
                db.SaveChanges();
            }

            MessageBox.Show("Пользователь успешно зарегистрирован!",
                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            NavigationService?.Navigate(new AuthPage());
        }

        // 🔹 Обновление placeholder'ов
        private void txtbxLog_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblLogHitn.Visibility = txtbxLog.Text.Length > 0 ? Visibility.Hidden : Visibility.Visible;
        }

        private void passBxFrst_PasswordChanged(object sender, RoutedEventArgs e)
        {
            lblPassHitn.Visibility = passBxFrst.Password.Length > 0 ? Visibility.Hidden : Visibility.Visible;
        }

        private void passBxScnd_PasswordChanged(object sender, RoutedEventArgs e)
        {
            lblPassSecHitn.Visibility = passBxScnd.Password.Length > 0 ? Visibility.Hidden : Visibility.Visible;
        }

        private void txtbxFIO_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblFioHitn.Visibility = txtbxFIO.Text.Length > 0 ? Visibility.Hidden : Visibility.Visible;
        }

        private void txtCaptchaInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblCaptchaHint.Visibility = txtCaptchaInput.Text.Length > 0 ? Visibility.Hidden : Visibility.Visible;
        }

        private void lblLogHitn_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => txtbxLog.Focus();
        private void lblPassHitn_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => passBxFrst.Focus();
        private void lblPassSecHitn_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => passBxScnd.Focus();
        private void lblFioHitn_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => txtbxFIO.Focus();
        private void lblCaptchaHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => txtCaptchaInput.Focus();
    }
}