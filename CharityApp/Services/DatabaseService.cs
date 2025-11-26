using CharityApp.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace CharityApp.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            _connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") ??
                "Server=127.0.0.1;Database=charity;port=3306;Uid=root;Pwd=root;";
        }

        internal string GetConnectionString()
        {
            return _connectionString;
        }

        public User AuthenticateUser(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return null;

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT * FROM users WHERE username = @username AND password = @password", conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", password);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32("id"),
                                    Username = reader.GetString("username"),
                                    FullName = reader.IsDBNull(reader.GetOrdinal("full_name")) ? null : reader.GetString("full_name"),
                                    Role = reader.GetString("role"),
                                    PhotoPath = reader.IsDBNull(reader.GetOrdinal("photo_path")) ? null : reader.GetString("photo_path")
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка аутентификации: {ex.Message}");
                throw new InvalidOperationException("Ошибка аутентификации пользователя", ex);
            }
            return null;
        }

        public void RegisterUser(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Логин и пароль не могут быть пустыми");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("INSERT INTO users (username, password, role) VALUES (@username, @password, 'user')", conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", password);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка регистрации: {ex.Message}");
                throw new InvalidOperationException("Не удалось зарегистрировать пользователя", ex);
            }
        }

        public void AddOrganization(Organization org, User user)
        {
            if (org == null) throw new ArgumentNullException(nameof(org));
            if (user == null || user.Role != "admin") throw new UnauthorizedAccessException("Только администратор может добавлять организации");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "INSERT INTO organizations (name, city, address, postal_index, description, rating) " +
                        "VALUES (@name, @city, @address, @postalIndex, @description, @rating); SELECT LAST_INSERT_ID();", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", org.Name ?? "");
                        cmd.Parameters.AddWithValue("@city", org.City ?? "");
                        cmd.Parameters.AddWithValue("@address", org.Address ?? "");
                        cmd.Parameters.AddWithValue("@postalIndex", org.PostalIndex);
                        cmd.Parameters.AddWithValue("@description", org.Description ?? "");
                        cmd.Parameters.AddWithValue("@rating", org.Rating);
                        org.Id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка добавления организации: {ex.Message}");
                throw new InvalidOperationException("Ошибка добавления организации", ex);
            }
        }

        public void UpdateOrganization(Organization org, User user)
        {
            if (org == null) throw new ArgumentNullException(nameof(org));
            if (user == null || user.Role != "admin") throw new UnauthorizedAccessException("Только администратор может обновлять организации");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "UPDATE organizations SET name = @name, city = @city, address = @address, " +
                        "postal_index = @postalIndex, description = @description, rating = @rating WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", org.Id);
                        cmd.Parameters.AddWithValue("@name", org.Name ?? "");
                        cmd.Parameters.AddWithValue("@city", org.City ?? "");
                        cmd.Parameters.AddWithValue("@address", org.Address ?? "");
                        cmd.Parameters.AddWithValue("@postalIndex", org.PostalIndex);
                        cmd.Parameters.AddWithValue("@description", org.Description ?? "");
                        cmd.Parameters.AddWithValue("@rating", org.Rating);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обновления организации: {ex.Message}");
                throw new InvalidOperationException("Ошибка обновления организации", ex);
            }
        }

        public void DeleteOrganization(int id, User user)
        {
            if (user == null || user.Role != "admin") throw new UnauthorizedAccessException("Только администратор может удалять организации");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM organizations WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка удаления организации: {ex.Message}");
                throw new InvalidOperationException("Ошибка удаления организации", ex);
            }
        }

        public void AddProject(Project project, User user)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));
            if (user == null || user.Role != "admin") throw new UnauthorizedAccessException("Только администратор может добавлять проекты");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "INSERT INTO projects (name, description, org_id, volunteers_needed, city, address, postal_index, rating) " +
                        "VALUES (@name, @description, @orgId, @volunteersNeeded, @city, @address, @postalIndex, @rating); SELECT LAST_INSERT_ID();", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", project.Name ?? "");
                        cmd.Parameters.AddWithValue("@description", project.Description ?? "");
                        cmd.Parameters.AddWithValue("@orgId", project.OrgId);
                        cmd.Parameters.AddWithValue("@volunteersNeeded", project.VolunteersNeeded);
                        cmd.Parameters.AddWithValue("@city", project.City ?? "");
                        cmd.Parameters.AddWithValue("@address", project.Address ?? "");
                        cmd.Parameters.AddWithValue("@postalIndex", project.PostalIndex);
                        cmd.Parameters.AddWithValue("@rating", project.Rating);
                        project.Id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка добавления проекта: {ex.Message}");
                throw new InvalidOperationException("Ошибка добавления проекта", ex);
            }
        }

        public void UpdateProject(Project project, User user)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));
            if (user == null || user.Role != "admin") throw new UnauthorizedAccessException("Только администратор может обновлять проекты");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "UPDATE projects SET name = @name, description = @description, org_id = @orgId, " +
                        "volunteers_needed = @volunteersNeeded, city = @city, address = @address, " +
                        "postal_index = @postalIndex, rating = @rating WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", project.Id);
                        cmd.Parameters.AddWithValue("@name", project.Name ?? "");
                        cmd.Parameters.AddWithValue("@description", project.Description ?? "");
                        cmd.Parameters.AddWithValue("@orgId", project.OrgId);
                        cmd.Parameters.AddWithValue("@volunteersNeeded", project.VolunteersNeeded);
                        cmd.Parameters.AddWithValue("@city", project.City ?? "");
                        cmd.Parameters.AddWithValue("@address", project.Address ?? "");
                        cmd.Parameters.AddWithValue("@postalIndex", project.PostalIndex);
                        cmd.Parameters.AddWithValue("@rating", project.Rating);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обновления проекта: {ex.Message}");
                throw new InvalidOperationException("Ошибка обновления проекта", ex);
            }
        }

        public void DeleteProject(int id, User user)
        {
            if (user == null || user.Role != "admin") throw new UnauthorizedAccessException("Только администратор может удалять проекты");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM projects WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка удаления проекта: {ex.Message}");
                throw new InvalidOperationException("Ошибка удаления проекта", ex);
            }
        }

        public void UpdateUser(User user, User currentUser)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (currentUser == null || currentUser.Id != user.Id) throw new UnauthorizedAccessException("Недостаточно прав для обновления профиля");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "UPDATE users SET full_name = @fullName, photo_path = @photoPath WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", user.Id);
                        cmd.Parameters.AddWithValue("@fullName", user.FullName ?? "");
                        cmd.Parameters.AddWithValue("@photoPath", user.PhotoPath ?? "");
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обновления пользователя: {ex.Message}");
                throw new InvalidOperationException("Ошибка обновления пользователя", ex);
            }
        }

        public void AddReview(Review review)
        {
            if (review == null) throw new ArgumentNullException(nameof(review));
            if (string.IsNullOrWhiteSpace(review.EntityType) || (review.EntityType != "organization" && review.EntityType != "project"))
                throw new ArgumentException("Неверный тип сущности");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "INSERT INTO reviews (user_id, entity_id, entity_type, review_text, rating, timestamp) " +
                        "VALUES (@userId, @entityId, @entityType, @reviewText, @rating, @timestamp)", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", review.UserId);
                        cmd.Parameters.AddWithValue("@entityId", review.EntityId);
                        cmd.Parameters.AddWithValue("@entityType", review.EntityType);
                        cmd.Parameters.AddWithValue("@reviewText", review.ReviewText ?? "");
                        cmd.Parameters.AddWithValue("@rating", review.Rating);
                        cmd.Parameters.AddWithValue("@timestamp", review.Timestamp);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка добавления отзыва: {ex.Message}");
                throw new InvalidOperationException("Ошибка добавления отзыва", ex);
            }
        }

        public void DeleteReview(int id, User user)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM reviews WHERE id = @id AND (user_id = @userId OR @isAdmin = 'admin')", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@userId", user.Id);
                        cmd.Parameters.AddWithValue("@isAdmin", user.Role);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка удаления отзыва: {ex.Message}");
                throw new InvalidOperationException("Ошибка удаления отзыва", ex);
            }
        }

        public void ClearUserActions(int userId, User currentUser)
        {
            if (currentUser == null || currentUser.Role != "admin") throw new UnauthorizedAccessException("Только администратор может очищать действия");

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM user_actions WHERE user_id = @userId", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка очистки действий: {ex.Message}");
                throw new InvalidOperationException("Ошибка очистки действий", ex);
            }
        }

        public List<UserAction> GetUserActions(int userId)
        {
            var actions = new List<UserAction>();
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT * FROM user_actions WHERE user_id = @userId", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                actions.Add(new UserAction
                                {
                                    Id = reader.GetInt32("id"),
                                    UserId = reader.GetInt32("user_id"),
                                    ActionType = reader.GetString("action_type"),
                                    EntityId = reader.GetInt32("entity_id"),
                                    EntityType = reader.GetString("entity_type"),
                                    Timestamp = reader.GetDateTime("timestamp")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка получения действий: {ex.Message}");
                throw new InvalidOperationException("Ошибка получения действий", ex);
            }
            return actions;
        }

        public List<Review> GetReviewsForUser(int userId)
        {
            var reviews = new List<Review>();
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT * FROM reviews WHERE user_id = @userId", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                reviews.Add(new Review
                                {
                                    Id = reader.GetInt32("id"),
                                    UserId = reader.GetInt32("user_id"),
                                    EntityId = reader.GetInt32("entity_id"),
                                    EntityType = reader.GetString("entity_type"),
                                    ReviewText = reader.GetString("review_text"),
                                    Rating = reader.GetDouble("rating"),
                                    Timestamp = reader.GetDateTime("timestamp")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка получения отзывов: {ex.Message}");
                throw new InvalidOperationException("Ошибка получения отзывов", ex);
            }
            return reviews;
        }

        public List<Review> GetAllReviews()
        {
            var reviews = new List<Review>();
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT * FROM reviews", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                reviews.Add(new Review
                                {
                                    Id = reader.GetInt32("id"),
                                    UserId = reader.GetInt32("user_id"),
                                    EntityId = reader.GetInt32("entity_id"),
                                    EntityType = reader.GetString("entity_type"),
                                    ReviewText = reader.GetString("review_text"),
                                    Rating = reader.GetDouble("rating"),
                                    Timestamp = reader.GetDateTime("timestamp")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка получения всех отзывов: {ex.Message}");
                throw new InvalidOperationException("Ошибка получения всех отзывов", ex);
            }
            return reviews;
        }

        public List<Organization> GetOrganizations()
        {
            var organizations = new List<Organization>();
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT * FROM organizations", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                organizations.Add(new Organization
                                {
                                    Id = reader.GetInt32("id"),
                                    Name = reader.GetString("name"),
                                    City = reader.GetString("city"),
                                    Address = reader.GetString("address"),
                                    PostalIndex = reader.GetInt32("postal_index"),
                                    Description = reader.GetString("description"),
                                    Rating = reader.GetDouble("rating")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка получения организаций: {ex.Message}");
                throw new InvalidOperationException("Ошибка получения организаций", ex);
            }
            return organizations;
        }

        public Organization GetOrganizationById(int id)
        {
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT * FROM organizations WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Organization
                                {
                                    Id = reader.GetInt32("id"),
                                    Name = reader.GetString("name"),
                                    City = reader.GetString("city"),
                                    Address = reader.GetString("address"),
                                    PostalIndex = reader.GetInt32("postal_index"),
                                    Description = reader.GetString("description"),
                                    Rating = reader.GetDouble("rating")
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка получения организации: {ex.Message}");
                throw new InvalidOperationException("Ошибка получения организации", ex);
            }
            return null;
        }

        public List<Organization> GetOrganizationsForMap()
        {
            return GetOrganizations();
        }

        public List<Project> GetProjects()
        {
            var projects = new List<Project>();
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT * FROM projects", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                projects.Add(new Project
                                {
                                    Id = reader.GetInt32("id"),
                                    Name = reader.GetString("name"),
                                    Description = reader.GetString("description"),
                                    OrgId = reader.GetInt32("org_id"),
                                    VolunteersNeeded = reader.GetInt32("volunteers_needed"),
                                    City = reader.GetString("city"),
                                    Address = reader.GetString("address"),
                                    PostalIndex = reader.GetInt32("postal_index"),
                                    Rating = reader.GetDouble("rating")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка получения проектов: {ex.Message}");
                throw new InvalidOperationException("Ошибка получения проектов", ex);
            }
            return projects;
        }

        public void LogUserAction(int userId, string actionType, int entityId, string entityType)
        {
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "INSERT INTO user_actions (user_id, action_type, entity_id, entity_type, timestamp) " +
                        "VALUES (@userId, @actionType, @entityId, @entityType, @timestamp)", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@actionType", actionType);
                        cmd.Parameters.AddWithValue("@entityId", entityId);
                        cmd.Parameters.AddWithValue("@entityType", entityType);
                        cmd.Parameters.AddWithValue("@timestamp", DateTime.Now);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка логирования действия: {ex.Message}");
                throw new InvalidOperationException("Ошибка логирования действия", ex);
            }
        }
    }
}