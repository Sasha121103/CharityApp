using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CharityApp.Services;
using CharityApp.Models;

namespace CharityApp
{
    public partial class ReviewWindow : Window
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        private readonly int _currentUserId;
        private readonly ObservableCollection<Organization> _organizations = new ObservableCollection<Organization>();
        private readonly ObservableCollection<Project> _projects = new ObservableCollection<Project>();

        public ReviewWindow(int userId)
        {
            InitializeComponent();
            _currentUserId = userId;
            EntityTypeComboBox.SelectedIndex = 0;
            EntityTypeComboBox_SelectionChanged(null, null);
        }

        private void EntityTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                var selectedType = (EntityTypeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                if (selectedType == "organization")
                {
                    EntityNameComboBox.ItemsSource = _organizations;
                    EntityNameComboBox.DisplayMemberPath = "Name";
                    EntityNameComboBox.SelectedValuePath = "Id";
                    LoadOrganizations();
                }
                else if (selectedType == "project")
                {
                    EntityNameComboBox.ItemsSource = _projects;
                    EntityNameComboBox.DisplayMemberPath = "Name";
                    EntityNameComboBox.SelectedValuePath = "Id";
                    LoadProjects();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private void LoadOrganizations()
        {
            try
            {
                _organizations.Clear();
                var orgs = _dbService.GetOrganizations();
                foreach (var org in orgs) _organizations.Add(org);
                if (_organizations.Count > 0) EntityNameComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки организаций: {ex.Message}");
            }
        }

        private void LoadProjects()
        {
            try
            {
                _projects.Clear();
                var prjs = _dbService.GetProjects();
                foreach (var prj in prjs) _projects.Add(prj);
                if (_projects.Count > 0) EntityNameComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки проектов: {ex.Message}");
            }
        }

        private void SaveReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ReviewTextTextBox.Text) || EntityNameComboBox.SelectedItem == null)
            {
                MessageBox.Show("Заполните все поля!");
                return;
            }
            if (!double.TryParse(RatingTextBox.Text, out double rating) || rating < 0 || rating > 5)
            {
                MessageBox.Show("Рейтинг должен быть от 0 до 5!");
                return;
            }

            var selectedType = (EntityTypeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
            int entityId = (int)EntityNameComboBox.SelectedValue;

            try
            {
                bool entityExists = selectedType == "organization"
                    ? _dbService.GetOrganizationById(entityId) != null
                    : _dbService.GetProjects().Any(p => p.Id == entityId);

                if (!entityExists)
                {
                    MessageBox.Show($"Выбранная {selectedType} не существует!");
                    return;
                }

                var review = new Review
                {
                    UserId = _currentUserId,
                    EntityId = entityId,
                    EntityType = selectedType,
                    ReviewText = ReviewTextTextBox.Text,
                    Rating = rating,
                    Timestamp = DateTime.Now
                };

                _dbService.AddReview(review);
                _dbService.LogUserAction(_currentUserId, "add_review", entityId, selectedType);
                MessageBox.Show("Отзыв добавлен!");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления отзыва: {ex.Message}");
            }
        }

        private void CancelReviewButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}