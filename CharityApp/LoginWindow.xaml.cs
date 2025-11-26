using System;
using System.Windows;
using System.Windows.Controls;
using CharityApp.Services;
using CharityApp.Models;
using MySql.Data.MySqlClient;

namespace CharityApp
{
    public partial class LoginWindow : Window
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        private bool _isPasswordVisible = false;

        public LoginWindow()
        {
            InitializeComponent();
            UsernameTextBox_TextChanged(null, null);
            PasswordBox_PasswordChanged(null, null);
        }

        private void UsernameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UsernamePlaceholder.Visibility = string.IsNullOrEmpty(UsernameTextBox.Text) ? Visibility.Visible : Visibility.Hidden;
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordBox.Password) ? Visibility.Visible : Visibility.Hidden;
            if (!_isPasswordVisible)
            {
                PasswordTextBox.Text = PasswordBox.Password; // Синхронизация с TextBox
            }
        }

        private void PasswordTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isPasswordVisible)
            {
                PasswordBox.Password = PasswordTextBox.Text; // Синхронизация с PasswordBox
                PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordTextBox.Text) ? Visibility.Visible : Visibility.Hidden;
            }
        }

        private void TogglePasswordVisibilityBtn_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;
            if (_isPasswordVisible)
            {
                PasswordBox.Visibility = Visibility.Collapsed;
                PasswordTextBox.Visibility = Visibility.Visible;
                PasswordTextBox.Text = PasswordBox.Password;
                TogglePasswordVisibilityBtn.Content = "👁‍🗨"; // Иконка для скрытия пароля
            }
            else
            {
                PasswordBox.Visibility = Visibility.Visible;
                PasswordTextBox.Visibility = Visibility.Collapsed;
                PasswordBox.Password = PasswordTextBox.Text;
                TogglePasswordVisibilityBtn.Content = "👁"; // Иконка для показа пароля
            }
        }

        private bool IsUsernameTaken(string username)
        {
            try
            {
                using (var conn = new MySqlConnection(_dbService.GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM users WHERE username = @username", conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка проверки логина: {ex.Message}");
                return false;
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string password = _isPasswordVisible ? PasswordTextBox.Text : PasswordBox.Password;
                var user = _dbService.AuthenticateUser(UsernameTextBox.Text, password);
                if (user != null)
                {
                    var mainWindow = new MainWindow(user);
                    mainWindow.Show();
                    Close();
                }
                else
                {
                    MessageBox.Show("Неверные данные!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка входа: {ex.Message}");
            }
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UsernameTextBox.Text) || (_isPasswordVisible ? string.IsNullOrWhiteSpace(PasswordTextBox.Text) : string.IsNullOrWhiteSpace(PasswordBox.Password)))
            {
                MessageBox.Show("Заполните все поля!");
                return;
            }
            if (UsernameTextBox.Text.Length < 3 || (_isPasswordVisible ? PasswordTextBox.Text.Length < 6 : PasswordBox.Password.Length < 6))
            {
                MessageBox.Show("Логин должен быть не короче 3 символов, пароль — не короче 6!");
                return;
            }
            if (IsUsernameTaken(UsernameTextBox.Text))
            {
                MessageBox.Show("Логин уже занят!");
                return;
            }
            try
            {
                string password = _isPasswordVisible ? PasswordTextBox.Text : PasswordBox.Password;
                _dbService.RegisterUser(UsernameTextBox.Text, password);
                MessageBox.Show("Зарегистрировано!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка регистрации: {ex.Message}");
            }
        }
    }
}