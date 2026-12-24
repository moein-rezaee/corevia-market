using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CustomerService.Application.Common.Sorting;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Customers.Queries.Common;

internal static class CustomerQueryHelper
{
	public static IEnumerable<Customer> ApplyFilters(
	    IEnumerable<Customer> customers,
	    CustomerSearchCriteria criteria)
	{
		var query = customers;

		if (criteria.CustomerType.HasValue)
		{
			query = query.Where(customer => customer.CustomerType == criteria.CustomerType);
		}

		if (!string.IsNullOrWhiteSpace(criteria.Phone))
		{
			var phone = criteria.Phone.Trim();
			query = query.Where(customer =>
			    ContainsOrdinal(customer.PhoneNumber, phone) ||
			    customer.Phones.Any(p => ContainsOrdinal(p.Number, phone)));
		}

		if (!string.IsNullOrWhiteSpace(criteria.Email))
		{
			var email = criteria.Email.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.Email, email));
		}

		if (!string.IsNullOrWhiteSpace(criteria.Code))
		{
			var code = criteria.Code.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.Code, code));
		}

		if (!string.IsNullOrWhiteSpace(criteria.NationalId))
		{
			var nationalId = criteria.NationalId.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.NationalId, nationalId));
		}

		if (!string.IsNullOrWhiteSpace(criteria.EconomicCode))
		{
			var economicCode = criteria.EconomicCode.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.EconomicCode, economicCode));
		}

		if (!string.IsNullOrWhiteSpace(criteria.FirstName))
		{
			var firstName = criteria.FirstName.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.FirstName, firstName));
		}

		if (!string.IsNullOrWhiteSpace(criteria.LastName))
		{
			var lastName = criteria.LastName.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.LastName, lastName));
		}

		if (!string.IsNullOrWhiteSpace(criteria.Title))
		{
			var title = criteria.Title.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.Title, title));
		}

		if (!string.IsNullOrWhiteSpace(criteria.CompanyName))
		{
			var companyName = criteria.CompanyName.Trim();
			query = query.Where(customer => ContainsOrdinal(customer.CompanyName, companyName));
		}

		return query;
	}

	public static IEnumerable<Customer> ApplySorting(
	    IEnumerable<Customer> customers,
	    CustomerSortField sortBy,
	    SortDirection direction)
	{
		Func<Customer, string> selector = sortBy switch
		{
			CustomerSortField.FirstName => customer => Normalize(customer.FirstName),
			CustomerSortField.LastName => customer => Normalize(customer.LastName),
			CustomerSortField.CompanyName => customer => Normalize(customer.CompanyName),
			CustomerSortField.Code => customer => Normalize(customer.Code),
			CustomerSortField.NationalId => customer => Normalize(customer.NationalId),
			CustomerSortField.EconomicCode => customer => Normalize(customer.EconomicCode),
			CustomerSortField.Title => customer => Normalize(customer.Title),
			_ => customer => Normalize(customer.FirstName)
		};

		var comparer = StringComparer.OrdinalIgnoreCase;

		return direction == SortDirection.Desc
		    ? customers.OrderByDescending(selector, comparer)
		    : customers.OrderBy(selector, comparer);
	}

	private static bool ContainsOrdinal(string? source, string value)
	{
		return string.IsNullOrWhiteSpace(source)
		    ? false
		    : CultureInfo.InvariantCulture.CompareInfo
		        .IndexOf(source, value, CompareOptions.IgnoreCase) >= 0;
	}

	private static string Normalize(string? value) => value?.Trim() ?? string.Empty;
}
