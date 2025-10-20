using System.ComponentModel.DataAnnotations;

namespace INF_OTOGE_API.Models.Users
{
    public class User
    {
        [Key]
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdateDate { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool IsLocked { get; set; }
    }
}
