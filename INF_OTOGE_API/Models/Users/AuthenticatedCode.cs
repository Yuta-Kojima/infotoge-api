using System.ComponentModel.DataAnnotations;

namespace INF_OTOGE_API.Models.Users
{
    public class AuthenticatedCode
    {
        [Key]
        public Guid UserId { get; set; }
        public string Code { get; set; }
        public DateTime ExproarionDate { get; set; }
    }
}
