using System;
using System.Windows;
using System.Windows.Navigation;
using CharityApp.Views;
using CharityApp.Models;

namespace CharityApp
{
    public partial class MainWindow : Window
    {
        private readonly User _currentUser;

        public MainWindow(User user)
        {
            InitializeComponent();
            _currentUser = user ?? throw new ArgumentNullException(nameof(user), "Пользователь не может быть null");
            try
            {
                UserLabel.Text = $"Пользователь: {_currentUser.Username}";
                MainFrame.Navigate(new OrganizationSearchPage(_currentUser));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации окна: {ex.Message}");
                Close();
            }
        }

        private void OrganizationsBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MainFrame.Navigate(new OrganizationSearchPage(_currentUser));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка навигации: {ex.Message}");
            }
        }

        private void ProjectsBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MainFrame.Navigate(new ProjectSearchPage(_currentUser));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка навигации: {ex.Message}");
            }
        }

        private void ProfileBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MainFrame.Navigate(new UserProfilePage(_currentUser));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка навигации: {ex.Message}");
            }
        }

        private void MapBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MainFrame.Navigate(new MapPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка навигации: {ex.Message}");
            }
        }

        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Открываем окно авторизации
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                // Закрываем текущее окно
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выходе из системы: {ex.Message}");
            }
        }
    }
}