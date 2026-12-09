namespace OkrManagement.ViewModel.Company
{
    public class CompanyViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int UserCount { get; set; }
        public int DepartmentCount { get; set; }
    }

    public class SaveCompanyViewModel
    {
        public string Name { get; set; } = string.Empty;

        /// <summary>Only on update; a new company always starts active.</summary>
        public bool? IsActive { get; set; }
    }
}
