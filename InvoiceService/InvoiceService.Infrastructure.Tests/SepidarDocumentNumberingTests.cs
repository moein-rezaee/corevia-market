using InvoiceService.Infrastructure.SepidarDB.Numbering;

namespace InvoiceService.Infrastructure.Tests;

public sealed class SepidarDocumentNumberingTests
{
	[Theory]
	[InlineData(0, 1)]
	[InlineData(3564, 3565)]
	[InlineData(122941, 122942)]
	public void NextNumber_AdvancesBusinessSequenceIndependently(int currentMaximum, int expected)
	{
		Assert.Equal(expected, SepidarDocumentNumbering.NextNumber(currentMaximum));
	}

	[Fact]
	public void VoucherNumbers_AreAllocatedIndependentlyFromVoucherPrimaryKey()
	{
		const int nextVoucherId = 3565;

		var numbers = SepidarDocumentNumbering.NextVoucherNumbers(
			currentNumberMaximum: 3565,
			currentReferenceNumberMaximum: 3565,
			currentDailyNumberMaximum: 3557);

		Assert.Equal(3566, numbers.Number);
		Assert.Equal(3566, numbers.ReferenceNumber);
		Assert.Equal(3558, numbers.DailyNumber);
		Assert.NotEqual(nextVoucherId, numbers.ReferenceNumber);
	}

	[Fact]
	public void VoucherNumberAndReferenceNumberCanAdvanceFromDifferentMaxima()
	{
		var numbers = SepidarDocumentNumbering.NextVoucherNumbers(
			currentNumberMaximum: 3565,
			currentReferenceNumberMaximum: 3570,
			currentDailyNumberMaximum: 11);

		Assert.Equal(3566, numbers.Number);
		Assert.Equal(3571, numbers.ReferenceNumber);
		Assert.Equal(12, numbers.DailyNumber);
	}
}
