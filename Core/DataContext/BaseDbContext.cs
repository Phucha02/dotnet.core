using System.Data;
using System.Reflection;
using Autofac;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TripleSix.Core.Entities;
using TripleSix.Core.Helpers;
using TripleSix.Core.Identity;

namespace TripleSix.Core.DataContext
{
    /// <summary>
    /// DbContext cơ bản.
    /// </summary>
    public abstract class BaseDbContext : DbContext,
        IDbDataContext, IDbMigrationContext
    {
        private readonly Assembly _entityAssembly;
        private readonly Assembly _seedAssembly;

        /// <summary>
        /// Khởi tạo đối tượng BaseDbContext.
        /// </summary>
        /// <param name="entityAssembly">Assembly chứa các config của Entity.</param>
        /// <param name="seedAssembly">Assembly chứa các data seed.</param>
        protected BaseDbContext(Assembly entityAssembly, Assembly seedAssembly)
            : base()
        {
            _entityAssembly = entityAssembly;
            _seedAssembly = seedAssembly;
        }

        /// <summary>
        /// Identity context.
        /// </summary>
        public IIdentityContext Identity { get; set; }

        /// <inheritdoc/>
        public IDbContextTransaction? CurrentTransaction => Database.CurrentTransaction;

        /// <inheritdoc/>
        public virtual async Task AdvisoryLock(Guid id, CancellationToken cancellationToken = default)
        {
            // the lock is transaction-scoped: outside a transaction it is released immediately (PostgreSQL) or fails (SQL Server)
            if (Database.CurrentTransaction == null)
                throw new InvalidOperationException($"{nameof(AdvisoryLock)} must be called inside a transaction.");

            var providerName = Database.ProviderName ?? string.Empty;

            if (providerName.Contains("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                // sp_getapplock returns < 0 when the lock cannot be acquired (timeout, deadlock, invalid parameters...)
                var resource = id.ToString();
                await Database.ExecuteSqlInterpolatedAsync(
                    $@"DECLARE @result int;
                    EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = -1;
                    IF @result < 0 THROW 50000, 'Cannot acquire advisory lock.', 1;",
                    cancellationToken);
            }
            else if (providerName.Contains("Npgsql", StringComparison.OrdinalIgnoreCase))
            {
                // pg_advisory_xact_lock takes a bigint => fold the 128-bit Guid into 64 bits
                var bytes = id.ToByteArray();
                var key = BitConverter.ToInt64(bytes, 0) ^ BitConverter.ToInt64(bytes, 8);
                await Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
            }
            else
            {
                throw new NotSupportedException($"{nameof(AdvisoryLock)} does not support database provider '{providerName}'.");
            }
        }

        /// <inheritdoc/>
        public IDbContextTransaction BeginTransaction()
        {
            return Database.BeginTransaction();
        }

        /// <inheritdoc/>
        public IDbContextTransaction BeginTransaction(IsolationLevel isolationLevel)
        {
            return Database.BeginTransaction(isolationLevel);
        }

        /// <inheritdoc/>
        public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return await Database.BeginTransactionAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default)
        {
            return await Database.BeginTransactionAsync(isolationLevel, cancellationToken);
        }

        /// <inheritdoc/>
        public void Migrate()
        {
            Database.Migrate();
        }

        /// <inheritdoc/>
        public async Task MigrateAsync(CancellationToken cancellationToken = default)
        {
            await Database.MigrateAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public virtual async Task Refresh<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
            where TEntity : class
        {
            await Entry(entity).ReloadAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public new virtual int SaveChanges(bool autoAudit = true)
        {
            if (autoAudit)
            {
                var now = DateTime.UtcNow;

                var addedEntities = ChangeTracker.Entries().Where(e => e.State == EntityState.Added);
                foreach (var entity in addedEntities)
                {
                    var createAt = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.CreateAt));
                    if (createAt != null && createAt.CurrentValue == null) createAt.CurrentValue = now;

                    var creatorId = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.CreatorId));
                    if (creatorId != null && creatorId.CurrentValue == null && Identity.Id.HasValue) creatorId.CurrentValue = Identity.Id;

                    var updateAt = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdateAt));
                    if (updateAt != null && updateAt.CurrentValue == null) updateAt.CurrentValue = now;

                    var updatorId = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdatorId));
                    if (updatorId != null && updatorId.CurrentValue == null && Identity.Id.HasValue) updatorId.CurrentValue = Identity.Id;
                }

                var modifiedEntities = ChangeTracker.Entries().Where(e => e.State == EntityState.Modified);
                foreach (var entity in modifiedEntities)
                {
                    var updateAt = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdateAt));
                    if (updateAt != null) updateAt.CurrentValue = now;

                    var updatorId = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdatorId));
                    if (updatorId != null && Identity.Id.HasValue) updatorId.CurrentValue = Identity.Id;
                }
            }

            return base.SaveChanges();
        }

        /// <inheritdoc/>
        public new virtual Task<int> SaveChangesAsync(bool autoAudit = true, CancellationToken cancellationToken = default)
        {
            if (autoAudit)
            {
                var now = DateTime.UtcNow;

                var addedEntities = ChangeTracker.Entries().Where(e => e.State == EntityState.Added);
                foreach (var entity in addedEntities)
                {
                    var createAt = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.CreateAt));
                    if (createAt != null && createAt.CurrentValue == null) createAt.CurrentValue = now;

                    var creatorId = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.CreatorId));
                    if (creatorId != null && creatorId.CurrentValue == null && Identity.Id.HasValue) creatorId.CurrentValue = Identity.Id;

                    var updateAt = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdateAt));
                    if (updateAt != null && updateAt.CurrentValue == null) updateAt.CurrentValue = now;

                    var updatorId = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdatorId));
                    if (updatorId != null && updatorId.CurrentValue == null && Identity.Id.HasValue) updatorId.CurrentValue = Identity.Id;
                }

                var modifiedEntities = ChangeTracker.Entries().Where(e => e.State == EntityState.Modified);
                foreach (var entity in modifiedEntities)
                {
                    var updateAt = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdateAt));
                    if (updateAt != null) updateAt.CurrentValue = now;

                    var updatorId = entity.Properties.FirstOrDefault(x => x.Metadata.Name == nameof(IStrongEntity.UpdatorId));
                    if (updatorId != null && Identity.Id.HasValue) updatorId.CurrentValue = Identity.Id;
                }
            }

            return SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc/>
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            base.OnConfiguring(optionsBuilder);

            optionsBuilder.UseLazyLoadingProxies();
        }

        /// <inheritdoc/>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            var entityTypes = GetType().GetProperties()
                .Where(x => x.PropertyType.IsSubclassOfOpenGeneric(typeof(DbSet<>)))
                .Select(x => x.PropertyType.GenericTypeArguments[0]);
            modelBuilder.ApplyConfigurationsFromAssembly(_entityAssembly, type => entityTypes.Contains(type));

            var dataSeedTypes = _seedAssembly.GetExportedTypes()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsSubclassOfOpenGeneric(typeof(BaseDataSeed<>)));
            foreach (var dataSeedType in dataSeedTypes)
            {
                if (dataSeedType.BaseType == null || !entityTypes.Contains(dataSeedType.BaseType.GenericTypeArguments[0])) continue;
                var dataSeed = Activator.CreateInstance(dataSeedType) as IDbDataSeed;
                dataSeed!.OnDataSeeding(modelBuilder, Database);
            }
        }
    }
}
