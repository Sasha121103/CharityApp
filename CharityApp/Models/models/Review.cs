using System;

namespace CharityApp.Models
{
    public class Review
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int EntityId { get; set; }
        public string EntityType { get; set; }
        public string ReviewText { get; set; }
        public double Rating { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsAdmin { get; set; }  // Для UI
    }
}