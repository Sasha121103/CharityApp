using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using CharityApp.Models;
using CharityApp.Services;
using Microsoft.Win32;

namespace CharityApp.Views
{
    public partial class UserProfilePage : Page
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        private readonly User _currentUser;
        public ObservableCollection<UserAction> Actions { get; set; }
        public ObservableCollection<Review> Reviews { get; set; }
        public ObservableCollection<Review> AllReviews { get; set; }

        public UserProfilePage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            Actions = new ObservableCollection<UserAction>();
            Reviews = new ObservableCollection<Review>();
            AllReviews = new ObservableCollection<Review>();
            ReviewsListView.ItemsSource = Reviews;
            AllReviewsListView.ItemsSource = AllReviews;
            LoadProfileData();
        }

        private void LoadProfileData()
        {
            try
            {
                UserFullName.Text = _currentUser.FullName;
                UserUsername.Text = $"@{_currentUser.Username}";
                UserRole.Text = $"Роль: {_currentUser.Role}";
                if (!string.IsNullOrEmpty(_currentUser.PhotoPath))
                {
                    try
                    {
                        UserPhoto.Source = new BitmapImage(new Uri(_currentUser.PhotoPath));
                    }
                    catch
                    {
                        UserPhoto.Source = null;
                    }
                }
                else
                {
                    UserPhoto.Source = null;
                }
                LoadReviews();
                if (_currentUser.Role == "admin")
                {
                    AllReviewsTab.Visibility = Visibility.Visible;
                    LoadAllReviews();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профиля: {ex.Message}");
            }
        }

        private void LoadReviews()
        {
            try
            {
                Reviews.Clear();
                var reviews = _dbService.GetReviewsForUser(_currentUser.Id);
                foreach (var review in reviews)
                {
                    review.IsAdmin = false;
                    Reviews.Add(review);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки отзывов: {ex.Message}");
            }
        }

        private void LoadAllReviews()
        {
            try
            {
                AllReviews.Clear();
                var reviews = _dbService.GetAllReviews();
                foreach (var review in reviews)
                {
                    review.IsAdmin = true;
                    AllReviews.Add(review);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки всех отзывов: {ex.Message}");
            }
        }

        private void AddPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg, *.jpeg, *.png)|*.jpg;*.jpeg;*.png",
                Title = "Выберите фото"
            };
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    _currentUser.PhotoPath = openFileDialog.FileName;
                    _dbService.UpdateUser(_currentUser, _currentUser);
                    LoadProfileData();
                    MessageBox.Show("Фото добавлено!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления фото: {ex.Message}");
                }
            }
        }

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var editWindow = new EditProfileWindow(_currentUser);
                editWindow.ShowDialog();
                LoadProfileData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка открытия редактирования: {ex.Message}");
            }
        }

        private void AddReviewButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var reviewWindow = new ReviewWindow(_currentUser.Id);
                reviewWindow.ShowDialog();
                LoadReviews();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка открытия окна отзыва: {ex.Message}");
            }
        }

        private void DeleteReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (ReviewsListView.SelectedItem is Review selectedReview)
            {
                if (MessageBox.Show("Удалить отзыв?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        _dbService.DeleteReview(selectedReview.Id, _currentUser);
                        LoadReviews();
                        MessageBox.Show("Отзыв удалён!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления отзыва: {ex.Message}");
                    }
                }
            }
        }

        private void DeleteAllReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (AllReviewsListView.SelectedItem is Review selectedReview && _currentUser.Role == "admin")
            {
                if (MessageBox.Show("Удалить отзыв?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        _dbService.DeleteReview(selectedReview.Id, _currentUser);
                        LoadAllReviews();
                        MessageBox.Show("Отзыв удалён!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления отзыва: {ex.Message}");
                    }
                }
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                Window.GetWindow(this).Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка выхода: {ex.Message}");
            }
        }
    }
}