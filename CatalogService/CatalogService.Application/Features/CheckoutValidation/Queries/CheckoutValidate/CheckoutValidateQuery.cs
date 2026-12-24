using CatalogService.Application.Features.CheckoutValidation.Dtos;
using MediatR;

namespace CatalogService.Application.Features.CheckoutValidation.Queries.CheckoutValidate;

public sealed record CheckoutValidateQuery(List<CheckoutValidateItemRequest> Items) : IRequest<CheckoutValidateResponse>;
