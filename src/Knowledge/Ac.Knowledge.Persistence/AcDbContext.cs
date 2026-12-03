using System;
using Ac.Knowledge.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace Ac.Knowledge.Persistence
{
    /// <summary>
    /// EF Core view of the 2019 ACDatabase. Every table, column, type and key is mapped by hand to the
    /// original .sql files; nothing is left to convention, so the database stays the 2019 schema.
    /// </summary>
    public sealed class AcDbContext : DbContext
    {
        public AcDbContext(DbContextOptions<AcDbContext> options)
            : base(options)
        {
        }

        public DbSet<AttributeDescriptionRow> Attributes
        {
            get { return Set<AttributeDescriptionRow>(); }
        }

        public DbSet<ConnectionTypeRow> ConnectionTypes
        {
            get { return Set<ConnectionTypeRow>(); }
        }

        public DbSet<ConnectionTypeAttributeRow> ConnectionTypeAttributes
        {
            get { return Set<ConnectionTypeAttributeRow>(); }
        }

        public DbSet<GraphRow> Graphs
        {
            get { return Set<GraphRow>(); }
        }

        public DbSet<NodeRow> Nodes
        {
            get { return Set<NodeRow>(); }
        }

        public DbSet<NodeAttributeRow> NodeAttributes
        {
            get { return Set<NodeAttributeRow>(); }
        }

        public DbSet<ConnectionRow> Connections
        {
            get { return Set<ConnectionRow>(); }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            ArgumentNullException.ThrowIfNull(modelBuilder);

            modelBuilder.Entity<AttributeDescriptionRow>(entity =>
            {
                entity.ToTable("AttributeDescription", "attributes");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("Id").UseIdentityColumn();
                entity.Property(row => row.Name).HasColumnName("Name").HasMaxLength(50).IsUnicode();
                entity.Property(row => row.Description).HasColumnName("Description").HasMaxLength(150).IsUnicode();
                entity.HasIndex(row => row.Name).IsUnique();
            });

            modelBuilder.Entity<ConnectionTypeRow>(entity =>
            {
                entity.ToTable("ConnectionType", "connection");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("Id").UseIdentityColumn();
                entity.Property(row => row.Name).HasColumnName("Name").HasMaxLength(50).IsUnicode().IsRequired();
                entity.Property(row => row.ConnectionRule).HasColumnName("ConnectionRule").HasMaxLength(2000).IsUnicode();
            });

            modelBuilder.Entity<ConnectionTypeAttributeRow>(entity =>
            {
                entity.ToTable("ConnectionTypeAttributes", "connection");
                entity.HasKey(row => new { row.AttributeId, row.ConnectionTypeId });
                entity.Property(row => row.ConnectionTypeId).HasColumnName("ConnectionTypeId");
                entity.Property(row => row.AttributeId).HasColumnName("AttributeID");
                entity.HasOne<AttributeDescriptionRow>().WithMany().HasForeignKey(row => row.AttributeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ConnectionTypeRow>().WithMany().HasForeignKey(row => row.ConnectionTypeId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<GraphRow>(entity =>
            {
                entity.ToTable("Graph", "graph");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("Id").UseIdentityColumn();
                entity.Property(row => row.Name).HasColumnName("Name").HasMaxLength(50).IsUnicode();
                entity.Property(row => row.EntryNodeId).HasColumnName("EnteryNodeId");
                entity.Property(row => row.Description).HasColumnName("Description").HasMaxLength(150).IsUnicode();
                entity.Property(row => row.IsAbstract).HasColumnName("IsAbstract").HasDefaultValue(false);
                entity.HasOne<NodeRow>().WithMany().HasForeignKey(row => row.EntryNodeId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<NodeRow>(entity =>
            {
                entity.ToTable("Node", "node");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("Id").UseIdentityColumn();
                entity.Property(row => row.Name).HasColumnName("Name").HasMaxLength(50).IsUnicode().IsRequired();
                entity.Property(row => row.GraphId).HasColumnName("GraphId");
                entity.Property(row => row.Data).HasColumnName("Data").HasColumnType("varchar(max)").IsUnicode(false);
                entity.HasOne<GraphRow>().WithMany().HasForeignKey(row => row.GraphId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<NodeAttributeRow>(entity =>
            {
                entity.ToTable("NodeAttribute", "node");
                entity.HasKey(row => new { row.AttributeId, row.NodeId });
                entity.Property(row => row.NodeId).HasColumnName("NodeID");
                entity.Property(row => row.AttributeId).HasColumnName("AttributeID");
                entity.HasOne<AttributeDescriptionRow>().WithMany().HasForeignKey(row => row.AttributeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<NodeRow>().WithMany().HasForeignKey(row => row.NodeId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ConnectionRow>(entity =>
            {
                entity.ToTable("Connection", "connection");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("Id").UseIdentityColumn();
                entity.Property(row => row.NodeAId).HasColumnName("NodeAId");
                entity.Property(row => row.NodeBId).HasColumnName("NodeBId");
                entity.Property(row => row.A2BConnectionTypeId).HasColumnName("A2BConnectionTypeId");
                entity.Property(row => row.B2AConnectionTypeId).HasColumnName("B2AConnectionTypeId");
                entity.Property(row => row.WeightA2B).HasColumnName("WeightA2B").HasPrecision(19, 5).HasDefaultValue(0m);
                entity.Property(row => row.WeightB2A).HasColumnName("WeightB2A").HasPrecision(19, 5).HasDefaultValue(0m);
                entity.Property(row => row.OverridesId).HasColumnName("OverwritesId");
                entity.Property(row => row.GraphId).HasColumnName("GraphId");
                entity.HasOne<NodeRow>().WithMany().HasForeignKey(row => row.NodeAId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<NodeRow>().WithMany().HasForeignKey(row => row.NodeBId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ConnectionTypeRow>().WithMany().HasForeignKey(row => row.A2BConnectionTypeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ConnectionTypeRow>().WithMany().HasForeignKey(row => row.B2AConnectionTypeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ConnectionRow>().WithMany().HasForeignKey(row => row.OverridesId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<GraphRow>().WithMany().HasForeignKey(row => row.GraphId).OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
