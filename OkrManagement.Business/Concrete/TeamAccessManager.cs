using OkrManagement.Business.Abstract;
using OkrManagement.Business.Utilities;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;
using OkrManagement.DataAccess.Abstract;

namespace OkrManagement.Business.Concrete
{
    public class TeamAccessManager : ITeamAccessService
    {
        private readonly ICurrentUserService _currentUser;
        private readonly IDashboardDal _peopleDal;

        public TeamAccessManager(ICurrentUserService currentUser, IDashboardDal peopleDal)
        {
            _currentUser = currentUser;
            _peopleDal = peopleDal;
        }

        public Task<bool> CanViewOkrsOfAsync(params IReadOnlyCollection<int> ownerIds) =>
            IsAllowedAsync(AppPermissions.View, ownerIds);

        public Task<bool> CanEditOkrsOfAsync(params IReadOnlyCollection<int> ownerIds) =>
            IsAllowedAsync(AppPermissions.Edit, ownerIds);

        public Task<bool> CanDeleteOkrsOfAsync(params IReadOnlyCollection<int> ownerIds) =>
            IsAllowedAsync(AppPermissions.Delete, ownerIds);

        private async Task<bool> IsAllowedAsync(string action, IReadOnlyCollection<int> ownerIds)
        {
            if (_currentUser.IsInRole(AppRoles.Admin) || ownerIds.Contains(_currentUser.UserId))
            {
                return true;
            }

            if (ownerIds.Count == 0 ||
                !_currentUser.HasPermission(AppPermissions.For(AppPermissions.TeamOkrs, action)))
            {
                return false;
            }

            var people = (await _peopleDal.GetPeopleAsync()).ToDictionary(p => p.Id);
            var departments = await _peopleDal.GetDepartmentsAsync();

            return ownerIds.Any(ownerId => ReportingLine.IsInTeamOf(ownerId, _currentUser.UserId, people, departments));
        }
    }
}
