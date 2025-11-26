using System;
using System.Windows;
using CharityApp.Services;
using CharityApp.Models;

namespace CharityApp
{
    public partial class EditProfileWindow : Window
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        private readonly User _user;

        public EditProfileWindow(User user)
        {
            InitializeComponent();
            _user = user ?? throw new ArgumentNullException(nameof(user));
            FullNameTextBox.Text = _user.FullName;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
            {
                MessageBox.Show("Введите полное имя!");
                return;
            }
            try
            {
                _user.FullName = FullNameTextBox.Text;
                _dbService.UpdateUser(_user, _user);
                MessageBox.Show("Профиль обновлён!");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления профиля: {ex.Message}");
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}