using Lydius.Core.Contracts;
using Lydius.Core.Rules;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

public sealed class LydiusDbContext(DbContextOptions<LydiusDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<Analysis> Analyses => Set<Analysis>();

    public DbSet<FindingRecord> Findings => Set<FindingRecord>();

    public DbSet<DependencyRecord> Dependencies => Set<DependencyRecord>();

    public DbSet<PackageMetadata> PackageMetadata => Set<PackageMetadata>();

    public DbSet<Issue> Issues => Set<Issue>();

    public DbSet<Advisory> Advisories => Set<Advisory>();

    public DbSet<AdvisoryPackage> AdvisoryPackages => Set<AdvisoryPackage>();

    public DbSet<AdvisorySyncState> AdvisorySyncStates => Set<AdvisorySyncState>();

    public DbSet<User> Users => Set<User>();

    public DbSet<UserPasskey> UserPasskeys => Set<UserPasskey>();

    public DbSet<SetupToken> SetupTokens => Set<SetupToken>();

    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();

    public DbSet<WebPushKey> WebPushKeys => Set<WebPushKey>();

    public DbSet<PersonalAccessToken> PersonalAccessTokens => Set<PersonalAccessToken>();

    public DbSet<ServerSettings> ServerSettings => Set<ServerSettings>();

    /// <summary>ASP.NET Core Data Protection keys, shared by API replicas so sign-in cookies survive restarts.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(project =>
        {
            project.ToTable("projects");
            project.HasKey(p => p.Id);
            project.Property(p => p.Name).HasMaxLength(200);
            project.Property(p => p.RepoUrl).HasMaxLength(2000);
            project.HasIndex(p => p.Name).IsUnique();
            project.Property(p => p.MainBranch).HasMaxLength(255);
            project.Property(p => p.TokenHash).HasMaxLength(64);
            project.HasIndex(p => p.TokenHash).IsUnique();
            project.Property(p => p.DisabledRules).HasColumnType("text[]");
            project.Property(p => p.MaxCyclomaticComplexity).HasDefaultValue(ComplexityLimits.Default);
            project.HasMany(p => p.Branches).WithOne(b => b.Project).HasForeignKey(b => b.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Branch>(branch =>
        {
            branch.ToTable("branches");
            branch.HasKey(b => b.Id);
            branch.Property(b => b.Name).HasMaxLength(255);
            branch.HasIndex(b => new { b.ProjectId, b.Name }).IsUnique();
        });

        modelBuilder.Entity<Analysis>(analysis =>
        {
            analysis.ToTable("analyses");
            analysis.HasKey(a => a.Id);
            analysis.HasOne(a => a.Branch).WithMany().HasForeignKey(a => a.BranchId).OnDelete(DeleteBehavior.Cascade);
            analysis.HasOne<Analysis>().WithMany().HasForeignKey(a => a.BaselineAnalysisId).OnDelete(DeleteBehavior.SetNull);
            analysis.Property(a => a.CommitSha).HasMaxLength(64);
            analysis.Property(a => a.GateStatus).HasConversion<string>().HasMaxLength(20);
            analysis.Property(a => a.GateReason).HasMaxLength(500);
            analysis.Property(a => a.MergeRequestId).HasMaxLength(MergeRequestRef.MaxIdLength);
            analysis.Property(a => a.TargetBranch).HasMaxLength(255);
            analysis.Property(a => a.MergeRequestTitle).HasMaxLength(MergeRequestRef.MaxTitleLength);
            analysis.Property(a => a.MergeRequestUrl).HasMaxLength(MergeRequestRef.MaxUrlLength);
            analysis.HasIndex(a => new { a.BranchId, a.CreatedAt });
            analysis.HasIndex(a => a.MergeRequestId);
            analysis.HasMany(a => a.Findings).WithOne().HasForeignKey(f => f.AnalysisId).OnDelete(DeleteBehavior.Cascade);
            analysis.HasMany(a => a.Dependencies).WithOne().HasForeignKey(d => d.AnalysisId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FindingRecord>(finding =>
        {
            finding.ToTable("findings");
            finding.HasKey(f => f.Id);
            finding.Property(f => f.Fingerprint).HasMaxLength(64);
            finding.Property(f => f.RuleId).HasMaxLength(200);
            finding.Property(f => f.Kind).HasConversion<string>().HasMaxLength(20);
            finding.Property(f => f.Severity).HasConversion<string>().HasMaxLength(20);
            finding.Property(f => f.FilePath).HasMaxLength(1000);
            finding.Property(f => f.Message).HasMaxLength(4000);
            finding.Property(f => f.HelpUri).HasMaxLength(2000);
            finding.Property(f => f.Snippet).HasMaxLength(CodeSnippet.MaxLength);
            finding.Property(f => f.DependencyPaths).HasColumnType("jsonb");
            finding.Property(f => f.Complexity).HasColumnType("jsonb");
            finding.HasIndex(f => new { f.AnalysisId, f.Fingerprint });
        });

        modelBuilder.Entity<DependencyRecord>(dependency =>
        {
            dependency.ToTable("dependencies");
            dependency.HasKey(d => d.Id);
            dependency.Property(d => d.Ecosystem).HasConversion<string>().HasMaxLength(20);
            dependency.Property(d => d.Name).HasMaxLength(300);
            dependency.Property(d => d.Version).HasMaxLength(200);
            dependency.Property(d => d.ManifestPath).HasMaxLength(1000);
            dependency.HasIndex(d => d.AnalysisId);
        });

        modelBuilder.Entity<Issue>(issue =>
        {
            issue.ToTable("issues");
            issue.HasKey(i => i.Id);
            issue.HasOne<Project>().WithMany().HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
            issue.HasOne<Branch>().WithMany().HasForeignKey(i => i.BranchId).OnDelete(DeleteBehavior.Cascade);
            issue.Property(i => i.Fingerprint).HasMaxLength(64);
            issue.Property(i => i.RuleId).HasMaxLength(200);
            issue.Property(i => i.Severity).HasConversion<string>().HasMaxLength(20);
            issue.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            issue.Property(i => i.FilePath).HasMaxLength(1000);
            issue.Property(i => i.Message).HasMaxLength(4000);
            issue.Property(i => i.DismissedBy).HasMaxLength(200);
            issue.Property(i => i.DismissalComment).HasMaxLength(Issue.MaxDismissalCommentLength);
            issue.HasIndex(i => new { i.ProjectId, i.Fingerprint });
            issue.HasIndex(i => new { i.BranchId, i.Fingerprint }).IsUnique();
            issue.HasIndex(i => new { i.ProjectId, i.Status });
        });

        modelBuilder.Entity<Advisory>(advisory =>
        {
            advisory.ToTable("advisories");
            advisory.HasKey(a => a.Id);
            advisory.Property(a => a.Id).HasMaxLength(100);
            advisory.Property(a => a.Severity).HasConversion<string>().HasMaxLength(20);
            advisory.HasMany(a => a.Packages)
                .WithOne(p => p.Advisory)
                .HasForeignKey(p => p.AdvisoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdvisoryPackage>(package =>
        {
            package.ToTable("advisory_packages");
            package.HasKey(p => p.Id);
            package.Property(p => p.Ecosystem).HasConversion<string>().HasMaxLength(20);
            package.Property(p => p.Name).HasMaxLength(300);
            package.Property(p => p.AffectedJson).HasColumnType("jsonb");
            package.HasIndex(p => new { p.Ecosystem, p.Name });
        });

        modelBuilder.Entity<User>(user =>
        {
            user.ToTable("users");
            user.HasKey(u => u.Id);
            user.Property(u => u.UserName).HasMaxLength(100);
            user.Property(u => u.NormalizedUserName).HasMaxLength(100);
            user.HasIndex(u => u.NormalizedUserName).IsUnique();
            user.Property(u => u.DisplayName).HasMaxLength(200);
            user.Property(u => u.PasswordHash).HasMaxLength(500);
            user.Property(u => u.SecurityStamp).HasMaxLength(64);
            user.Property(u => u.Theme).HasMaxLength(16).HasDefaultValue(UserThemes.System);
            user.Property(u => u.NotifyMainGateFailed).HasDefaultValue(true);
            user.HasMany<UserPasskey>().WithOne(p => p.User).HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
            user.HasMany<PushSubscription>().WithOne(s => s.User).HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            user.HasMany<PersonalAccessToken>().WithOne(t => t.User).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserPasskey>(passkey =>
        {
            passkey.ToTable("user_passkeys");
            passkey.HasKey(p => p.CredentialId);
            // WebAuthn allows ids up to 1023 bytes.
            passkey.Property(p => p.CredentialId).HasMaxLength(1023);
            passkey.Property(p => p.Name).HasMaxLength(200);
            passkey.HasIndex(p => p.UserId);
        });

        modelBuilder.Entity<SetupToken>(token =>
        {
            token.ToTable("setup_tokens");
            token.HasKey(t => t.Id);
            token.Property(t => t.Id).ValueGeneratedNever();
            token.Property(t => t.Token).HasMaxLength(64);
        });

        modelBuilder.Entity<PushSubscription>(subscription =>
        {
            subscription.ToTable("push_subscriptions");
            subscription.HasKey(s => s.Id);
            subscription.Property(s => s.Endpoint).HasMaxLength(2000);
            subscription.HasIndex(s => s.Endpoint).IsUnique();
            subscription.Property(s => s.P256dh).HasMaxLength(100);
            subscription.Property(s => s.Auth).HasMaxLength(50);
            subscription.Property(s => s.Name).HasMaxLength(200);
            subscription.HasIndex(s => s.UserId);
        });

        modelBuilder.Entity<WebPushKey>(key =>
        {
            key.ToTable("web_push_keys");
            key.HasKey(k => k.Id);
            key.Property(k => k.Id).ValueGeneratedNever();
            key.Property(k => k.PublicKey).HasMaxLength(100);
            key.Property(k => k.PrivateKey).HasMaxLength(100);
        });

        modelBuilder.Entity<PersonalAccessToken>(token =>
        {
            token.ToTable("personal_access_tokens");
            token.HasKey(t => t.Id);
            token.Property(t => t.Name).HasMaxLength(PersonalAccessToken.MaxNameLength);
            token.Property(t => t.TokenHash).HasMaxLength(64);
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.Property(t => t.Hint).HasMaxLength(8);
            token.HasIndex(t => t.UserId);
        });

        modelBuilder.Entity<ServerSettings>(settings =>
        {
            settings.ToTable("server_settings");
            settings.HasKey(s => s.Id);
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.Property(s => s.ActiveBranchWindowDays).HasDefaultValue(BranchWindowLimits.DefaultDays);
        });

        modelBuilder.Entity<DataProtectionKey>().ToTable("data_protection_keys");

        modelBuilder.Entity<AdvisorySyncState>(state =>
        {
            state.ToTable("advisory_sync_states");
            state.HasKey(s => s.Ecosystem);
            state.Property(s => s.Ecosystem).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Entities.PackageMetadata>(meta =>
        {
            meta.ToTable("package_metadata");
            meta.HasKey(m => new { m.Ecosystem, m.Name, m.Version });
            meta.Property(m => m.Ecosystem).HasConversion<string>().HasMaxLength(20);
            meta.Property(m => m.Name).HasMaxLength(300);
            meta.Property(m => m.Version).HasMaxLength(200);
            meta.Property(m => m.Description).HasMaxLength(Entities.PackageMetadata.MaxDescriptionLength);
        });
    }
}
