using AutoMapper;
using CarSalon.Api.Customer.Contract;
using CarSalon.Model.Customer;

namespace CarSalon.Api.Customer;

public class CustomerMappingProfile : Profile
{
    public CustomerMappingProfile()
    {
        CreateMap<CreateCustomerRequest, CustomerDto>();
        CreateMap<UpdateCustomerRequest, CustomerDto>();
        CreateMap<CustomerDto, GetCustomerResponse>();
    }
}
