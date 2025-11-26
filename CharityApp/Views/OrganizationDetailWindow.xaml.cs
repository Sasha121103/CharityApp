using CharityApp.Models;
using CharityApp.Services;
using Microsoft.VisualBasic;
using System;
using System.Windows;

namespace CharityApp
{
    public partial class OrganizationDetailWindow : Window
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        private readonly Organization _organization;
        private readonly User _currentUser;

        public OrganizationDetailWindow(Organization org, User currentUser)
        {
            InitializeComponent();
            _organization = org ?? throw new ArgumentNullException(nameof(org));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            LoadDetails();
        }

        private void LoadDetails()
        {
            try
            {
                NameTextBlock.Text = _organization.Name;
                CityTextBlock.Text = _organization.City;
                DescriptionTextBlock.Text = _organization.Description;
                RatingTextBlock.Text = $"Рейтинг: {_organization.Rating:F1}/5 ⭐";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private void UpdateRatingButton_Click(object sender, RoutedEventArgs e)
        {
            string ratingStr = Interaction.InputBox("Новый рейтинг (0-5):", "Обновить рейтинг", _organization.Rating.ToString());
            if (string.IsNullOrWhiteSpace(ratingStr))
            {
                MessageBox.Show("Введите рейтинг!");
                return;
            }
            if (!double.TryParse(ratingStr, out double newRating) || newRating < 0 || newRating > 5)
            {
                MessageBox.Show("Рейтинг должен быть числом от 0 до 5!");
                return;
            }
            try
            {
                _organization.Rating = newRating;
                _dbService.UpdateOrganization(_organization, _currentUser);
                _dbService.LogUserAction(_currentUser.Id, "update_rating_org", _organization.Id, "organization");
                LoadDetails();
                MessageBox.Show("Рейтинг обновлён!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления рейтинга: {ex.Message}");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}