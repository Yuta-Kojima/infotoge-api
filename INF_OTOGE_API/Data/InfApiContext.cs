using INF_OTOGE_API.Models.Logs;
using INF_OTOGE_API.Models.Music;
using INF_OTOGE_API.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace INF_OTOGE_API.Data
{
    public class InfApiContext : DbContext
    {
        public InfApiContext(DbContextOptions options) : base(options)
        {

        }

        public DbSet<User> Users { get; set; }
        public DbSet<UserInfo> UserInfos { get; set; }
        public DbSet<UserCookie> UserCookies { get; set; }
        public DbSet<AccessLog> AccessLogs { get; set; }
        public DbSet<AccessAve> AccessAves { get; set; }
        public DbSet<AuthenticatedCode> AuthenticatedCodes { get; set; }
        public DbSet<MusicData> MusicDatas { get; set; }
        public DbSet<ScoreData> ScoreDatas { get; set; }
        public DbSet<ReissuePasswordUrl> ReissuePasswordUrls { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ScoreData>().HasKey(item => new { item.MusicId, item.Difficulty, item.UserId });
        }
    }
}
