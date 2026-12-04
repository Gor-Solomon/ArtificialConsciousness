using System;
using System.Collections.Generic;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Entities
{
    /// <summary>The kind of relation, for example IS A, Have A, Can. <see cref="Rule"/> must hold for every new connection of the type (ADR 0004).</summary>
    public sealed class ConnectionType
    {
        /// <summary>Name of the type that drives inheritance between graphs.</summary>
        public const string IsAName = "IS A";

        /// <summary>Name of the type that marks a direction as absent (ADR 0002).</summary>
        public const string NoneName = "None";

        public ConnectionType(ConnectionTypeId id, string name, string? rule, IReadOnlySet<AttributeId> attributeIds)
        {
            Id = id;
            Name = name;
            Rule = rule;
            AttributeIds = attributeIds;
        }

        public ConnectionTypeId Id { get; }

        public string Name { get; }

        public string? Rule { get; }

        public IReadOnlySet<AttributeId> AttributeIds { get; }

        public bool IsInheritance
        {
            get { return string.Equals(Name, IsAName, StringComparison.OrdinalIgnoreCase); }
        }

        public bool IsNone
        {
            get { return string.Equals(Name, NoneName, StringComparison.OrdinalIgnoreCase); }
        }

        public bool HasAttribute(AttributeId attributeId)
        {
            return AttributeIds.Contains(attributeId);
        }

        /// <summary>Returns a copy of this type with new name, rule and attributes.</summary>
        public ConnectionType WithDetails(string name, string? rule, IReadOnlySet<AttributeId> attributeIds)
        {
            return new ConnectionType(Id, name, rule, attributeIds);
        }
    }
}
