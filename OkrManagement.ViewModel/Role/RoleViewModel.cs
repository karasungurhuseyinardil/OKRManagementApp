namespace OkrManagement.ViewModel.Role
{
    public class RoleViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public List<string>? Permissions { get; set; }
    }
}
