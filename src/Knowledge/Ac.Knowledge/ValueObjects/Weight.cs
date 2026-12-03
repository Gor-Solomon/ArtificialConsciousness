using System.Globalization;
using Ac.Knowledge.Exceptions;

namespace Ac.Knowledge.ValueObjects
{
    /// <summary>
    /// Strength of one direction of a connection. Stored as decimal(19,5) in the 2019 schema;
    /// the meaningful range is 0 to 100 inclusive (ADR 0001).
    /// </summary>
    public readonly record struct Weight
    {
        public const decimal Min = 0m;
        public const decimal Max = 100m;

        public Weight(decimal value)
        {
            if (value < Min || value > Max)
            {
                throw new DomainException(
                    DomainError.WeightOutOfRange,
                    "Weight " + value.ToString(CultureInfo.InvariantCulture) + " is outside " + Min + "-" + Max + ".");
            }

            Value = value;
        }

        /// <summary>A direction that fully holds.</summary>
        public static Weight Full
        {
            get { return new Weight(Max); }
        }

        /// <summary>A direction that exists but carries no strength.</summary>
        public static Weight Zero
        {
            get { return new Weight(Min); }
        }

        public decimal Value { get; }

        public override string ToString()
        {
            return Value.ToString("0.#####", CultureInfo.InvariantCulture);
        }
    }
}
