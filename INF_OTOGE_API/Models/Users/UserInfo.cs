using System.ComponentModel.DataAnnotations;

namespace INF_OTOGE_API.Models.Users
{
    public class UserInfo
    {
        [Key]
        public Guid UserId { get; set; }
        public int Exp { get; set; }
        public int Rank { get; set; }
        public int Degree { get; set; }
        public float Rate { get; set; }

    }
}
