using Microsoft.EntityFrameworkCore.Infrastructure;

namespace INF_OTOGE_API.Request.Users
{
    public class ResettingPasswordReq
    {
        public Guid UserId { get; set; }
        public string OldPassword { get; set; }
        public string NewPassword { get; set; }
    }
}
