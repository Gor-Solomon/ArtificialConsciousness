using System.Globalization;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.ValueObjects;
using Xunit;

namespace Ac.Knowledge.Tests
{
    public class WeightTests
    {
        [Theory]
        [InlineData("0")]
        [InlineData("0.00001")]
        [InlineData("57.5")]
        [InlineData("100")]
        public void Accepts_values_in_range(string value)
        {
            Weight weight = new Weight(decimal.Parse(value, CultureInfo.InvariantCulture));

            Assert.Equal(value, weight.ToString());
        }

        [Theory]
        [InlineData("-0.00001")]
        [InlineData("100.00001")]
        [InlineData("-50")]
        public void Rejects_values_out_of_range(string value)
        {
            decimal parsed = decimal.Parse(value, CultureInfo.InvariantCulture);

            DomainException exception = Assert.Throws<DomainException>(() => new Weight(parsed));

            Assert.Equal(DomainError.WeightOutOfRange, exception.Error);
        }
    }
}
