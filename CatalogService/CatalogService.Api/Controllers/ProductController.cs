using CatalogService.Api.Contracts.Products;
using CatalogService.Api.Services.Products;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Products.Dtos;
using CatalogService.Application.Features.Products.Queries.GetProductByCode;
using CatalogService.Application.Features.Products.Queries.GetProductById;
using CatalogService.Application.Features.Products.Queries.GetProductsPaged;
using CatalogService.Application.Features.Products.Queries.VerifyProductByCode;
using CatalogService.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
public sealed class ProductController(
	    IMediator mediator,
	    IWithoutImageExcelReportJobService withoutImageExcelReportJobService) : ControllerBase
{
	private readonly IMediator _mediator = mediator;
	private readonly IWithoutImageExcelReportJobService _withoutImageExcelReportJobService = withoutImageExcelReportJobService;

	[AllowAnonymous]
	[HttpGet]
	[ProducesResponseType(typeof(PagedResponse<ProductDto>), StatusCodes.Status200OK)]
	public async Task<IActionResult> GetPaged(
	    [FromQuery] string? title,
	    [FromQuery] string? category,
	    [FromQuery] string? code,
	    [FromQuery] decimal? minPrice,
	    [FromQuery] decimal? maxPrice,
	    [FromQuery] bool includeInactive = false,
	    [FromQuery] string? stockId = null,
	    [FromQuery] bool applyCurrentFiscalYear = false,
	    [FromQuery] ProductSortOption sort = ProductSortOption.Title,
	    [FromQuery] SortDirection order = SortDirection.Asc,
	    [FromQuery] int pageNumber = 1,
	    [FromQuery] int pageSize = 20,
	    [FromQuery] List<Guid>? saleTypeIds = null,
	    CancellationToken cancellationToken = default)
	{
		var sortField = MapSort(sort);

		var query = new GetProductsPagedQuery(
		    title,
		    category,
		    code,
		    minPrice,
		    maxPrice,
		    includeInactive,
		    stockId,
		    applyCurrentFiscalYear,
		    sortField,
		    order,
		    pageNumber,
		    pageSize,
		    saleTypeIds is { Count: > 0 } ? saleTypeIds : null);

		var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
		return Ok(result);
	}

	[AllowAnonymous]
	[HttpGet("{id}")]
	[ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> GetById(string id, [FromQuery] string? stockId, [FromQuery] bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		var result = await _mediator.Send(new GetProductByIdQuery(id, stockId, applyCurrentFiscalYear), cancellationToken).ConfigureAwait(false);
		return result is null ? NotFound() : Ok(result);
	}

	[AllowAnonymous]
	[HttpGet("ByCode/{code}")]
	[ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> GetByCode([FromRoute] string code, [FromQuery] string? stockId, [FromQuery] bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		var result = await _mediator.Send(new GetProductByCodeQuery(code, stockId, applyCurrentFiscalYear), cancellationToken).ConfigureAwait(false);
		return result is null ? NotFound() : Ok(result);
	}

	[AllowAnonymous]
	[HttpGet("~/v1/api/products/{sku}/verify")]
	[ProducesResponseType(typeof(ProductVerifyResponse), StatusCodes.Status200OK)]
	public async Task<IActionResult> VerifyBySku([FromRoute] string sku, [FromQuery] string? stockId, [FromQuery] bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		var product = await _mediator.Send(new VerifyProductByCodeQuery(sku, stockId, applyCurrentFiscalYear), cancellationToken).ConfigureAwait(false);
		if (product is null)
		{
			return Ok(new ProductVerifyResponse(
			    sku,
			    Exists: false,
			    Active: false,
			    Stock: 0,
			    ProductId: null,
			    Title: null));
		}

		return Ok(new ProductVerifyResponse(
		    product.Code,
		    Exists: true,
		    Active: product.Active,
		    Stock: product.Stock,
		    ProductId: product.ProductId,
		    Title: product.Title));
	}

	[Authorize(Policy = "CatalogServiceAccess")]
	[HttpGet("WithoutImageExcel")]
	[ProducesResponseType(typeof(WithoutImageExcelReportStatusResponse), StatusCodes.Status200OK)]
	public async Task<IActionResult> GetWithoutImageExcel(
	    [FromQuery] string? trackId,
	    CancellationToken cancellationToken)
	{
		var status = await _withoutImageExcelReportJobService.GetStatusOrStartAsync(
		        trackId,
		        id => Url.ActionLink(nameof(DownloadWithoutImageExcel), values: new { trackId = id }),
		        cancellationToken)
		    .ConfigureAwait(false);

		return Ok(status);
	}

	[Authorize(Policy = "CatalogServiceAccess")]
	[HttpGet("WithoutImageExcel/Download/{trackId}")]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	[ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
	public async Task<IActionResult> DownloadWithoutImageExcel([FromRoute] string trackId, CancellationToken cancellationToken)
	{
		var result = await _withoutImageExcelReportJobService.GetDownloadAsync(trackId, cancellationToken).ConfigureAwait(false);
		if (!result.Success)
		{
			return StatusCode(result.StatusCode, new
			{
				trackId,
				message = result.Message
			});
		}

		return File(
		    result.Content!,
		    "application/vnd.ms-excel",
		    result.FileName ?? $"catalog-products-without-images-{DateTime.UtcNow:yyyyMMddHHmmss}.xls");
	}

	private static ProductSortField MapSort(ProductSortOption sort)
	{
		return sort switch
		{
			ProductSortOption.Title => ProductSortField.Title,
			ProductSortOption.Code => ProductSortField.Code,
			ProductSortOption.PriceValue => ProductSortField.PriceValue,
			ProductSortOption.Weight => ProductSortField.Weight,
			ProductSortOption.Volume => ProductSortField.Volume,
			ProductSortOption.TaxRate => ProductSortField.TaxRate,
			ProductSortOption.DutyRate => ProductSortField.DutyRate,
			ProductSortOption.Stock => ProductSortField.Stock,
			_ => ProductSortField.Title
		};
	}
}
