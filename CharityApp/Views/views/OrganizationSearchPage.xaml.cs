using CharityApp.Models;
using CharityApp.Services;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CharityApp.Views
{
    public partial class OrganizationSearchPage : Page
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        public ObservableCollection<Organization> Organizations { get; set; }
        private readonly User _currentUser;
        private Organization _selectedOrg;
        private List<Organization> _allOrganizations;

        public OrganizationSearchPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            Organizations = new ObservableCollection<Organization>();
            _allOrganizations = new List<Organization>();
            OrganizationsListView.ItemsSource = Organizations;
            UpdateButtonVisibility();
            LoadAllData();
        }

        private void LoadAllData()
        {
            try
            {
                _allOrganizations = _dbService.GetOrganizations();
                OrganizationComboBox.ItemsSource = _allOrganizations;
                OrganizationComboBox.DisplayMemberPath = "Name";
                OrganizationComboBox.SelectedValuePath = "Id";
                OrganizationComboBox.SelectedIndex = -1;

                var cities = _allOrganizations.Select(o => o.City).Distinct().ToList();
                CityComboBox.ItemsSource = cities;
                CityComboBox.SelectedIndex = -1;

                LoadOrganizations();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки данных: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private void LoadOrganizations()
        {
            try
            {
                Organizations.Clear();
                var orgs = _dbService.GetOrganizations();
                if (OrganizationComboBox.SelectedItem != null)
                {
                    orgs = orgs.Where(o => o.Id == (int)OrganizationComboBox.SelectedValue).ToList();
                }
                if (CityComboBox.SelectedItem != null)
                {
                    orgs = orgs.Where(o => o.City == CityComboBox.SelectedItem.ToString()).ToList();
                }
                foreach (var org in orgs) Organizations.Add(org);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки организаций: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки организаций: {ex.Message}");
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            LoadOrganizations();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            OrganizationComboBox.SelectedIndex = -1;
            CityComboBox.SelectedIndex = -1;
            LoadOrganizations();
        }

        private void OrganizationsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedOrg = OrganizationsListView.SelectedItem as Organization;
            System.Diagnostics.Debug.WriteLine($"SelectionChanged: _selectedOrg = {(_selectedOrg != null ? _selectedOrg.Name : "null")}");
            UpdateButtonVisibility();
        }

        private void OrganizationsListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_selectedOrg != null)
            {
                try
                {
                    var detailWindow = new OrganizationDetailWindow(_selectedOrg, _currentUser);
                    detailWindow.ShowDialog();
                    LoadAllData();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка открытия деталей: {ex.Message}");
                    MessageBox.Show($"Ошибка открытия деталей: {ex.Message}");
                }
            }
        }

        private void UpdateButtonVisibility()
        {
            bool isAdmin = _currentUser.Role == "admin";
            bool isOrgSelected = _selectedOrg != null;
            System.Diagnostics.Debug.WriteLine($"UpdateButtonVisibility: isAdmin={isAdmin}, isOrgSelected={isOrgSelected}");

            AddButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            EditButton.Visibility = isAdmin && isOrgSelected ? Visibility.Visible : Visibility.Collapsed;
            EditButton.IsEnabled = isAdmin && isOrgSelected;
            DeleteButton.Visibility = isAdmin && isOrgSelected ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.IsEnabled = isAdmin && isOrgSelected;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUser.Role != "admin") return;
            string name = Interaction.InputBox("Название организации:", "Добавить");
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Название не может быть пустым!");
                return;
            }
            string city = Interaction.InputBox("Город:", "Добавить");
            string address = Interaction.InputBox("Адрес:", "Добавить");
            string postalIndexStr = Interaction.InputBox("Почтовый индекс:", "Добавить");
            string desc = Interaction.InputBox("Описание:", "Добавить");
            string ratingStr = Interaction.InputBox("Рейтинг (0-5):", "Добавить", "0");

            if (!int.TryParse(postalIndexStr, out int postalIndex))
                postalIndex = 0;
            if (!double.TryParse(ratingStr, out double rating) || rating < 0 || rating > 5)
                rating = 0.0;

            var newOrg = new Organization
            {
                Name = name,
                City = city,
                Address = address,
                PostalIndex = postalIndex,
                Description = desc,
                Rating = rating
            };
            try
            {
                _dbService.AddOrganization(newOrg, _currentUser);
                _dbService.LogUserAction(_currentUser.Id, "add_org", newOrg.Id, "organization");
                LoadAllData();
                MessageBox.Show("Организация добавлена!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка добавления: {ex.Message}");
                MessageBox.Show($"Ошибка добавления: {ex.Message}");
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrg == null || _currentUser.Role != "admin")
            {
                System.Diagnostics.Debug.WriteLine("EditButton_Click: Условия не выполнены");
                return;
            }
            string name = Interaction.InputBox("Новое название:", "Редактировать", _selectedOrg.Name);
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Название не может быть пустым!");
                return;
            }
            string city = Interaction.InputBox("Новый город:", "Редактировать", _selectedOrg.City);
            string address = Interaction.InputBox("Новый адрес:", "Редактировать", _selectedOrg.Address);
            string postalIndexStr = Interaction.InputBox("Новый почтовый индекс:", "Редактировать", _selectedOrg.PostalIndex.ToString());
            string desc = Interaction.InputBox("Новое описание:", "Редактировать", _selectedOrg.Description);
            string ratingStr = Interaction.InputBox("Новый рейтинг (0-5):", "Редактировать", _selectedOrg.Rating.ToString());

            _selectedOrg.Name = name;
            _selectedOrg.City = city;
            _selectedOrg.Address = address;
            _selectedOrg.PostalIndex = int.TryParse(postalIndexStr, out int index) ? index : _selectedOrg.PostalIndex;
            _selectedOrg.Description = desc;
            _selectedOrg.Rating = double.TryParse(ratingStr, out double r) ? Math.Max(0.0, Math.Min(5.0, r)) : _selectedOrg.Rating;

            try
            {
                _dbService.UpdateOrganization(_selectedOrg, _currentUser);
                _dbService.LogUserAction(_currentUser.Id, "edit_org", _selectedOrg.Id, "organization");
                LoadAllData();
                MessageBox.Show("Организация обновлена!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления: {ex.Message}");
                MessageBox.Show($"Ошибка обновления: {ex.Message}");
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrg == null || _currentUser.Role != "admin")
            {
                System.Diagnostics.Debug.WriteLine("DeleteButton_Click: Условия не выполнены");
                return;
            }
            if (MessageBox.Show("Удалить организацию?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    _dbService.LogUserAction(_currentUser.Id, "delete_org", _selectedOrg.Id, "organization");
                    _dbService.DeleteOrganization(_selectedOrg.Id, _currentUser);
                    LoadAllData();
                    MessageBox.Show("Организация удалена!");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка удаления: {ex.Message}");
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }

        private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
        {
            if (Organizations.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта!");
                return;
            }
            try
            {
                string fileName = "Organizations.csv";
                using (var writer = new StreamWriter(fileName, false, Encoding.UTF8))
                {
                    writer.WriteLine("Название;Город;Адрес;Индекс;Описание;Рейтинг");
                    foreach (var org in Organizations)
                    {
                        string name = $"\"{org.Name?.Replace("\"", "\"\"") ?? ""}\"";
                        string city = $"\"{org.City?.Replace("\"", "\"\"") ?? ""}\"";
                        string address = $"\"{org.Address?.Replace("\"", "\"\"") ?? ""}\"";
                        string description = $"\"{org.Description?.Replace("\"", "\"\"") ?? ""}\"";
                        writer.WriteLine($"{name};{city};{address};{org.PostalIndex};{description};{org.Rating:F1}");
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
    }
}