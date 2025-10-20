namespace INF_OTOGE_API.Models.Music
{
    public class ScoreData
    {
        public string MusicId { get; set; }
        public int Difficulty { get; set; }
        public Guid UserId { get; set; }
        public int Score { get; set; }
        public int ClearMark { get; set; }
        public int InfinityCount { get; set; }
        public int FinityCount { get; set; }
        public int GoodCount { get; set; }
        public int MissCount { get; set; }
        public int MaxCombo { get; set; }
    }
}
