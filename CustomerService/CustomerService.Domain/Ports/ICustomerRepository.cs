using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;

namespace CustomerService.Domain.Ports;

public interface ICustomerRepository
{
	Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken);
	Task<Customer?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken, bool forceRefresh = false);
	Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken);
	Task<Customer?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken);
	Task<Customer?> GetByNameAsync(string firstName, string? lastName, CancellationToken cancellationToken);
	Task<PagedResult<Customer>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
	Task<IReadOnlyCollection<Customer>> GetAllAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Candidate customers for a search: when a national id, phone or name is given, only customers that can match
	/// it are loaded (a superset of the in-memory filter that is applied afterwards, so results stay identical);
	/// with no such filter every customer is returned. With <paramref name="exact"/> the national id and names are
	/// compared for equality (a direct lookup) instead of containment. The default loads everything, as before.
	/// </summary>
	Task<IReadOnlyCollection<Customer>> GetCandidatesAsync(
		string? nationalId,
		string? phone,
		string? firstName,
		string? lastName,
		bool exact,
		CancellationToken cancellationToken)
		=> GetAllAsync(cancellationToken);
	Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken);
	Task<Customer> UpdateAsync(string id, Customer customer, CancellationToken cancellationToken);
	Task DeleteAsync(string id, CancellationToken cancellationToken);
}
