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

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(b =>
            {
                b.Property(u => u.DisplayName).HasMaxLength(20);
                b.Property(u => u.Coins).HasDefaultValue(0);
            });

            // هنا هنضيف لاحقاً جداول اللعبة نفسها (الرومات، النتائج، التصنيفات...)
            // لما نبدأ خطوة بناء الألعاب.
        }
    }
}