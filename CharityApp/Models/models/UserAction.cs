using System;

namespace CharityApp.Models
{
    public class UserAction
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string ActionType { get; set; }
        public int EntityId { get; set; }
        public string EntityType { get; set; }
        public DateTime Timestamp { get; set; }
    }
}