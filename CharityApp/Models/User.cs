namespace CharityApp.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string FullName { get; set; }
        public string PhotoPath { get; set; }
        public string Role { get; set; }  // 'user' or 'admin'
    }
}