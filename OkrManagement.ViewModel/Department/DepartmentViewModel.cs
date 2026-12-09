namespace OkrManagement.ViewModel.Department
{
    public class DepartmentViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The user who runs the department: the one who may set its objectives.
        /// Read here; changed through PUT api/Department/{id}/manager, not by an update.
        /// </summary>
        public int? DepartmentManagerId { get; set; }

        public string? DepartmentManagerName { get; set; }
    }

    public class DepartmentManagerViewModel
    {
        /// <summary>The new manager, or null to leave the department without one.</summary>
        public int? UserId { get; set; }
    }
}
