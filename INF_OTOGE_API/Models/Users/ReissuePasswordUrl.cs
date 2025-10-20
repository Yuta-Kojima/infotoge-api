using System.ComponentModel.DataAnnotations;

namespace INF_OTOGE_API.Models.Users
{
    public class ReissuePasswordUrl
    {
        [Key]
        public Guid UserId { get; set; }
        public Guid OneTimeUrlId { get; set; }
        public DateTime ExprirationDate { get; set; }
    }
}
