namespace INF_OTOGE_API.Response
{
    public class StatusResponce
    {
        public StatusEnum Status { get; set; }
    }

    public enum StatusEnum
    {
        Ok = 0,
        Bad,
        NotFound
    }
}
