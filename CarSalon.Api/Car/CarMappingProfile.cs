using AutoMapper;
using CarSalon.Api.Car.Contract;
using CarSalon.Model.Car;

namespace CarSalon.Api.Car;

public class CarMappingProfile : Profile
{
    public CarMappingProfile()
    {
        CreateMap<CreateCarRequest, CarDto>();
        CreateMap<UpdateCarRequest, CarDto>();
        CreateMap<CarDto, GetCarResponse>();
    }
}
