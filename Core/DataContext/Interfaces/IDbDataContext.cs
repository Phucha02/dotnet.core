using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;

namespace TripleSix.Core.DataContext
{
    /// <summary>
    /// Interface Context xử lý dữ liệu.
    /// </summary>
    public interface IDbDataContext
    {
        /// <summary>
        ///     Gets the current <see cref="IDbContextTransaction" /> being used by the context, or null
        ///     if no transaction is in use.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This property is null unless one of BeginTransaction,
        ///         <see cref="M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.BeginTransaction" />, or
        ///         <see cref="O:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.UseTransaction" />
        ///         has been called.
        ///         No attempt is made to obtain a transaction from the current DbConnection or similar.
        ///     </para>
        ///     <para>
        ///         For relational databases, the underlying DbTransaction can be obtained using
        ///         <see cref="M:Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction" />
        ///         on the returned <see cref="IDbContextTransaction" />.
        ///     </para>
        ///     <para>
        ///         See <see href="https://aka.ms/efcore-docs-transactions">Transactions in EF Core</see> for more information and examples.
        ///     </para>
        /// </remarks>
        IDbContextTransaction? CurrentTransaction { get; }

        /// <summary>
        ///     Provides access to information and operations for entity instances this context is tracking.
        /// </summary>
        /// <remarks>
        ///     See <see href="https://aka.ms/efcore-docs-change-tracking">EF Core change tracking</see> for more information and examples.
        /// </remarks>
        ChangeTracker ChangeTracker { get; }

        /// <summary>
        /// Creates a <see cref="DbSet{TEntity}" /> that can be used to query and save instances of <typeparamref name="TEntity" />.
        /// </summary>
        /// <typeparam name="TEntity">The type of entity for which a set should be returned.</typeparam>
        /// <returns>A set for the given entity type.</returns>
        DbSet<TEntity> Set<TEntity>()
            where TEntity : class;

        /// <summary>
        ///     Provides access to change tracking information and operations for a given entity.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <param name="entity">The entity to get the entry for.</param>
        /// <returns>The entry for the given entity.</returns>
        EntityEntry<TEntity> Entry<TEntity>(TEntity entity)
            where TEntity : class;

        /// <summary>
        /// Acquires an exclusive advisory lock on a logical key, scoped to the current transaction.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The lock is held until the current transaction is committed or rolled back, so this method must be called
        /// inside a transaction (see <see cref="CurrentTransaction"/>).
        /// If the lock is held by another transaction, the call waits until the lock is released.
        /// On PostgreSQL, cancelling the wait puts the current transaction into an aborted state,
        /// so it must be rolled back afterwards.
        /// </para>
        /// <para>
        /// Supports SQL Server (<c>sp_getapplock</c>) and PostgreSQL (<c>pg_advisory_xact_lock</c>).
        /// </para>
        /// </remarks>
        /// <param name="id">The logical key to lock, usually the Id of the entity being synchronized.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <exception cref="InvalidOperationException">No transaction is in use.</exception>
        /// <exception cref="NotSupportedException">The database provider does not support advisory locks.</exception>
        Task AdvisoryLock(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        ///     Starts a new transaction.
        /// </summary>
        /// <remarks>
        ///     See <see href="https://aka.ms/efcore-docs-transactions">Transactions in EF Core</see> for more information and examples.
        /// </remarks>
        /// <returns>
        ///     A <see cref="IDbContextTransaction" /> that represents the started transaction.
        /// </returns>
        IDbContextTransaction BeginTransaction();

        /// <summary>
        ///     Starts a new transaction with a given <see cref="IsolationLevel" />.
        /// </summary>
        /// <remarks>
        ///     See <see href="https://aka.ms/efcore-docs-transactions">Transactions in EF Core</see> for more information and examples.
        /// </remarks>
        /// <param name="isolationLevel">The <see cref="IsolationLevel" /> to use.</param>
        /// <returns>A <see cref="IDbContextTransaction" /> that represents the started transaction.</returns>
        IDbContextTransaction BeginTransaction(IsolationLevel isolationLevel);

        /// <summary>
        ///     Asynchronously starts a new transaction.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Entity Framework Core does not support multiple parallel operations being run on the same DbContext instance. This
        ///         includes both parallel execution of async queries and any explicit concurrent use from multiple threads.
        ///         Therefore, always await async calls immediately, or use separate DbContext instances for operations that execute
        ///         in parallel. See <see href="https://aka.ms/efcore-docs-threading">Avoiding DbContext threading issues</see>
        ///         for more information and examples.
        ///     </para>
        ///     <para>
        ///         See <see href="https://aka.ms/efcore-docs-transactions">Transactions in EF Core</see> for more information and examples.
        ///     </para>
        /// </remarks>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
        /// <returns>
        ///     A task that represents the asynchronous transaction initialization. The task result contains a <see cref="IDbContextTransaction" />
        ///     that represents the started transaction.
        /// </returns>
        /// <exception cref="OperationCanceledException">If the <see cref="CancellationToken" /> is canceled.</exception>
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        ///     Asynchronously starts a new transaction with a given <see cref="IsolationLevel" />.
        /// </summary>
        /// <remarks>
        ///     See <see href="https://aka.ms/efcore-docs-transactions">Transactions in EF Core</see> for more information and examples.
        /// </remarks>
        /// <param name="isolationLevel">The <see cref="IsolationLevel" /> to use.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
        /// <returns>
        ///     A task that represents the asynchronous transaction initialization. The task result contains a <see cref="IDbContextTransaction" />
        ///     that represents the started transaction.
        /// </returns>
        /// <exception cref="OperationCanceledException">If the <see cref="CancellationToken" /> is canceled.</exception>
        Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default);

        /// <summary>
        /// Reloads the entity values from the database if the entity has no pending changes.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Typically used after <see cref="AdvisoryLock"/> to make sure the latest data is being worked on.
        /// </para>
        /// <para>
        /// Only entities in the <see cref="EntityState.Unchanged"/> state are reloaded; entities that are
        /// added, modified, deleted or detached are left untouched so pending changes are not lost.
        /// If the entity no longer exists in the database, its state is set to <see cref="EntityState.Detached"/>.
        /// </para>
        /// </remarks>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <param name="entity">The entity to reload.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task Refresh<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
            where TEntity : class;

        /// <summary>
        /// Saves all changes made in this context to the database.
        /// </summary>
        /// <param name="autoAudit">Auto set value for CreateAt, UpdateAt, CreatorId, UpdatorId.</param>
        /// <returns>
        /// the number of state entries written to the database.
        /// </returns>
        int SaveChanges(bool autoAudit = true);

        /// <summary>
        /// Saves all changes made in this context to the database.
        /// </summary>
        /// <param name="autoAudit">Auto set value for CreateAt, UpdateAt, CreatorId, UpdatorId.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
        /// <returns>
        /// A task that represents the asynchronous save operation. The task result contains the number of state entries written to the database.
        /// </returns>
        Task<int> SaveChangesAsync(bool autoAudit = true, CancellationToken cancellationToken = default);
    }
}
