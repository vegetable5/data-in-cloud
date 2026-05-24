using AutoMapper;
using CarSalon.Dal.Car;
using CarSalon.Dal.Customer;
using CarSalon.Model.Car;
using CarSalon.Model.Customer;

namespace CarSalon.Dal;

public class DaoMappingProfile : Profile
{
    public DaoMappingProfile()
    {
        CreateMap<CarDao, CarDto>();
        CreateMap<CarDto, CarDao>();

        CreateMap<CustomerDao, CustomerDto>();
        CreateMap<CustomerDto, CustomerDao>();
    }
}
