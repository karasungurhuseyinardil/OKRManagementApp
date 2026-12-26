using OkrManagement.DataAccess.Abstract;

namespace OkrManagement.Business.Utilities
{
    /// <summary>Who answers to whom, read from the manager and department links.</summary>
    public static class ReportingLine
    {
        /// <summary>
        /// Whether <paramref name="userId"/> sits anywhere below
        /// <paramref name="managerId"/>. The visited set stops a manager loop
        /// someone typed into the data.
        /// </summary>
        public static bool IsBelow(int userId, int managerId, IReadOnlyDictionary<int, DashboardPerson> people)
        {
            var visited = new HashSet<int> { userId };
            var next = people.TryGetValue(userId, out var person) ? person.ManagerId : null;

            while (next is int id && visited.Add(id))
            {
                if (id == managerId)
                {
                    return true;
                }

                next = people.TryGetValue(id, out var above) ? above.ManagerId : null;
            }

            return false;
        }

        /// <summary>
        /// Whether <paramref name="userId"/> is on <paramref name="leaderId"/>'s
        /// team: below them, or a member of a department they manage.
        /// </summary>
        public static bool IsInTeamOf(
            int userId,
            int leaderId,
            IReadOnlyDictionary<int, DashboardPerson> people,
            IReadOnlyCollection<DashboardDepartment> departments)
        {
            if (IsBelow(userId, leaderId, people))
            {
                return true;
            }

            return people.TryGetValue(userId, out var person) &&
                person.DepartmentId is int departmentId &&
                departments.Any(d => d.Id == departmentId && d.ManagerId == leaderId);
        }
    }
}
