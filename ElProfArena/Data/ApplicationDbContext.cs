using ElProfArena.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Match> Matches { get; set; } = null!;
        public DbSet<ElProfArena.Models.CatchThePlayer.CatchPlayer> CatchPlayers { get; set; } = null!;
        public DbSet<ElProfArena.Models.CatchThePlayer.CatchPlayerTransfer> CatchPlayerTransfers { get; set; } = null!;
        public DbSet<ElProfArena.Models.CatchThePlayer.CatchMatchRound> CatchMatchRounds { get; set; } = null!;
        public DbSet<ElProfArena.Models.CatchThePlayer.CatchMatchGuess> CatchMatchGuesses { get; set; } = null!;
        public DbSet<CoinTransaction> CoinTransactions { get; set; }
        public DbSet<GameDefinition> GameDefinitions { get; set; } = null!;
        public DbSet<ElProfArena.Models.BingoGame.BingoPlayer> BingoPlayers { get; set; } = null!;
        public DbSet<ElProfArena.Models.BingoGame.BingoPlayerClub> BingoPlayersClub { get; set; } = null!;
        public DbSet<ElProfArena.Models.BingoGame.BingoPlayerTrophy> BingoPlayersTrophies { get; set; } = null!;
        public DbSet<ElProfArena.Models.BingoGame.BingoMatchHeader> BingoMatchHeaders { get; set; } = null!;
        public DbSet<ElProfArena.Models.BingoGame.BingoMatchCell> BingoMatchCells { get; set; } = null!;
        public DbSet<ElProfArena.Models.BingoGame.BingoMatchAnswer> BingoMatchAnswers { get; set; } = null!;
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(b =>
            {
                b.Property(u => u.DisplayName).HasMaxLength(20);
                b.Property(u => u.Coins).HasDefaultValue(0);
            });

            builder.Entity<Match>(b =>
            {
                b.HasOne(m => m.Player1)
                 .WithMany()
                 .HasForeignKey(m => m.Player1Id)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(m => m.Player2)
                 .WithMany()
                 .HasForeignKey(m => m.Player2Id)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(m => m.GameDefinition)
                 .WithMany()
                 .HasForeignKey(m => m.GameDefinitionId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<ElProfArena.Models.CatchThePlayer.CatchPlayer>(b =>
            {
                b.HasIndex(p => p.TmPlayerId).IsUnique();
            });

            builder.Entity<ElProfArena.Models.CatchThePlayer.CatchPlayerTransfer>(b =>
            {
                b.HasOne(t => t.CatchPlayer)
                 .WithMany()
                 .HasForeignKey(t => t.CatchPlayerId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(t => t.CatchPlayerId);
            });

            builder.Entity<ElProfArena.Models.CatchThePlayer.CatchMatchRound>(b =>
            {
                b.HasOne(r => r.Match)
                 .WithMany()
                 .HasForeignKey(r => r.MatchId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(r => r.CatchPlayer)
                 .WithMany()
                 .HasForeignKey(r => r.CatchPlayerId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(r => new { r.MatchId, r.RoundNumber }).IsUnique();
            });

            builder.Entity<ElProfArena.Models.CatchThePlayer.CatchMatchGuess>(b =>
            {
                b.HasOne(g => g.CatchMatchRound)
                 .WithMany()
                 .HasForeignKey(g => g.CatchMatchRoundId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(g => g.User)
                 .WithMany()
                 .HasForeignKey(g => g.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(g => g.GuessedCatchPlayer)
                 .WithMany()
                 .HasForeignKey(g => g.GuessedCatchPlayerId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(g => g.CatchMatchRoundId);
            });
            builder.Entity<CoinTransaction>(b =>
            {
                b.HasIndex(c => new { c.UserId, c.CreatedAtUtc });
            });
            builder.Entity<ElProfArena.Models.BingoGame.BingoPlayer>(b =>
            {
                b.HasIndex(p => p.TmPlayerId).IsUnique();
            });

            builder.Entity<ElProfArena.Models.BingoGame.BingoPlayerClub>(b =>
            {
                b.HasOne(c => c.BingoPlayer)
                 .WithMany()
                 .HasForeignKey(c => c.BingoPlayerId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(c => c.ClubId);
                b.HasIndex(c => new { c.BingoPlayerId, c.ClubId }).IsUnique();
            });

            builder.Entity<ElProfArena.Models.BingoGame.BingoPlayerTrophy>(b =>
            {
                b.HasOne(t => t.BingoPlayer)
                 .WithMany()
                 .HasForeignKey(t => t.BingoPlayerId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(t => t.TrophyName);
                b.HasIndex(t => new { t.BingoPlayerId, t.TrophyName }).IsUnique();
            });
            builder.Entity<ElProfArena.Models.BingoGame.BingoMatchHeader>(b =>
            {
                b.HasOne(h => h.Match)
                 .WithMany()
                 .HasForeignKey(h => h.MatchId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(h => new { h.MatchId, h.Side, h.Index }).IsUnique();
            });

            builder.Entity<ElProfArena.Models.BingoGame.BingoMatchCell>(b =>
            {
                b.HasOne(c => c.Match)
                 .WithMany()
                 .HasForeignKey(c => c.MatchId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(c => new { c.MatchId, c.ColIndex, c.RowIndex }).IsUnique();
            });

            builder.Entity<ElProfArena.Models.BingoGame.BingoMatchAnswer>(b =>
            {
                b.HasOne(a => a.Match)
                 .WithMany()
                 .HasForeignKey(a => a.MatchId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(a => a.User)
                 .WithMany()
                 .HasForeignKey(a => a.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(a => a.GuessedBingoPlayer)
                 .WithMany()
                 .HasForeignKey(a => a.GuessedBingoPlayerId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(a => new { a.MatchId, a.UserId, a.ColIndex, a.RowIndex }).IsUnique();
            });
        }
    }
}