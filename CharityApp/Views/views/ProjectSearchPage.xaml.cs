using CharityApp.Models;
using CharityApp.Services;
using Microsoft.VisualBasic;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CharityApp.Views
{
    public partial class ProjectSearchPage : Page
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        private readonly User _currentUser;
        private Project _selectedProject;
        public ObservableCollection<Project> Projects { get; set; }

        public ProjectSearchPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            Projects = new ObservableCollection<Project>();
            ProjectsListView.ItemsSource = Projects;
            UpdateUIVisibility();
            LoadComboBoxes();
            LoadProjects();
        }

        private void LoadComboBoxes()
        {
            try
            {
                ProjectComboBox.ItemsSource = _dbService.GetProjects();
                OrgComboBox.ItemsSource = _dbService.GetOrganizations();
                ProjectComboBox.DisplayMemberPath = "Name";
                ProjectComboBox.SelectedValuePath = "Id";
                OrgComboBox.DisplayMemberPath = "Name";
                OrgComboBox.SelectedValuePath = "Id";
                ProjectComboBox.SelectedIndex = -1;
                OrgComboBox.SelectedIndex = -1;

                var cities = _dbService.GetProjects().Select(p => p.City).Distinct().ToList();
                CityComboBox.ItemsSource = cities;
                CityComboBox.SelectedIndex = -1;

                System.Diagnostics.Debug.WriteLine($"LoadComboBoxes: Projects={ProjectComboBox.Items.Count}, Orgs={OrgComboBox.Items.Count}, Cities={CityComboBox.Items.Count}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки данных ComboBox: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private void UpdateUIVisibility()
        {
            bool isAdmin = _currentUser.Role == "admin";
            bool isProjectSelected = _selectedProject != null;
            System.Diagnostics.Debug.WriteLine($"UpdateUIVisibility: isAdmin={isAdmin}, isProjectSelected={isProjectSelected}");

            AddButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            EditButton.Visibility = isAdmin && isProjectSelected ? Visibility.Visible : Visibility.Collapsed;
            EditButton.IsEnabled = isAdmin && isProjectSelected;
            DeleteButton.Visibility = isAdmin && isProjectSelected ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.IsEnabled = isAdmin && isProjectSelected;
        }

        private void LoadProjects()
        {
            try
            {
                Projects.Clear();
                var projects = _dbService.GetProjects();
                if (ProjectComboBox.SelectedItem != null)
                {
                    projects = projects.Where(p => p.Id == (int)ProjectComboBox.SelectedValue).ToList();
                }
                if (OrgComboBox.SelectedItem != null)
                {
                    projects = projects.Where(p => p.OrgId == (int)OrgComboBox.SelectedValue).ToList();
                }
                if (CityComboBox.SelectedItem != null)
                {
                    projects = projects.Where(p => p.City == CityComboBox.SelectedItem.ToString()).ToList();
                }
                foreach (var proj in projects) Projects.Add(proj);
                System.Diagnostics.Debug.WriteLine($"LoadProjects: Loaded {projects.Count} projects");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки проектов: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки проектов: {ex.Message}");
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            LoadProjects();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ProjectComboBox.SelectedIndex = -1;
            OrgComboBox.SelectedIndex = -1;
            CityComboBox.SelectedIndex = -1;
            LoadProjects();
        }

        private void ProjectsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedProject = ProjectsListView.SelectedItem as Project;
            System.Diagnostics.Debug.WriteLine($"SelectionChanged: _selectedProject = {(_selectedProject != null ? _selectedProject.Name : "null")}");
            UpdateUIVisibility();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUser.Role != "admin") return;
            string name = Interaction.InputBox("Название проекта:", "Добавить");
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Название не может быть пустым!");
                return;
            }
            string desc = Interaction.InputBox("Описание:", "Добавить");
            string orgIdStr = Interaction.InputBox("ID организации:", "Добавить");
            string volunteersNeededStr = Interaction.InputBox("Нужны волонтёры:", "Добавить");
            string city = Interaction.InputBox("Город:", "Добавить");
            string address = Interaction.InputBox("Адрес:", "Добавить");
            string postalIndexStr = Interaction.InputBox("Почтовый индекс:", "Добавить");
            string ratingStr = Interaction.InputBox("Рейтинг (0-5):", "Добавить", "0");

            if (!int.TryParse(orgIdStr, out int orgId))
            {
                MessageBox.Show("Неверный ID организации!");
                return;
            }
            int volunteersNeeded = int.TryParse(volunteersNeededStr, out int vn) ? vn : 0;
            int postalIndex = int.TryParse(postalIndexStr, out int pi) ? pi : 0;
            double rating = double.TryParse(ratingStr, out double r) ? Math.Max(0.0, Math.Min(5.0, r)) : 0.0;

            var project = new Project
            {
                Name = name,
                Description = desc,
                OrgId = orgId,
                VolunteersNeeded = volunteersNeeded,
                City = city,
                Address = address,
                PostalIndex = postalIndex,
                Rating = rating
            };
            try
            {
                _dbService.AddProject(project, _currentUser);
                _dbService.LogUserAction(_currentUser.Id, "add_project", project.Id, "project");
                LoadProjects();
                MessageBox.Show("Проект добавлен!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка добавления проекта: {ex.Message}");
                MessageBox.Show($"Ошибка добавления: {ex.Message}");
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProject == null || _currentUser.Role != "admin")
            {
                System.Diagnostics.Debug.WriteLine("EditButton_Click: Условия не выполнены");
                return;
            }
            string name = Interaction.InputBox("Новое название:", "Редактировать", _selectedProject.Name);
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Название не может быть пустым!");
                return;
            }
            string desc = Interaction.InputBox("Новое описание:", "Редактировать", _selectedProject.Description);
            string orgIdStr = Interaction.InputBox("Новый ID организации:", "Редактировать", _selectedProject.OrgId.ToString());
            string volunteersNeededStr = Interaction.InputBox("Нужны волонтёры:", "Редактировать", _selectedProject.VolunteersNeeded.ToString());
            string city = Interaction.InputBox("Новый город:", "Редактировать", _selectedProject.City);
            string address = Interaction.InputBox("Новый адрес:", "Редактировать", _selectedProject.Address);
            string postalIndexStr = Interaction.InputBox("Новый почтовый индекс:", "Редактировать", _selectedProject.PostalIndex.ToString());
            string ratingStr = Interaction.InputBox("Новый рейтинг (0-5):", "Редактировать", _selectedProject.Rating.ToString());

            _selectedProject.Name = name;
            _selectedProject.Description = desc;
            _selectedProject.OrgId = int.TryParse(orgIdStr, out int id) ? id : _selectedProject.OrgId;
            _selectedProject.VolunteersNeeded = int.TryParse(volunteersNeededStr, out int vn) ? vn : _selectedProject.VolunteersNeeded;
            _selectedProject.City = city;
            _selectedProject.Address = address;
            _selectedProject.PostalIndex = int.TryParse(postalIndexStr, out int pi) ? pi : _selectedProject.PostalIndex;
            _selectedProject.Rating = double.TryParse(ratingStr, out double r) ? Math.Max(0.0, Math.Min(5.0, r)) : _selectedProject.Rating;

            try
            {
                _dbService.UpdateProject(_selectedProject, _currentUser);
                _dbService.LogUserAction(_currentUser.Id, "edit_project", _selectedProject.Id, "project");
                LoadProjects();
                MessageBox.Show("Проект обновлён!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления проекта: {ex.Message}");
                MessageBox.Show($"Ошибка обновления: {ex.Message}");
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProject == null || _currentUser.Role != "admin")
            {
                System.Diagnostics.Debug.WriteLine("DeleteButton_Click: Условия не выполнены");
                return;
            }
            if (MessageBox.Show("Удалить проект?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    _dbService.LogUserAction(_currentUser.Id, "delete_project", _selectedProject.Id, "project");
                    _dbService.DeleteProject(_selectedProject.Id, _currentUser);
                    LoadProjects();
                    MessageBox.Show("Проект удалён!");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка удаления проекта: {ex.Message}");
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }

        private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
        {
            if (Projects.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта!");
                return;
            }
            try
            {
                string fileName = "Projects.csv";
                using (var writer = new StreamWriter(fileName, false, Encoding.UTF8))
                {
                    writer.WriteLine("Название;Описание;ID Организации;Нужны волонтёры;Город;Адрес;Индекс;Рейтинг");
                    foreach (var proj in Projects)
                    {
                        string name = $"\"{proj.Name?.Replace("\"", "\"\"") ?? ""}\"";
                        string description = $"\"{proj.Description?.Replace("\"", "\"\"") ?? ""}\"";
                        string city = $"\"{proj.City?.Replace("\"", "\"\"") ?? ""}\"";
                        string address = $"\"{proj.Address?.Replace("\"", "\"\"") ?? ""}\"";
                        writer.WriteLine($"{name};{description};{proj.OrgId};{proj.VolunteersNeeded};{city};{address};{proj.PostalIndex};{proj.Rating:F1}");
                    }
                }
                MessageBox.Show($"Экспорт в {fileName} завершён!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка экспорта: {ex.Message}");
                MessageBox.Show($"Ошибка экспорта: {ex.Message}");
            }
        }

        private void AddReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProject != null)
            {
                string reviewText = Interaction.InputBox("Текст отзыва:", "Добавить отзыв");
                if (string.IsNullOrWhiteSpace(reviewText))
                {
                    MessageBox.Show("Текст отзыва не может быть пустым!");
                    return;
                }
                string ratingStr = Interaction.InputBox("Рейтинг (0-5):", "Добавить отзыв", "0");
                if (!double.TryParse(ratingStr, out double rating) || rating < 0 || rating > 5)
                {
                    MessageBox.Show("Рейтинг должен быть от 0 до 5!");
                    return;
                }

                var review = new Review
                {
                    UserId = _currentUser.Id,
                    EntityId = _selectedProject.Id,
                    EntityType = "project",
                    ReviewText = reviewText,
                    Rating = rating,
                    Timestamp = DateTime.Now
                };
                try
                {
                    _dbService.AddReview(review);
                    _dbService.LogUserAction(_currentUser.Id, "add_review", _selectedProject.Id, "project");
                    LoadProjects();
                    MessageBox.Show("Отзыв добавлен!");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка добавления отзыва: {ex.Message}");
                    MessageBox.Show($"Ошибка добавления отзыва: {ex.Message}");
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("AddReviewButton_Click: Проект не выбран");
                MessageBox.Show("Выберите проект для добавления отзыва!");
            }
        }
    }
}