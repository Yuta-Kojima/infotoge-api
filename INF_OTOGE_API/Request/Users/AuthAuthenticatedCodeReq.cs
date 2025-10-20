namespace INF_OTOGE_API.Request.Users
{
    public class AuthAuthenticatedCodeReq
    {
        public Guid UserId { get; set; }
        public string Code { get; set; }
    }
}
