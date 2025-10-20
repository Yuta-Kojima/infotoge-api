using System.ComponentModel.DataAnnotations;

namespace INF_OTOGE_API.Models.Music
{
    // 読み取り専用
    public class MusicData
    {
        [Key]
        public string MusicId { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public float BPM { get; set; }
        public int BasicLevel { get; set; }
        public int MiddleLevel { get; set; }
        public int AdvancedLevel { get; set; }
        public int? ExtraLevel { get; set; }

    }
}
