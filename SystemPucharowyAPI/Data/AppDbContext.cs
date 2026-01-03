using Microsoft.EntityFrameworkCore;
using SystemPucharowyAPI.Models;

namespace SystemPucharowyAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        
        public DbSet<User> Users => Set<User>();
        public DbSet<Tournament> Tournaments => Set<Tournament>();
        public DbSet<Bracket> Brackets => Set<Bracket>();
        public DbSet<Match> Matches => Set<Match>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            
            modelBuilder.Entity<User>().ToTable("users");
            modelBuilder.Entity<Tournament>().ToTable("tournaments");
            modelBuilder.Entity<Bracket>().ToTable("brackets");
            modelBuilder.Entity<Match>().ToTable("matches");

            
            modelBuilder.Entity<Tournament>()
                .HasMany(t => t.Participants)
                .WithMany()
                .UsingEntity(j => j.ToTable("tournament_participants"));

            
            modelBuilder.Entity<Match>(entity =>
            {
                
                entity.HasOne(m => m.Player1)
                    .WithMany()
                    .HasForeignKey(m => m.Player1Id)
                    .OnDelete(DeleteBehavior.Restrict);

                
                entity.HasOne(m => m.Player2)
                    .WithMany()
                    .HasForeignKey(m => m.Player2Id)
                    .OnDelete(DeleteBehavior.Restrict);

                
                entity.HasOne(m => m.Winner)
                    .WithMany()
                    .HasForeignKey(m => m.WinnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                
                entity.HasOne(m => m.Bracket)
                    .WithMany(b => b.Matches)
                    .HasForeignKey(m => m.BracketId);
            });
        }
    }
}