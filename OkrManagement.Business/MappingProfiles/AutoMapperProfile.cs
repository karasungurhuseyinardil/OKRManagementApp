using AutoMapper;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.CompanyObjective;
using OkrManagement.ViewModel.Department;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.ViewModel.KeyResultTransaction;
using OkrManagement.ViewModel.Objective;
using OkrManagement.ViewModel.OkrObjectiveTransaction;
using OkrManagement.ViewModel.Period;
using OkrManagement.ViewModel.Role;
using OkrManagement.ViewModel.Status;
using OkrManagement.ViewModel.User;

namespace OkrManagement.Business.MappingProfiles
{
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            CreateMap<DepartmentViewModel, Department>()
                .ForMember(dest => dest.DepartmentManagerID, opt => opt.Ignore());
            CreateMap<Department, DepartmentViewModel>();

            CreateMap<UserViewModel, User>()
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore());
            CreateMap<User, UserViewModel>();
            CreateMap<User, ManagerViewModel>()
                .ForMember(dest => dest.DepartmentName, opt => opt.MapFrom(src => src.Departments != null ? src.Departments.Name : null))
                .ForMember(dest => dest.Roles, opt => opt.MapFrom(src => src.UserRoles.Select(ur => ur.Role.Name).ToList()));

            CreateMap<UserSummaryViewModel, User>()
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore());
            CreateMap<User, UserSummaryViewModel>();

            CreateMap<AddCompanyObjectiveViewModel, CompanyObjective>();
            CreateMap<CompanyObjective, CompanyObjectiveViewModel>();
            CreateMap<CompanyObjectiveDetailViewModel, CompanyObjective>();
            CreateMap<UpdateCompanyObjectiveViewModel, CompanyObjective>();

            CreateMap<StatusViewModel, Status>();
            CreateMap<Status, StatusViewModel>();

            CreateMap<AddOkrObjectiveViewModel, OkrObjective>();
            CreateMap<AddDepartmentOkrObjectiveViewModel, OkrObjective>();
            CreateMap<OkrObjective, OkrObjectiveViewModel>();
            CreateMap<UpdateOkrObjectiveViewModel, OkrObjective>();

            CreateMap<AddKeyResultViewModel, KeyResult>();
            CreateMap<KeyResult, KeyResultViewModel>();
            CreateMap<UpdateKeyResultViewModel, KeyResult>();

            CreateMap<AddOkrObjectiveTransactionViewModel, OkrObjectiveTransaction>();

            CreateMap<Role, RoleViewModel>()
                .ForMember(dest => dest.Permissions, opt => opt.MapFrom(src => 
                    string.IsNullOrEmpty(src.Permissions) ? new List<string>() : src.Permissions.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()));

            CreateMap<AddKeyResultTransactionViewModel, KeyResultTransaction>();

            CreateMap<AddPeriodViewModel, Period>();
            CreateMap<Period, PeriodViewModel>();
        }
    }
}