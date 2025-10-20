using INF_OTOGE_API.Models.Users;

namespace INF_OTOGE_API.Response.Users
{
    public class UserInfoWithCookie
    {
        public Guid CookieId { get; set; }
        public UserInfo UserInfo { get; set; }
    }
}
