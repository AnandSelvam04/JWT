using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperMarketPOS.Model.Auth;
using System;
using System.Collections.Generic;
using System.Text;

namespace SuperMarketPOS.Infrastructure.Persistence.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("users");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                   .HasColumnName("user_id");

            builder.Property(x => x.Username)
                   .HasColumnName("username")
                   .HasMaxLength(50)
                   .IsRequired();

            builder.Property(x => x.PasswordHash)
                   .HasColumnName("password_hash")
                   .IsRequired();

            builder.Property(x => x.RoleId)
                   .HasColumnName("role_id");

            builder.Property(x => x.IsActive)
                   .HasColumnName("is_active");

            builder.Property(x => x.CreatedAt)
                   .HasColumnName("created_at");
        }
    }
}
