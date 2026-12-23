using Lydius.Core.Contracts;
using Lydius.Core.Rules;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Lydius.Data;

public sealed class LydiusDbContext(DbContextOptions<LydiusDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    private static readonly ValueComparer<RuleStates> RuleStatesComparer = new(
        (a, b) => RuleStatesJson.Serialize(a) == RuleStatesJson.Serialize(b),
        states => RuleStatesJson.Serialize(states).GetHashCode(StringComparison.Ordinal),
        states => RuleStatesJson.Deserialize(RuleStatesJson.Serialize(states)));

    private static readonly ValueComparer<SeverityOverrides> SeverityOverridesComparer = new(
        (a, b) => SeverityOverridesJson.Serialize(a) == SeverityOverridesJson.Serialize(b),
        overrides => SeverityOverridesJson.Serialize(overrides).GetHashCode(StringComparison.Ordinal),
        overrides => SeverityOverridesJson.Deserialize(SeverityOverridesJson.Serialize(overrides)));

    private static readonly ValueComparer<List<OverviewPanel>?> OverviewLayoutComparer = new(
        (a, b) => OverviewLayoutJson.Serialize(a) == OverviewLayoutJson.Serialize(b),
        panels => panels == null ? 0 : OverviewLayoutJson.Serialize(panels)!.GetHashCode(StringComparison.Ordinal),
        panels => panels == null ? null : OverviewLayoutJson.Deserialize(OverviewLayoutJson.Serialize(panels)));

    private static readonly ValueComparer<List<BranchRetentionRule>?> BranchRetentionRulesComparer = new(
        (a, b) => BranchRetentionRulesJson.SerializeNullable(a) == BranchRetentionRulesJson.SerializeNullable(b),
        rules => rules == null ? 0 : BranchRetentionRulesJson.Serialize(rules).GetHashCode(StringComparison.Ordinal),
        rules => rules == null ? null : BranchRetentionRulesJson.Deserialize(BranchRetentionRulesJson.Serialize(rules)));

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<Analysis> Analyses => Set<Analysis>();

    public DbSet<FindingRecord> Findings => Set<FindingRecord>();

    public DbSet<FixSnippet> FixSnippets => Set<FixSnippet>();

    public DbSet<DependencySnapshot> DependencySnapshots => Set<DependencySnapshot>();

    public DbSet<ContentBlob> ContentBlobs => Set<ContentBlob>();

    public DbSet<PackageMetadata> PackageMetadata => Set<PackageMetadata>();

    public DbSet<Issue> Issues => Set<Issue>();

    public DbSet<Advisory> Advisories => Set<Advisory>();

    public DbSet<AdvisoryPackage> AdvisoryPackages => Set<AdvisoryPackage>();

    public DbSet<AdvisorySyncState> AdvisorySyncStates => Set<AdvisorySyncState>();

    public DbSet<ScheduledTask> ScheduledTasks => Set<ScheduledTask>();

    public DbSet<User> Users => Set<User>();

    public DbSet<UserPasskey> UserPasskeys => Set<UserPasskey>();

    public DbSet<OidcProvider> OidcProviders => Set<OidcProvider>();

    public DbSet<UserExternalLogin> UserExternalLogins => Set<UserExternalLogin>();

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
            project.Property(p => p.RuleStates)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'{}'::jsonb")
                .HasConversion(states => RuleStatesJson.Serialize(states), json => RuleStatesJson.Deserialize(json), RuleStatesComparer);
            project.Property(p => p.AnalysisExclusions).HasColumnType("text[]");
            project.Property(p => p.CoverageExclusions).HasColumnType("text[]");
            project.Property(p => p.RuleSettings)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'{}'::jsonb")
                .HasConversion(
                    settings => RuleSettingsJson.Serialize(settings),
                    json => RuleSettingsJson.Deserialize(json),
                    new ValueComparer<RuleSettings>(
                        (a, b) => RuleSettingsJson.Serialize(a) == RuleSettingsJson.Serialize(b),
                        settings => RuleSettingsJson.Serialize(settings).GetHashCode(StringComparison.Ordinal),
                        settings => RuleSettingsJson.Deserialize(RuleSettingsJson.Serialize(settings))));
            project.Property(p => p.SeverityOverrides)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'{}'::jsonb")
                .HasConversion(
                    overrides => SeverityOverridesJson.Serialize(overrides),
                    json => SeverityOverridesJson.Deserialize(json),
                    SeverityOverridesComparer);
            project.Property(p => p.QualityGate)
                .HasColumnType("jsonb")
                .HasConversion(
                    policy => QualityGatePolicyJson.SerializeNullable(policy),
                    json => QualityGatePolicyJson.DeserializeNullable(json),
                    new ValueComparer<QualityGatePolicy?>(
                        (a, b) => QualityGatePolicyJson.SerializeNullable(a) == QualityGatePolicyJson.SerializeNullable(b),
                        policy => policy == null ? 0 : QualityGatePolicyJson.Serialize(policy).GetHashCode(StringComparison.Ordinal),
                        policy => policy == null ? null : QualityGatePolicyJson.Deserialize(QualityGatePolicyJson.Serialize(policy))));
            project.Property(p => p.BranchRetentionRules)
                .HasColumnType("jsonb")
                .HasConversion(
                    rules => BranchRetentionRulesJson.SerializeNullable(rules),
                    json => BranchRetentionRulesJson.DeserializeNullable(json),
                    BranchRetentionRulesComparer);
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
            analysis.HasOne(a => a.DependencySnapshot).WithMany().HasForeignKey(a => a.DependencySnapshotId).OnDelete(DeleteBehavior.SetNull);
            analysis.Property(a => a.CommitSha).HasMaxLength(64);
            analysis.Property(a => a.GateStatus).HasConversion<short>();
            analysis.Property(a => a.GateReason).HasMaxLength(500);
            analysis.Property(a => a.GateFailures)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'[]'::jsonb")
                .HasConversion(
                    failures => GateFailuresJson.Serialize(failures),
                    json => GateFailuresJson.Deserialize(json),
                    new ValueComparer<IReadOnlyList<GateFailure>>(
                        (a, b) => GateFailuresJson.Serialize(a) == GateFailuresJson.Serialize(b),
                        failures => GateFailuresJson.Serialize(failures).GetHashCode(StringComparison.Ordinal),
                        failures => GateFailuresJson.Deserialize(GateFailuresJson.Serialize(failures))));
            analysis.Property(a => a.MergeRequestId).HasMaxLength(MergeRequestRef.MaxIdLength);
            analysis.Property(a => a.TargetBranch).HasMaxLength(255);
            analysis.Property(a => a.MergeRequestTitle).HasMaxLength(MergeRequestRef.MaxTitleLength);
            analysis.Property(a => a.MergeRequestUrl).HasMaxLength(MergeRequestRef.MaxUrlLength);
            analysis.HasIndex(a => new { a.BranchId, a.CreatedAt });
            analysis.HasIndex(a => a.MergeRequestId);
            analysis.HasIndex(a => a.DependencySnapshotId).HasFilter("\"DependencySnapshotId\" IS NOT NULL");
            analysis.Property(a => a.CoverageHash).HasMaxLength(64);
            analysis.HasOne(a => a.CoverageBlob).WithMany().HasForeignKey(a => a.CoverageHash).OnDelete(DeleteBehavior.Restrict);
            analysis.HasIndex(a => a.CoverageHash).HasFilter("\"CoverageHash\" IS NOT NULL");
            analysis.Property(a => a.ArchitectureMetricsHash).HasMaxLength(64);
            analysis.HasOne(a => a.ArchitectureMetricsBlob).WithMany().HasForeignKey(a => a.ArchitectureMetricsHash).OnDelete(DeleteBehavior.Restrict);
            analysis.HasIndex(a => a.ArchitectureMetricsHash).HasFilter("\"ArchitectureMetricsHash\" IS NOT NULL");
            analysis.HasMany(a => a.Findings).WithOne().HasForeignKey(f => f.AnalysisId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FindingRecord>(finding =>
        {
            finding.ToTable("findings");
            finding.HasKey(f => f.Id);
            finding.Property(f => f.Fingerprint).HasMaxLength(64);
            finding.Property(f => f.RuleId).HasMaxLength(200);
            finding.Property(f => f.Kind).HasConversion<short>();
            finding.Property(f => f.Severity).HasConversion<short>();
            finding.Property(f => f.FilePath).HasMaxLength(1000);
            finding.Property(f => f.Message).HasMaxLength(4000);
            finding.Property(f => f.HelpUri).HasMaxLength(2000);
            finding.Property(f => f.SnippetHash).HasMaxLength(64);
            finding.Property(f => f.DependencyPathsHash).HasMaxLength(64);
            finding.Property(f => f.ComplexityHash).HasMaxLength(64);
            finding.HasOne(f => f.SnippetBlob).WithMany().HasForeignKey(f => f.SnippetHash).OnDelete(DeleteBehavior.Restrict);
            finding.HasOne(f => f.DependencyPathsBlob).WithMany().HasForeignKey(f => f.DependencyPathsHash).OnDelete(DeleteBehavior.Restrict);
            finding.HasOne(f => f.ComplexityBlob).WithMany().HasForeignKey(f => f.ComplexityHash).OnDelete(DeleteBehavior.Restrict);
            finding.HasIndex(f => new { f.AnalysisId, f.Fingerprint });
            finding.HasIndex(f => f.SnippetHash).HasFilter("\"SnippetHash\" IS NOT NULL");
            finding.HasIndex(f => f.DependencyPathsHash).HasFilter("\"DependencyPathsHash\" IS NOT NULL");
            finding.HasIndex(f => f.ComplexityHash).HasFilter("\"ComplexityHash\" IS NOT NULL");
        });

        modelBuilder.Entity<FixSnippet>(fix =>
        {
            fix.ToTable("fix_snippets");
            fix.HasKey(f => new { f.AnalysisId, f.FindingId });
            fix.Property(f => f.SnippetHash).HasMaxLength(64);
            fix.HasOne<Analysis>().WithMany().HasForeignKey(f => f.AnalysisId).OnDelete(DeleteBehavior.Cascade);
            fix.HasOne<FindingRecord>().WithMany().HasForeignKey(f => f.FindingId).OnDelete(DeleteBehavior.Cascade);
            fix.HasOne(f => f.SnippetBlob).WithMany().HasForeignKey(f => f.SnippetHash).OnDelete(DeleteBehavior.Restrict);
            fix.HasIndex(f => f.FindingId);
            fix.HasIndex(f => f.SnippetHash).HasFilter("\"SnippetHash\" IS NOT NULL");
        });

        modelBuilder.Entity<DependencySnapshot>(snapshot =>
        {
            snapshot.ToTable("dependency_snapshots");
            snapshot.HasKey(s => s.Id);
            snapshot.Property(s => s.Hash).HasMaxLength(64);
            snapshot.HasIndex(s => s.Hash).IsUnique();
            snapshot.Property(s => s.DependenciesJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<ContentBlob>(blob =>
        {
            blob.ToTable("content_blobs");
            blob.HasKey(b => b.Hash);
            blob.Property(b => b.Hash).HasMaxLength(64);
        });

        modelBuilder.Entity<Issue>(issue =>
        {
            issue.ToTable("issues");
            issue.HasKey(i => i.Id);
            issue.HasOne<Project>().WithMany().HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
            issue.HasOne<Branch>().WithMany().HasForeignKey(i => i.BranchId).OnDelete(DeleteBehavior.Cascade);
            issue.Property(i => i.Fingerprint).HasMaxLength(64);
            issue.Property(i => i.Status).HasConversion<short>();
            issue.Property(i => i.DismissedBy).HasMaxLength(200);
            issue.Property(i => i.DismissalComment).HasMaxLength(Issue.MaxDismissalCommentLength);
            issue.HasIndex(i => new { i.ProjectId, i.Fingerprint });
            issue.HasIndex(i => new { i.BranchId, i.Fingerprint }).IsUnique();
        });

        modelBuilder.Entity<Advisory>(advisory =>
        {
            advisory.ToTable("advisories");
            advisory.HasKey(a => a.Id);
            advisory.Property(a => a.Id).HasMaxLength(100);
            advisory.Property(a => a.Severity).HasConversion<short>();
            advisory.HasMany(a => a.Packages)
                .WithOne(p => p.Advisory)
                .HasForeignKey(p => p.AdvisoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdvisoryPackage>(package =>
        {
            package.ToTable("advisory_packages");
            package.HasKey(p => p.Id);
            package.Property(p => p.Ecosystem).HasConversion<short>();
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
            user.Property(u => u.HiddenOverviewProjectIds).HasDefaultValueSql("'{}'::uuid[]");
            user.Property(u => u.OverviewLayout)
                .HasColumnType("jsonb")
                .HasConversion(
                    panels => OverviewLayoutJson.Serialize(panels),
                    json => OverviewLayoutJson.Deserialize(json),
                    OverviewLayoutComparer);
            user.HasMany<UserPasskey>().WithOne(p => p.User).HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
            user.HasMany<PushSubscription>().WithOne(s => s.User).HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            user.HasMany<PersonalAccessToken>().WithOne(t => t.User).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
            user.HasMany<UserExternalLogin>().WithOne(l => l.User).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OidcProvider>(provider =>
        {
            provider.ToTable("oidc_providers");
            provider.HasKey(p => p.Id);
            provider.Property(p => p.Name).HasMaxLength(OidcProvider.MaxNameLength);
            provider.Property(p => p.Authority).HasMaxLength(OidcProvider.MaxAuthorityLength);
            provider.Property(p => p.ClientId).HasMaxLength(OidcProvider.MaxClientIdLength);
            provider.Property(p => p.ProtectedClientSecret).HasMaxLength(4000);
            provider.Property(p => p.Scopes).HasMaxLength(OidcProvider.MaxScopesLength);
            provider.HasMany<UserExternalLogin>().WithOne(l => l.Provider).HasForeignKey(l => l.ProviderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserExternalLogin>(login =>
        {
            login.ToTable("user_external_logins");
            login.HasKey(l => new { l.ProviderId, l.Subject });
            login.Property(l => l.Subject).HasMaxLength(UserExternalLogin.MaxSubjectLength);
            login.Property(l => l.Email).HasMaxLength(UserExternalLogin.MaxEmailLength);
            // One connection per provider and user.
            login.HasIndex(l => new { l.UserId, l.ProviderId }).IsUnique();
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
            settings.Property(s => s.ActiveBranchWindowDays).HasDefaultValue(BranchWindowLimits.DefaultDays).HasSentinel(-1);
            settings.Property(s => s.AnalysisRetentionDays).HasDefaultValue(RetentionLimits.DefaultDays).HasSentinel(-1);
            settings.Property(s => s.RuleStates)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'{}'::jsonb")
                .HasConversion(states => RuleStatesJson.Serialize(states), json => RuleStatesJson.Deserialize(json), RuleStatesComparer);
            settings.Property(s => s.SeverityOverrides)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'{}'::jsonb")
                .HasConversion(
                    overrides => SeverityOverridesJson.Serialize(overrides),
                    json => SeverityOverridesJson.Deserialize(json),
                    SeverityOverridesComparer);
            settings.Property(s => s.QualityGate)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'{\"conditions\":[{\"scope\":\"New\",\"severity\":\"High\",\"match\":\"AtOrAbove\",\"maxIssues\":0}]}'::jsonb")
                .HasConversion(
                    policy => QualityGatePolicyJson.Serialize(policy),
                    json => QualityGatePolicyJson.Deserialize(json),
                    new ValueComparer<QualityGatePolicy>(
                        (a, b) => QualityGatePolicyJson.Serialize(a) == QualityGatePolicyJson.Serialize(b),
                        policy => QualityGatePolicyJson.Serialize(policy).GetHashCode(StringComparison.Ordinal),
                        policy => QualityGatePolicyJson.Deserialize(QualityGatePolicyJson.Serialize(policy))));
            settings.Property(s => s.BranchRetentionRules)
                .HasColumnType("jsonb")
                .HasDefaultValueSql("'[]'::jsonb")
                .HasConversion(
                    rules => BranchRetentionRulesJson.Serialize(rules),
                    json => BranchRetentionRulesJson.Deserialize(json),
                    new ValueComparer<List<BranchRetentionRule>>(
                        (a, b) => BranchRetentionRulesJson.Serialize(a) == BranchRetentionRulesJson.Serialize(b),
                        rules => BranchRetentionRulesJson.Serialize(rules).GetHashCode(StringComparison.Ordinal),
                        rules => BranchRetentionRulesJson.Deserialize(BranchRetentionRulesJson.Serialize(rules))));
        });

        modelBuilder.Entity<DataProtectionKey>().ToTable("data_protection_keys");

        modelBuilder.Entity<AdvisorySyncState>(state =>
        {
            state.ToTable("advisory_sync_states");
            state.HasKey(s => s.Ecosystem);
            state.Property(s => s.Ecosystem).HasConversion<short>();
        });

        modelBuilder.Entity<ScheduledTask>(task =>
        {
            task.ToTable("scheduled_tasks");
            task.HasKey(t => t.Name);
            task.Property(t => t.Name).HasMaxLength(ScheduledTask.MaxNameLength);
            task.Property(t => t.Title).HasMaxLength(ScheduledTask.MaxTitleLength);
            task.Property(t => t.Description).HasMaxLength(ScheduledTask.MaxDescriptionLength);
            task.Property(t => t.Status).HasConversion<short>();
            task.Property(t => t.LastOutcome).HasConversion<short?>();
            task.Property(t => t.LastSummary).HasMaxLength(ScheduledTask.MaxSummaryLength);
            task.Property(t => t.LastError).HasMaxLength(ScheduledTask.MaxErrorLength);
        });

        modelBuilder.Entity<Entities.PackageMetadata>(meta =>
        {
            meta.ToTable("package_metadata");
            meta.HasKey(m => new { m.Ecosystem, m.Name, m.Version });
            meta.Property(m => m.Ecosystem).HasConversion<short>();
            meta.Property(m => m.Name).HasMaxLength(300);
            meta.Property(m => m.Version).HasMaxLength(200);
            meta.Property(m => m.Description).HasMaxLength(Entities.PackageMetadata.MaxDescriptionLength);
        });
    }
}
