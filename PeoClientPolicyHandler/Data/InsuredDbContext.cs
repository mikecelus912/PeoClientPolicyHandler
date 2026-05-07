using Microsoft.EntityFrameworkCore;
using PeoClientPolicyHandler.Models;

namespace PeoClientPolicyHandler.Data
{
    public class InsuredDbContext : DbContext
    {
        public InsuredDbContext(DbContextOptions<InsuredDbContext> options) : base(options) { }

        public DbSet<Policy> Policies => Set<Policy>();
        public DbSet<PeoMaster> PeoMasters => Set<PeoMaster>();
        public DbSet<PeoDetail> PeoDetails => Set<PeoDetail>();
        public DbSet<TransactionWclocnam> TransactionWclocnams => Set<TransactionWclocnam>();
        public DbSet<WclocnamPeoFlag> WclocnamPeoFlags => Set<WclocnamPeoFlag>();
        public DbSet<LeasingCodeTransaction> LeasingCodeTransactions => Set<LeasingCodeTransaction>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // TransactionWclocnam → WclocnamPeoFlag: 1-to-1 keyed on policy_number + loctypenum
            modelBuilder.Entity<TransactionWclocnam>()
                .HasOne(w => w.PeoFlag)
                .WithOne(f => f.Wclocnam)
                .HasForeignKey<WclocnamPeoFlag>(f => new { f.PolicyNumber, f.Loctypenum })
                .HasPrincipalKey<TransactionWclocnam>(w => new { w.PolicyNumber, w.Loctypenum });

            // Policy → TransactionWclocnam: 1-to-many
            modelBuilder.Entity<TransactionWclocnam>()
                .HasOne(w => w.Policy)
                .WithMany(p => p.Wclocnams)
                .HasForeignKey(w => w.PolicyNumber);

            // PeoMaster → PeoDetail: 1-to-many
            modelBuilder.Entity<PeoDetail>()
                .HasOne(d => d.PeoMaster)
                .WithMany(m => m.Details)
                .HasForeignKey(d => d.PeoId);

            // Policy → LeasingCodeTransactions: 1-to-many
            modelBuilder.Entity<LeasingCodeTransaction>()
                .HasOne(t => t.Policy)
                .WithMany()
                .HasForeignKey(t => t.PolicyNumber);

            // Ordered index for history queries
            modelBuilder.Entity<LeasingCodeTransaction>()
                .HasIndex(t => new { t.PolicyNumber, t.ChangedDt });
        }
    }
}
