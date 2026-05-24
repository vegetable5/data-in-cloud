using AutoMapper;
using CarSalon.Api.Purchase.Contract;
using CarSalon.Model.Purchase;

namespace CarSalon.Api.Purchase;

public class PurchaseMappingProfile : Profile
{
    public PurchaseMappingProfile()
    {
        CreateMap<CreatePurchaseRequest, PurchaseDto>();
        CreateMap<UpdatePurchaseRequest, PurchaseDto>();
        CreateMap<PurchaseDto, GetPurchaseResponse>();
    }
}
