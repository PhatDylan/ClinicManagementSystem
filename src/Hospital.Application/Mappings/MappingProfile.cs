using AutoMapper;

using Hospital.Application.Patients;
using Hospital.Application.Pharmacy;
using Hospital.Application.Services;
using Hospital.Application.Users;

using Hospital.Domain.Entities;

namespace Hospital.Application.Mappings;

public sealed class MappingProfile : Profile
{
    public MappingProfile()
    {
        // ==================== SERVICES ====================

        CreateMap<Service, ServiceDto>();

        CreateMap<ServiceCreateDto, Service>()
            .ForMember(
                dest => dest.Id,
                opt => opt.Ignore())
            .ForMember(
                dest => dest.IsActive,
                opt => opt.Ignore())
            .ForMember(
                dest => dest.ServiceOrders,
                opt => opt.Ignore());

        // ==================== USERS ====================

        CreateMap<User, UserDto>()
            .ForMember(
                dest => dest.FullName,
                opt => opt.MapFrom(src =>
                    src.Doctor != null
                        ? src.Doctor.FullName
                        : src.StaffProfile != null
                            ? src.StaffProfile.FullName
                            : ""))

            .ForMember(
                dest => dest.Phone,
                opt => opt.MapFrom(src =>
                    src.Doctor != null
                        ? src.Doctor.Phone
                        : src.StaffProfile != null
                            ? src.StaffProfile.Phone
                            : null))

            .ForMember(
                dest => dest.Email,
                opt => opt.MapFrom(src =>
                    src.Doctor != null
                        ? src.Doctor.Email
                        : src.StaffProfile != null
                            ? src.StaffProfile.Email
                            : null))

            .ForMember(
                dest => dest.Specialty,
                opt => opt.MapFrom(src =>
                    src.Doctor != null
                        ? src.Doctor.Specialty
                        : null))

            .ForMember(
                dest => dest.Roles,
                opt => opt.MapFrom(src =>
                    src.UserRoles
                        .Select(ur => ur.Role.RoleName)
                        .ToList()))

            .ForMember(
                dest => dest.DoctorId,
                opt => opt.MapFrom(src =>
                    src.Doctor != null
                        ? (int?)src.Doctor.Id
                        : null));

        // ==================== PATIENTS ====================

        CreateMap<Patient, PatientDto>();

        CreateMap<CreatePatientDto, Patient>()

            .ForMember(
                dest => dest.Id,
                opt => opt.Ignore())

            .ForMember(
                dest => dest.UserId,
                opt => opt.Ignore())

            .ForMember(
                dest => dest.User,
                opt => opt.Ignore())

            .ForMember(
                dest => dest.Appointments,
                opt => opt.Ignore())

            .ForMember(
                dest => dest.DateOfBirth,
                opt => opt.MapFrom(
                    src => src.DateOfBirth!.Value))

            // ==================== RECOVERY SECURITY ====================

            .ForMember(
                dest => dest.RecoveryEmail,
                opt => opt.Ignore())

            .ForMember(
                dest => dest.EmailVerifiedAtUtc,
                opt => opt.Ignore());

        CreateMap<PatientSignUpDto, Patient>()
            .IncludeBase<CreatePatientDto, Patient>();

        // ==================== MEDICATIONS ====================

        CreateMap<Medication, MedicationDto>();

        CreateMap<CreateMedicationDto, Medication>()
            .ForMember(
                dest => dest.Id,
                opt => opt.Ignore());
    }
}