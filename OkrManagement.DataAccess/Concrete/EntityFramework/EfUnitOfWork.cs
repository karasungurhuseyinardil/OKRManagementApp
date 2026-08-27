using Microsoft.EntityFrameworkCore.Storage;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfUnitOfWork : IUnitOfWork
    {
        //TRANSACTİON İŞLEMİ İÇİN

        private readonly OkrManagementContext _context;
        private IDbContextTransaction? _transaction;

        public EfUnitOfWork(OkrManagementContext context)
        {
            _context = context;
        }

        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                _transaction.Dispose();
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                _transaction.Dispose();
            }
        }
    }
}