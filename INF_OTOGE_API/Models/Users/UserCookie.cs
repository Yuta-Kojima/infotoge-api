using System.ComponentModel.DataAnnotations;

namespace INF_OTOGE_API.Models.Users
{
    public class UserCookie
    {
        [Key]
        public Guid UserId { get; set; }
        public Guid CookieId { get; set; }
        public DateTime ExprirationDate { get; set; }

        public UserCookie UpdateExprirationDate()
        {
            ExprirationDate = DateTime.UtcNow.AddDays(7);
            return this;
        }
    }
}


