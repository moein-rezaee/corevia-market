using InvoiceService.Domain.Policies;
using Xunit;

namespace InvoiceService.Infrastructure.Tests;

public sealed class SepidarDocumentDatePolicyTests
{
	[Fact]
	public void Normalize_PreservesBusinessDayAndClearsTimeComponent()
	{
		var input = new DateTime(2026, 10, 2, 23, 45, 12, DateTimeKind.Local);

		var result = SepidarDocumentDatePolicy.Normalize(input);

		Assert.Equal(new DateTime(2026, 10, 2), result);
	}
}
